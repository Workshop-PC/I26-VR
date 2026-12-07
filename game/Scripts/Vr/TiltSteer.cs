using System.Collections.Generic;
using Godot;
using I76.Sim.Session;
using N = System.Numerics;
using FileAccess = Godot.FileAccess;

namespace I76.Game.Vr;

/// <summary>
/// I26-VR tilt steering (board row I26-010): roll a controller to steer, the triggers as pedals. The arithmetic and the
/// credit for the idea are in <see cref="TiltSteerMath"/>.
///
/// <para>Which step runs last: <see cref="Apply"/> is called from SimDriver as it builds the tick's input (Sample, and
/// LiveDriving for Modern Physics' own steps), inside SimDriver._Process, so it reads this frame's hand poses; nothing
/// writes the steer after it but Auto Reverse and Keyboard Steering Assist, which leave an analog steer as it is. One read
/// per frame is kept, so the two callers see the same values and a grip toggle steps once.</para>
///
/// <para>Tuning: user://tilt.cfg (%APPDATA%/I26/tilt.cfg), written with its defaults and a word on each the first time;
/// re-read within a second of any change, so it can be tuned while driving. Each load is logged with what it holds and
/// any line it could not read. I76_TILT_LOG=1 adds a line every two seconds while a hand steers.</para>
/// </summary>
public static class TiltSteer
{
    public const string SettingsPath = "user://tilt.cfg";
    private const float GripOn = 0.6f, GripOff = 0.4f;   // grip travel that takes and lets go of the wheel (a gap, so a half-squeeze does not flicker)
    private const ulong ReloadEveryMs = 1000, LogEveryMs = 2000;
    /// <summary>The wheel counts as there to take (Ghost Hand, <see cref="WheelLive"/>) while SimDriver asked for the input this recently: a tick is 50 ms.</summary>
    private const ulong LiveMs = 250;

    private sealed class Hand
    {
        public readonly string Name, Node;
        public bool Engaged, GripWas;
        public N.Vector3 NeutralForward, NeutralUp;
        public float Roll;
        public Hand(string name, string node) { Name = name; Node = node; }
    }

    private static readonly Hand Left = new("left", "LeftHand"), Right = new("right", "RightHand");
    private static TiltSettings _s = new();
    private static ulong _checkedMs, _fileTime, _frame = ulong.MaxValue, _lastUs, _logMs;
    private static bool _loaded;
    private static float _steer, _pedal;
    private static ulong _appliedMs;
    private static (short Steer, short Throttle, bool Steering)? _read;
    private static readonly bool Log = System.Environment.GetEnvironmentVariable("I76_TILT_LOG") == "1";

    /// <summary>
    /// Puts the hands' steer and the triggers' pedals into <paramref name="input"/> as analog positions, when in VR a hand
    /// steers or a trigger is pressed. A steer key held wins (the keys as they were); with pedals off the throttle keys or the
    /// pad's throttle are kept.
    /// </summary>
    public static void Apply(ref CarInput input, CarButtons held)
    {
        if (!Vr.On) return;
        _appliedMs = Time.GetTicksMsec();
        if (ReadFrame() is not { } r) return;
        if ((held & (CarButtons.SteerLeft | CarButtons.SteerRight)) != 0) return;
        short throttle = r.Throttle;
        if (!_s.Pedals)
        {
            bool up = (held & CarButtons.ThrottleUp) != 0, down = (held & CarButtons.ThrottleDown) != 0;
            throttle = input.Has(CarButtons.Analog) && !up && !down ? input.Throttle : (short)((up ? 32767 : 0) - (down ? 32767 : 0));
            input.Buttons &= ~(CarButtons.ThrottleUp | CarButtons.ThrottleDown);
        }
        short steer = r.Steering ? r.Steer : input.Has(CarButtons.Analog) ? input.Steer : (short)0;
        input.Buttons |= CarButtons.Analog;
        input.Steer = steer;
        input.Throttle = throttle;
    }

