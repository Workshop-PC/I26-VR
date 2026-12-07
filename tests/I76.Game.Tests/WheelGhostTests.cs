using System.Numerics;
using System.Text.Json;
using I76.Game.Vr;
using Xunit;
using Xunit.Abstractions;

namespace I76.Game.Tests;

/// <summary>
/// Ghost Hand on tilt steering (Vr/WheelGhost.cs, board row I26-011): the wheel read back from the steer, the grab events, and
/// made-up driving sessions written through WheelGhost and GhostHand and judged by the Lanes checker itself
/// (<c>ghost_hand_check.py</c>; those facts run where the checker is found, as in <see cref="BeG0nERecorderTests"/>).
/// The sessions copy tilt steering's own rules (TiltSteer.ReadFrame: grip 0.6 takes the wheel, 0.4 lets go, the centre where it
/// was taken, a lost controller lets go) through TiltSteerMath, the code the game runs.
/// </summary>
public sealed class WheelGhostTests(ITestOutputHelper output) : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "i26-wheelghost-" + Guid.NewGuid().ToString("N"));
    private long _now;
    private static readonly DateTime Stamp = new(2026, 12, 7, 18, 0, 0);

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    // ----- the arithmetic -----

    public static TheoryData<float, float, float, float, bool> Curves => new()
    {
        { 90f, 2f, 0f, 1f, false },        // the defaults
        { 60f, 4f, 0.1f, 1.75f, false },   // relaxed, with an anti-deadzone
        { 45f, 0f, 0f, 0.6f, true },       // aggressive, inverted
    };

    [Theory]
    [MemberData(nameof(Curves))]
    public void TheWheelRollUndoesTheSteerBetweenDeadzoneAndLock(float range, float deadzone, float anti, float curve, bool invert)
    {
        var s = new TiltSettings { Range = range, Deadzone = deadzone, AntiDeadzone = anti, Curve = curve, Invert = invert };
        for (float roll = deadzone + 0.5f; roll <= range; roll += 0.5f)
            foreach (float r in new[] { roll, -roll })
                Assert.True(MathF.Abs(TiltSteerMath.WheelRoll(TiltSteerMath.Steer(r, s), s) - r) < 0.05f, $"roll {r}");
        Assert.Equal(0f, TiltSteerMath.WheelRoll(TiltSteerMath.Steer(deadzone * 0.5f, s), s));   // inside the deadzone the wheel is level
        Assert.Equal(range, TiltSteerMath.WheelRoll(TiltSteerMath.Steer(range + 40f, s), s), 2);   // past lock it stays at lock (inverted or not)
    }

    [Fact]
    public void RollLeftTurnsAVectorByWhatRollLeftDegreesReads()
    {
        var forward = Vector3.Normalize(new Vector3(0.2f, 0.35f, -1f));
        var up = Vector3.Normalize(new Vector3(-0.1f, 1f, 0.3f));
        foreach (float d in new[] { -120f, -30f, -1f, 0f, 5f, 45f, 170f })
            Assert.Equal(d, TiltSteerMath.RollLeftDegrees(forward, up, TiltSteerMath.RollLeft(up, forward, d)), 2);
    }

    // ----- the grab events -----

    [Fact]
    public void GrabEventsFollowTheSqueezeAndTheWheel()
    {
        var g = new GhostHand(Path.Combine(_dir, "events"), () => _now, () => Stamp);
        g.Init("test", "test");
        g.VrOn();
        var w = new WheelGhost(g);
        var s = new TiltSettings();
        void Step(float grip, bool holds, bool live = true, bool tracked = true)
        {
            _now += 11_111;
            var right = new WheelHand(true, tracked, new Vector3(0.2f, -0.3f, -0.35f), -Vector3.UnitZ, Vector3.UnitY, grip, grip >= 0.6f, holds, 0f);
            w.Frame(default, right, live, 0f, 0f, s);
        }
        Step(0.1f, false);                     // a resting finger: nothing
        Step(0.45f, false);                    // a squeeze: start
        Step(0.2f, false);                     // eased off before 0.6: cancel
        Step(0.5f, false);                     // start
        Step(0.7f, true);                      // the wheel taken: done
        Step(0.9f, true);
        Step(0.35f, false);                    // let go with the grip still in: no new reach
        Step(0.38f, false);
        Step(0.1f, false);                     // eased off: armed again
        Step(0.5f, false);                     // start
        Step(0.6f, false, tracked: false);     // the controller lost: fail
        Step(0.5f, false, live: false);        // no car to drive: no reach
        Step(0.1f, false);
        Step(0.1f, true);                      // taken with no squeeze (activate = always): start and done at once
        g.VrOff();

        var events = File.ReadAllLines(g.FilePath!).Where(l => l.Contains(" E ")).Select(l => string.Join(' ', l.Split(' ')[2..])).ToArray();
        Assert.Equal(new[]
        {
            "grab_wheel_R start", "grab_wheel_R cancel",
            "grab_wheel_R start", "grab_wheel_R done",
            "grab_wheel_R start", "grab_wheel_R fail",
            "grab_wheel_R start", "grab_wheel_R done",
        }, events);
    }

    [Fact]
    public void AHandOnTheWheelIsDrawnAtTheWheelsAngle()
    {
        var g = new GhostHand(Path.Combine(_dir, "drawn"), () => _now, () => Stamp);
        g.Init("test", "test");
        g.VrOn();
        var s = new TiltSettings { Range = 30f, Deadzone = 0f };
        // the hand rolled 45 degrees left, the wheel at full lock (30): the drawn knuckle point is 15 degrees short of the real one
        var up = TiltSteerMath.RollLeft(Vector3.UnitY, -Vector3.UnitZ, 45f);
        new WheelGhost(g).Frame(default, new WheelHand(true, true, Vector3.Zero, -Vector3.UnitZ, up, 1f, true, true, 45f), true, 1f, 0f, s);
        g.VrOff();
        var lines = File.ReadAllLines(g.FilePath!);
        Vector3 P(string kind) => lines.Where(l => l.Contains($" {kind} R ")).Select(l => l.Split(' ')).Select(p =>
            new Vector3(float.Parse(p[^3], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[^2], System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(p[^1], System.Globalization.CultureInfo.InvariantCulture))).Single();
        Vector3 real = P("R"), drawn = P("G");
        Assert.Equal(WheelGhost.RimM, real.Length(), 3);
        Assert.Equal(WheelGhost.RimM, drawn.Length(), 3);
        Assert.Equal(2 * WheelGhost.RimM * MathF.Sin(7.5f * MathF.PI / 180f), Vector3.Distance(real, drawn), 3);
        Assert.Equal(30f, TiltSteerMath.RollLeftDegrees(-Vector3.UnitZ, Vector3.UnitY, drawn), 0);
    }

    // ----- the checker judges made-up driving sessions -----

    [BeG0nEFact]
    [Trait("Needs", "BeG0nE")]
    public void TheGhostHandCheckerJudgesTiltSteeringRight()
    {
        var clean = Judge(Drive("clean"));
        var a = clean.GetProperty("attempts").EnumerateArray().ToList();
        Assert.True(a.Count == 6 && a.All(x => x.GetProperty("done").GetBoolean() && x.GetProperty("gesture").GetString() == "grab_wheel_R"),
            clean.GetProperty("verdict").GetString());
        Assert.Empty(clean.GetProperty("jumps").EnumerateArray());
        Assert.Empty(clean.GetProperty("tracking").EnumerateArray());
        Assert.Equal("good", clean.GetProperty("quality").GetString());
        Assert.Equal(0, clean.GetProperty("hands").GetProperty("R").GetProperty("lag_frames").GetInt32());

        // smoothing (smooth_ms = 80) is a wheel that trails the hand: the checker finds it as lag
        var smooth = Judge(Drive("smooth"));
        int lag = smooth.GetProperty("hands").GetProperty("R").GetProperty("lag_frames").GetInt32();
        Assert.True(lag is >= 4 and <= 10, $"lag {lag}: {smooth.GetProperty("verdict").GetString()}");

        // the sim reads the hands at its 20 Hz tick, the recorder every frame: the wheel holds between ticks and catches up at each.
        // A held-then-stepped wheel lines up with the hand at every shift, so the checker reads it as no lag; it shows as a small
        // wander of the gap instead, under the checker's 3 cm for 30-degree rolls at 0.8 Hz (the tick is not a fault it reports)
        var tick = Judge(Drive("tick"));
        var tr = tick.GetProperty("hands").GetProperty("R");
        Assert.True(tr.GetProperty("wander_p95_m").GetDouble() is > 0.002 and < 0.03, tick.GetProperty("verdict").GetString());
        Assert.Equal("good", tick.GetProperty("quality").GetString());

        // a hand rolled past full lock: the wheel stops, the hand goes on
        var lockS = Judge(Drive("pastlock"));
        Assert.Contains("right hand wanders", lockS.GetProperty("verdict").GetString());

        // the controller lost while reaching: those grabs fail, the losses are found, hands 40 cm apart so not stacked. Which the
        // checker blames for each miss is its own matter: ghost_hand_check.py (Lanes 0.131.0) rounds a loss's time to 3 decimals
        // before testing it against the attempt, so a fail written on the very frame of the loss (as here, and as WheelGhost does
        // in a game) can land 0.1 ms past the attempt's end and read "not judged" (a Lanes tool idea, 2026-12-07)
        var lost = Judge(Drive("lost"));
        var la = lost.GetProperty("attempts").EnumerateArray().ToList();
        var failed = la.Where(x => !x.GetProperty("done").GetBoolean()).ToList();
        Assert.Equal(3, failed.Count);
        Assert.All(failed, x => Assert.Equal("fail", x.GetProperty("outcome").GetString()));
        Assert.Equal(6, la.Count(x => x.GetProperty("done").GetBoolean()));
        var losses = lost.GetProperty("tracking").EnumerateArray().ToList();
        Assert.Equal(3, losses.Count);
        Assert.All(losses, x => Assert.False(x.GetProperty("stacked").GetBoolean()));
    }

    private JsonElement Judge(string log)
    {
        var s = BeG0nE.Check("ghost-hand", "ghost_hand_check", log);
        output.WriteLine($"{Path.GetFileName(Path.GetDirectoryName(log))}: {s.GetProperty("verdict").GetString()} hands {s.GetProperty("hands")}");
        return s;
    }

    /// <summary>
    /// Six grabs of the right hand, 3 s each at 90 Hz: the grip squeezed in 0.2 s, two rolls of 30 degrees each way (0.8 Hz), the
    /// grip let out. The left hand rests 40 cm away, never grabbing. Tilt steering's rules as TiltSteer.ReadFrame runs them.
    /// </summary>
    private string Drive(string kind, double hz = 90, int grabs = 6)
    {
        var s = new TiltSettings
        {
            SmoothMs = kind == "smooth" ? 80f : 0f,
            Range = kind == "pastlock" ? 30f : 90f,
        };
        float amp = kind == "pastlock" ? 75f : 30f;
        int readEvery = kind == "tick" ? 4 : 1;
        var g = new GhostHand(Path.Combine(_dir, kind), () => _now, () => Stamp);
        g.Init("selftest", "test");
        _now = 0;
        g.VrOn();
        var w = new WheelGhost(g);
        var f = -Vector3.UnitZ;
        Vector3 rightAt = new(0.2f, -0.3f, -0.35f), leftAt = new(-0.2f, -0.3f, -0.35f);
        bool engaged = false, gripWas = false;
        Vector3 neutralF = f, neutralUp = Vector3.UnitY, frozenUp = Vector3.UnitY, frozenPos = rightAt;
        float steer = 0f;
        double dt = 1 / hz;
        int frame = 0;
        for (int k = 0; k < grabs; k++)
            for (double c = 0; c < 3.0; c += dt, frame++)
            {
                double t = k * 3.0 + c;
                _now = (long)(t * 1e6);
                float grip = (float)(c < 0.2 ? c / 0.2 : c < 2.7 ? 1 : c < 2.9 ? (2.9 - c) / 0.2 : 0);
                float roll = c is >= 0.2 and < 2.7 ? amp * (float)Math.Sin(2 * Math.PI * 0.8 * (c - 0.2)) : 0f;
                bool tracked = !(kind == "lost" && k % 2 == 0 && c is >= 0.08 and < 0.15);
                var wobble = new Vector3(0.01f * (float)Math.Sin(t * 3.1), 0.005f * (float)Math.Sin(t * 2.3), 0);
                Vector3 up = TiltSteerMath.RollLeft(Vector3.UnitY, f, roll), pos = rightAt + wobble;
                if (!tracked) (up, pos) = (frozenUp, frozenPos);   // Godot keeps the last pose of a lost controller
                (frozenUp, frozenPos) = (up, pos);

                if (frame % readEvery == 0)   // TiltSteer.ReadFrame, at the sim's read
                {
                    if (!tracked) { engaged = false; gripWas = false; }
                    else
                    {
                        bool down = gripWas ? grip > 0.4f : grip >= 0.6f;
                        if (down && !engaged) (engaged, neutralF, neutralUp) = (true, f, up);
                        else if (!down) engaged = false;
                        gripWas = down;
                    }
                    float target = engaged ? TiltSteerMath.Steer(TiltSteerMath.RollLeftDegrees(neutralF, neutralUp, up), s) : 0f;
                    steer = engaged ? TiltSteerMath.Smooth(steer, target, (float)(dt * 1000 * readEvery), s.SmoothMs) : 0f;
                }
                float rollNow = engaged ? TiltSteerMath.RollLeftDegrees(neutralF, neutralUp, up) : 0f;   // TiltSteer.HandNow
                var left = new WheelHand(true, true, leftAt - wobble, f, Vector3.UnitY, 0f, false, false, 0f);
                var right = new WheelHand(true, tracked, pos, f, up, grip, gripWas, engaged, rollNow);
                w.Frame(left, right, true, steer, 0f, s);
            }
        g.VrOff();
        return g.FilePath!;
    }
}
