using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace I76.Game.Vr;

/// <summary>
/// I26-VR tilt steering's arithmetic, free of Godot so it can be tested (board row I26-010). The idea, steering by rolling a
/// controller with a tunable range, deadzone, anti-deadzone and curve, follows ALXGtech's FrameGyroSteer as its README
/// describes it; no FrameGyroSteer code is used (its licence and I26's GPL-3.0 do not mix). Everything here is written fresh.
/// Signs: + is left, the engine's steer sign.
/// </summary>
public static class TiltSteerMath
{
    /// <summary>
    /// How far the controller is rolled to the left, in degrees, about <paramref name="forward"/>: the angle from
    /// <paramref name="refUp"/> to <paramref name="up"/>, both seen along the forward axis (tipping the controller forward or
    /// back, or turning it left and right, does not count). Positive when the top of the controller goes left as the player
    /// looks along forward.
    /// </summary>
    public static float RollLeftDegrees(Vector3 forward, Vector3 refUp, Vector3 up)
    {
        var f = Vector3.Normalize(forward);
        var r = refUp - f * Vector3.Dot(refUp, f);
        var c = up - f * Vector3.Dot(up, f);
        if (r.LengthSquared() < 1e-8f || c.LengthSquared() < 1e-8f) return 0f;   // an axis along forward: no roll to read
        float sin = Vector3.Dot(f, Vector3.Cross(r, c)), cos = Vector3.Dot(r, c);
        return -System.MathF.Atan2(sin, cos) * (180f / System.MathF.PI);
    }

    /// <summary>The reference up for <see cref="TiltSettings.Center"/> = level: the car's up, square to the controller's forward.</summary>
    public static Vector3 LevelUp(Vector3 forward, Vector3 carUp)
    {
        var f = Vector3.Normalize(forward);
        var u = carUp - f * Vector3.Dot(carUp, f);
        return u.LengthSquared() < 1e-8f ? carUp : Vector3.Normalize(u);
    }

    /// <summary>A roll in degrees (+ left) to a steer position in −1..+1, through the settings' deadzone, range, curve and anti-deadzone.</summary>
    public static float Steer(float rollDeg, TiltSettings s)
    {
        if (s.Invert) rollDeg = -rollDeg;
        float m = System.MathF.Abs(rollDeg);
        if (m <= s.Deadzone) return 0f;
        float span = System.MathF.Max(0.001f, s.Range - s.Deadzone);
        float x = System.MathF.Min(1f, (m - s.Deadzone) / span);
        float y = System.MathF.Pow(x, s.Curve);
        float o = s.AntiDeadzone + (1f - s.AntiDeadzone) * y;
        return System.MathF.CopySign(System.MathF.Min(1f, o), rollDeg);
    }

    /// <summary>
    /// <see cref="Steer"/> backwards: the roll (degrees, + left) a hand on a wheel turned by <paramref name="steer"/> would show
    /// (I26-011, Ghost Hand's drawn hand). Exact between the deadzone and full lock; a steer of 0 is a level wheel, full lock is
    /// <see cref="TiltSettings.Range"/>, so a hand rolled past either reads as a gap between the hand and the wheel.
    /// </summary>
    public static float WheelRoll(float steer, TiltSettings s)
    {
        float o = System.MathF.Min(1f, System.MathF.Abs(steer));
        if (o <= 0f) return 0f;
        float y = s.AntiDeadzone >= 1f ? 1f : System.MathF.Max(0f, (o - s.AntiDeadzone) / (1f - s.AntiDeadzone));
        float x = System.MathF.Pow(y, 1f / System.MathF.Max(0.001f, s.Curve));
        float span = System.MathF.Max(0.001f, s.Range - s.Deadzone);
        float roll = System.MathF.CopySign(s.Deadzone + x * span, steer);
        return s.Invert ? -roll : roll;
    }

    /// <summary><paramref name="v"/> rolled <paramref name="leftDeg"/> degrees to the left about <paramref name="forward"/> (the sense <see cref="RollLeftDegrees"/> reads).</summary>
    public static Vector3 RollLeft(Vector3 v, Vector3 forward, float leftDeg)
        => Vector3.Transform(v, Quaternion.CreateFromAxisAngle(Vector3.Normalize(forward), -leftDeg * (System.MathF.PI / 180f)));

    /// <summary>A trigger's travel (0..1) to a pedal's (0..1): its own deadzone, then its curve.</summary>
    public static float Pedal(float trigger, TiltSettings s)
    {
        if (trigger <= s.PedalDeadzone) return 0f;
        float x = System.MathF.Min(1f, (trigger - s.PedalDeadzone) / System.MathF.Max(0.001f, 1f - s.PedalDeadzone));
        return System.MathF.Pow(x, s.PedalCurve);
    }

    /// <summary>One step of the steer's smoothing toward <paramref name="target"/> over <paramref name="dtMs"/> (time constant <paramref name="tauMs"/>; 0 = none).</summary>
    public static float Smooth(float current, float target, float dtMs, float tauMs)
        => tauMs <= 0f ? target : current + (target - current) * (1f - System.MathF.Exp(-System.MathF.Max(0f, dtMs) / tauMs));

    /// <summary>A short, signed value for the engine's analog input (−32767..+32767).</summary>
    public static short ToAxis(float v) => (short)System.Math.Clamp((int)System.MathF.Round(v * 32767f), -32767, 32767);
}

/// <summary>Which hands may steer.</summary>
public enum TiltHands { Both, Left, Right }