    /// <summary>This frame's reading (null: no hand steers and no pedal is pressed, or tilt steering is off).</summary>
    private static (short Steer, short Throttle, bool Steering)? ReadFrame()
    {
        ulong frame = Engine.GetProcessFrames();
        if (frame == _frame) return _read;
        _frame = frame;
        Reload();
        _read = null;
        if (!_s.On || VrRig.Origin is not { } origin) { Release(); return null; }
        ulong us = Time.GetTicksUsec();
        float dtMs = _lastUs == 0 ? 0f : (us - _lastUs) / 1000f;
        _lastUs = us;

        float sum = 0f; int n = 0;
        foreach (var h in new[] { Left, Right })
        {
            bool allowed = _s.Hands == TiltHands.Both || (_s.Hands == TiltHands.Left) == (h == Left);
            if (!allowed || origin.GetNodeOrNull<XRController3D>(h.Node) is not { } c || !c.GetHasTrackingData()) { LetGo(h, "is not tracked"); continue; }
            float grip = (float)c.GetFloat("grip");
            bool gripDown = h.GripWas ? grip > GripOff : grip >= GripOn;
            bool want = _s.Activate switch
            {
                TiltActivate.Always => true,
                TiltActivate.Toggle => gripDown && !h.GripWas ? !h.Engaged : h.Engaged,
                _ => gripDown,
            };
            h.GripWas = gripDown;
            var basis = c.Transform.Basis;
            var forward = new N.Vector3(-basis.Z.X, -basis.Z.Y, -basis.Z.Z);
            var up = new N.Vector3(basis.Y.X, basis.Y.Y, basis.Y.Z);
            if (want && !h.Engaged)
            {
                (h.Engaged, h.NeutralForward, h.NeutralUp) = (true, forward, up);
                GD.Print($"tilt: the {h.Name} hand takes the wheel (centre {(_s.Center == TiltCenter.Grab ? "where it was held" : "level with the car")})");
            }
            else if (!want) LetGo(h, "lets go");
            if (!h.Engaged) continue;
            h.Roll = RollOf(h, forward, up);
            sum += h.Roll; n++;
        }

        float target = n > 0 ? TiltSteerMath.Steer(sum / n, _s) : 0f;
        _steer = n > 0 ? TiltSteerMath.Smooth(_steer, target, dtMs, _s.SmoothMs) : 0f;
        float pedal = 0f;
        if (_s.Pedals)
        {
            float rt = Trigger(origin, Right.Node), lt = Trigger(origin, Left.Node);
            pedal = TiltSteerMath.Pedal(rt, _s) - TiltSteerMath.Pedal(lt, _s);
        }
        _pedal = pedal;
        if (n == 0 && pedal == 0f) return null;
        _read = (TiltSteerMath.ToAxis(_steer), TiltSteerMath.ToAxis(pedal), n > 0);
        if (Log && n > 0 && Time.GetTicksMsec() - _logMs >= LogEveryMs)
        {
            _logMs = Time.GetTicksMsec();
            GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"tilt: roll L {(Left.Engaged ? $"{Shown(Left.Roll):+0.0;-0.0;0.0}°" : "off")} R {(Right.Engaged ? $"{Shown(Right.Roll):+0.0;-0.0;0.0}°" : "off")} -> steer {Shown(_steer, 3):+0.000;-0.000;0.000}, pedal {Shown(pedal, 2):+0.00;-0.00;0.00}"));
        }
        return _read;
    }

    /// <summary>A hand's roll from centre (degrees, + left) for a grip pose's forward and up, against the centre it took the wheel with.</summary>
    private static float RollOf(Hand h, N.Vector3 forward, N.Vector3 up) => _s.Center == TiltCenter.Grab
        ? TiltSteerMath.RollLeftDegrees(h.NeutralForward, h.NeutralUp, up)
        : TiltSteerMath.RollLeftDegrees(forward, TiltSteerMath.LevelUp(forward, N.Vector3.UnitY), up) - _s.CenterOffset;

    // ----- for Ghost Hand (I26-011, WheelGhost): reads only, nothing here changes how tilt steering steers -----

    /// <summary>Tilt steering is on and a car is being driven: SimDriver asked for the input within <see cref="LiveMs"/>.</summary>
    public static bool WheelLive => _s.On && _appliedMs != 0 && Time.GetTicksMsec() - _appliedMs <= LiveMs;

    /// <summary>The steer and pedal last sent (−1..+1; the steer after smoothing, + left) and the settings they came through.</summary>
    public static (float Steer, float Pedal, TiltSettings Settings) Sent => (_steer, _pedal, _s);

    /// <summary>
    /// A hand as tilt steering last left it (holding the wheel, its grip counted as held) and its roll NOW, for this frame's pose:
    /// the hands are read at each tick, Ghost Hand every frame, so the gap between the two is the wait for the next tick.
    /// </summary>
    public static (bool Holds, bool GripDown, float Roll) HandNow(bool left, N.Vector3 forward, N.Vector3 up)
    {
        var h = left ? Left : Right;
        return (h.Engaged, h.GripWas, h.Engaged ? RollOf(h, forward, up) : 0f);
    }

    /// <summary>A value rounded for the log, a negative zero made plain zero (it printed "-+0.0" in the 2026-12-07 run).</summary>
    private static float Shown(float v, int digits = 1) { float r = System.MathF.Round(v, digits); return r == 0f ? 0f : r; }

    private static float Trigger(XROrigin3D origin, string node)
        => origin.GetNodeOrNull<XRController3D>(node) is { } c && c.GetHasTrackingData() ? (float)c.GetFloat("trigger") : 0f;

    private static void LetGo(Hand h, string why)
    {
        if (h.Engaged) GD.Print($"tilt: the {h.Name} hand {why}: off the wheel");
        h.Engaged = false;
        if (why != "lets go") h.GripWas = false;
    }

    private static void Release()
    {
        LetGo(Left, "is gone");
        LetGo(Right, "is gone");
        _steer = _pedal = 0f;
    }

    /// <summary>Reads the tuning file when it is new or changed (looked at once a second); writes it with the defaults when missing.</summary>
    private static void Reload()
    {
        ulong now = Time.GetTicksMsec();
        if (_loaded && now - _checkedMs < ReloadEveryMs) return;
        _checkedMs = now;
        if (!FileAccess.FileExists(SettingsPath)) WriteDefaults();
        ulong t = FileAccess.GetModifiedTime(SettingsPath);
        if (_loaded && t == _fileTime) return;
        _fileTime = t;
        var problems = new List<string>();
        using var f = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Read);
        _s = f is null ? new TiltSettings() : TiltSettings.Parse(ReadIni(f.GetAsText()), problems);
        GD.Print($"tilt: settings {(_loaded ? "changed" : "read")} from {ProjectSettings.GlobalizePath(SettingsPath)}: {_s}");
        foreach (var p in problems) GD.PrintErr($"tilt: {SettingsPath}: not understood, the default kept: {p}");
        _loaded = true;
    }

    /// <summary>section.key = value from an ini-style text (lower case keys; ';' and '#' start a comment).</summary>
    public static Dictionary<string, string> ReadIni(string text)
    {
        var kv = new Dictionary<string, string>();
        string section = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw;
            int cut = line.IndexOfAny([';', '#']);
            if (cut >= 0) line = line[..cut];
            line = line.Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith('[') && line.EndsWith(']')) { section = line[1..^1].Trim().ToLowerInvariant(); continue; }
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            kv[$"{section}.{line[..eq].Trim().ToLowerInvariant()}"] = line[(eq + 1)..].Trim().Trim('"');
        }
        return kv;
    }

    private static void WriteDefaults()
    {
        using var f = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Write);
        f?.StoreString(DefaultText);
    }

    /// <summary>The file as first written: every setting at its default, with what it does.</summary>
    public const string DefaultText =
@"; I26-VR tilt steering: roll a controller to steer, the triggers as pedals.
; The game re-reads this file within a second of a change, so it can be tuned while driving; godot.log says what it read.
; The idea follows ALXGtech's FrameGyroSteer; this is I26-VR's own code.

[steer]
on = true
; degrees of roll (past the deadzone) for full lock: lower turns harder for less tilt
range = 90
; degrees of roll around centre that do nothing
deadzone = 2
; 0 to 0.5: how much steer the first degree past the deadzone already gives
anti_deadzone = 0
; linear, relaxed (softer centre, more wrist travel for small corrections), aggressive (sharper centre), or a number (1 = linear)
curve = linear
; true if the car turns the wrong way
invert = false
; smoothing in ms, 0 = none (try 30 to 60 if the steer shivers)
smooth_ms = 0
; both, left or right: which hands may steer (both holding: the mean of the two)
hands = both
; hold (steer while the grip is held), toggle (one grip press on, the next off) or always
activate = hold
; grab (straight is where the hand was when it took the wheel) or level (straight is level with the car)
center = grab
; for center = level: degrees of left roll that still count as straight
center_offset = 0

[pedals]
; right trigger accelerates, left trigger brakes
on = true
deadzone = 0.05
curve = linear
";
}
