using System.Numerics;

namespace I76.Game.Vr;

/// <summary>One hand as Ghost Hand sees it in a frame: the controller in the XR origin's space (metres) and what tilt steering made of it.</summary>
/// <param name="Present">The controller node exists (false: nothing is written for this side).</param>
/// <param name="Tracked">The runtime tracks it this frame.</param>
/// <param name="Pos">The grip pose's place.</param>
/// <param name="Forward">The grip pose's forward (−Z, along the fist).</param>
/// <param name="Up">The grip pose's up (+Y).</param>
/// <param name="Grip">The grip's travel, 0..1.</param>
/// <param name="GripDown">The grip counts as held (tilt steering's 0.6 on / 0.4 off).</param>
/// <param name="Holds">Tilt steering has this hand on the wheel (its state as the last tick left it: it holds through a pause).</param>
/// <param name="Roll">Its roll from centre for THIS frame's pose, degrees, + left (meaningful only while <paramref name="Holds"/>).</param>
public readonly record struct WheelHand(bool Present, bool Tracked, Vector3 Pos, Vector3 Forward, Vector3 Up, float Grip, bool GripDown, bool Holds, float Roll);

/// <summary>
/// Ghost Hand for I26-VR's tilt steering (board row I26-011; notes VR-DESIGN section 16). Each frame, into <see cref="GhostHand"/>:
/// <list type="bullet">
/// <item><c>R</c>: each controller's <b>knuckle point</b>, <see cref="RimM"/> up its grip axis, with its tracked flag. The roll steers,
/// and a roll about the fist does not move the controller's own place, so a point off the axis is what shows it.</item>
/// <item><c>G</c>: the same point on the hand the game drives: while the hand holds a live wheel, rolled to the angle the wheel was
/// turned to (the steer last sent, read back through the curve: <see cref="TiltSteerMath.WheelRoll"/>); else the controller's own
/// point. The gap is then what the wheel did not follow: smoothing (the checker reads it as lag), the wait for the sim's next tick
/// (a held-then-stepped wheel: a small wander, not lag), the deadzone, a hand past full lock, two hands that disagree (each
/// against their mean).</item>
/// <item><c>V</c>: <c>steer</c>, <c>wheel_deg</c>, <c>pedal</c>, each holding hand's <c>roll_L</c>/<c>roll_R</c>, and each grip's travel as
/// <c>grab_wheel_L</c>/<c>grab_wheel_R</c> (the checker reports its highest in an attempt as "mod max").</item>
/// <item><c>B</c>: <c>grip_L</c>, <c>grip_R</c>, held as tilt steering counts it.</item>
/// <item><c>E</c>: <c>grab_wheel_L</c>/<c>_R</c>: <c>start</c> when the grip passes <see cref="SqueezeStart"/> (or the hand takes the wheel
/// at once; after letting go, only once the grip has eased below it again), <c>done</c> when it holds the wheel, <c>cancel</c> when the squeeze ends first or the wheel stops being there to take
/// (no driving), <c>fail</c> when the controller loses tracking during it.</item>
/// </list>
/// Then <c>F</c>. Pure .NET, so a test writes a made-up session through it and the Lanes checker judges the file.
/// </summary>
public sealed class WheelGhost
{
    /// <summary>The knuckle point's distance up the grip axis (metres): about where the hand sits on a rim.</summary>
    public const float RimM = 0.10f;
    /// <summary>A squeeze this far counts as reaching for the wheel (half of tilt steering's 0.6, so a resting finger is not an attempt).</summary>
    public const float SqueezeStart = 0.3f;

    private readonly GhostHand _g;
    private readonly Side _left = new('L'), _right = new('R');

    private sealed class Side
    {
        public readonly char Id;
        public readonly string Gesture;
        public bool Trying, Held, Armed = true;
        public Side(char id) { Id = id; Gesture = $"grab_wheel_{id}"; }
    }

    public WheelGhost(GhostHand g) => _g = g;

    /// <param name="wheelLive">There is a wheel to take: tilt steering is on and a car is being driven (<see cref="TiltSteer.WheelLive"/>).</param>
    /// <param name="steer">The steer tilt steering last sent, −1..+1, + left (after its smoothing).</param>
    /// <param name="pedal">The pedal it sent, −1 (brake) .. +1 (throttle).</param>
    public void Frame(in WheelHand left, in WheelHand right, bool wheelLive, float steer, float pedal, TiltSettings s)
    {
        if (!_g.IsOn) return;
        float wheel = wheelLive ? TiltSteerMath.WheelRoll(steer, s) : 0f;
        Hand(_left, left, wheelLive, wheel);
        Hand(_right, right, wheelLive, wheel);
        if (wheelLive)
        {
            _g.Value("steer", steer);
            _g.Value("wheel_deg", wheel);
            _g.Value("pedal", pedal);
        }
        _g.Frame();
    }

    private void Hand(Side side, in WheelHand h, bool wheelLive, float wheelRoll)
    {
        if (!h.Present)
        {
            Close(side, "cancel");
            side.Held = false;
            side.Armed = true;
            return;
        }
        Vector3 real = h.Pos + Vector3.Normalize(h.Up) * RimM;
        bool onWheel = wheelLive && h.Holds;
        Vector3 drawn = onWheel
            ? h.Pos + Vector3.Normalize(TiltSteerMath.RollLeft(h.Up, h.Forward, wheelRoll - h.Roll)) * RimM
            : real;
        _g.Real(side.Id, h.Tracked, real.X, real.Y, real.Z);
        _g.Game(side.Id, drawn.X, drawn.Y, drawn.Z);
        _g.Value(side.Gesture, h.Grip);
        _g.Button($"grip_{side.Id}", h.GripDown);
        if (onWheel) _g.Value($"roll_{side.Id}", h.Roll);

        if (h.Holds && !side.Held)
        {
            if (!side.Trying) _g.Event(side.Gesture, "start");   // taken at once (activate = always, or a grip already down)
            side.Trying = false;
            _g.Event(side.Gesture, "done");
        }
        else if (!h.Holds)
        {
            if (side.Held) side.Armed = false;   // just let go, the grip maybe still in: not a new reach until it eases off
            else if (h.Grip < SqueezeStart) side.Armed = true;
            if (side.Trying && !h.Tracked) Close(side, "fail");
            else if (side.Trying && (h.Grip < SqueezeStart || !wheelLive)) Close(side, "cancel");
            else if (!side.Trying && side.Armed && wheelLive && h.Tracked && h.Grip >= SqueezeStart)
            {
                side.Trying = true;
                _g.Event(side.Gesture, "start");
            }
        }
        side.Held = h.Holds;
    }

    private void Close(Side side, string what)
    {
        if (!side.Trying) return;
        side.Trying = false;
        _g.Event(side.Gesture, what);
    }
}