/// <summary>How a hand takes the wheel: while its grip is held, a press on and a press off, or always.</summary>
public enum TiltActivate { Hold, Toggle, Always }

/// <summary>Where centre is: the hand's pose when it takes the wheel, or level with the car (plus an offset).</summary>
public enum TiltCenter { Grab, Level }

/// <summary>Tilt steering's tuning, as read from user://tilt.cfg (re-read while the game runs, so it can be tuned while driving).</summary>
public sealed class TiltSettings
{
    public bool On = true;
    /// <summary>Degrees of roll past the deadzone for full lock.</summary>
    public float Range = 90f;
    /// <summary>Degrees of roll around centre that do nothing.</summary>
    public float Deadzone = 2f;
    /// <summary>0..0.5: the steer the first degree past the deadzone already gives (for a game that ignores small inputs).</summary>
    public float AntiDeadzone;
    /// <summary>The curve's exponent: 1 straight, above 1 a softer centre, below 1 a sharper one.</summary>
    public float Curve = 1f;
    public bool Invert;
    /// <summary>Smoothing time constant in ms (0 = none).</summary>
    public float SmoothMs;
    public TiltHands Hands = TiltHands.Both;
    public TiltActivate Activate = TiltActivate.Hold;
    public TiltCenter Center = TiltCenter.Grab;
    /// <summary>Degrees added to the level centre (center = level): a hand held a little rolled counts as straight.</summary>
    public float CenterOffset;
    /// <summary>Right trigger accelerates, left trigger brakes.</summary>
    public bool Pedals = true;
    public float PedalDeadzone = 0.05f;
    public float PedalCurve = 1f;

    /// <summary>Named curves, as words for the file: the numbers are this port's own.</summary>
    public static readonly IReadOnlyDictionary<string, float> Curves = new Dictionary<string, float>
    {
        ["linear"] = 1f, ["relaxed"] = 1.75f, ["aggressive"] = 0.6f,
    };

    /// <summary>
    /// The settings from the file's keys (section.key, lower case). Anything missing or unreadable keeps its default and is
    /// named in <paramref name="problems"/>, so a typo while tuning is said, not silently ignored.
    /// </summary>
    public static TiltSettings Parse(IReadOnlyDictionary<string, string> kv, List<string> problems)
    {
        var s = new TiltSettings();
        bool Num(string key, ref float field, float lo, float hi)
        {
            if (!kv.TryGetValue(key, out var v)) return false;
            if (float.TryParse(v.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) && f >= lo && f <= hi) { field = f; return true; }
            problems.Add($"{key}={v} (a number from {lo.ToString(CultureInfo.InvariantCulture)} to {hi.ToString(CultureInfo.InvariantCulture)})");
            return false;
        }
        void Bool(string key, ref bool field)
        {
            if (!kv.TryGetValue(key, out var v)) return;
            switch (v.Trim().ToLowerInvariant()) { case "true" or "yes" or "on" or "1": field = true; break; case "false" or "no" or "off" or "0": field = false; break; default: problems.Add($"{key}={v} (true or false)"); break; }
        }
        void Word<T>(string key, ref T field) where T : struct, System.Enum
        {
            if (!kv.TryGetValue(key, out var v)) return;
            if (System.Enum.TryParse<T>(v.Trim(), true, out var e) && System.Enum.IsDefined(e)) field = e;
            else problems.Add($"{key}={v} ({string.Join(", ", System.Enum.GetNames<T>()).ToLowerInvariant()})");
        }
        Bool("steer.on", ref s.On);
        Num("steer.range", ref s.Range, 5f, 270f);
        Num("steer.deadzone", ref s.Deadzone, 0f, 45f);
        Num("steer.anti_deadzone", ref s.AntiDeadzone, 0f, 0.5f);
        if (kv.TryGetValue("steer.curve", out var curve) && Curves.TryGetValue(curve.Trim().ToLowerInvariant(), out var named)) s.Curve = named;
        else Num("steer.curve", ref s.Curve, 0.2f, 5f);
        Bool("steer.invert", ref s.Invert);
        Num("steer.smooth_ms", ref s.SmoothMs, 0f, 500f);
        Word("steer.hands", ref s.Hands);
        Word("steer.activate", ref s.Activate);
        Word("steer.center", ref s.Center);
        Num("steer.center_offset", ref s.CenterOffset, -90f, 90f);
        Bool("pedals.on", ref s.Pedals);
        Num("pedals.deadzone", ref s.PedalDeadzone, 0f, 0.5f);
        if (kv.TryGetValue("pedals.curve", out var pc) && Curves.TryGetValue(pc.Trim().ToLowerInvariant(), out var pn)) s.PedalCurve = pn;
        else Num("pedals.curve", ref s.PedalCurve, 0.2f, 5f);
        if (s.Deadzone >= s.Range) { problems.Add($"steer.deadzone {s.Deadzone} is not below steer.range {s.Range}: deadzone set to 0"); s.Deadzone = 0f; }
        return s;
    }

    /// <summary>One line for the log.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture,
        $"{(On ? "on" : "off")}, range {Range}°, deadzone {Deadzone}°, anti-deadzone {AntiDeadzone:0.###}, curve {Curve}, invert {Invert}, smooth {SmoothMs} ms, hands {Hands}, activate {Activate}, centre {Center}{(Center == TiltCenter.Level ? $" {CenterOffset:+0;-0;0}°" : "")}, pedals {(Pedals ? $"on (deadzone {PedalDeadzone}, curve {PedalCurve})" : "off")}").ToLowerInvariant();
}
