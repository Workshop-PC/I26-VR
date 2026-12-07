using System.Numerics;
using I76.Game.Vr;
using Xunit;

namespace I76.Game.Tests;

/// <summary>I26-VR tilt steering's arithmetic (Vr/TiltSteerMath.cs, board row I26-010): the roll read, the steer curve, the pedals, the file.</summary>
public sealed class TiltSteerMathTests
{
    private static readonly Vector3 Forward = new(0, 0, -1), Up = Vector3.UnitY;

    /// <summary>The up vector of a controller held level and pointing forward, then rolled by <paramref name="deg"/> (+ = top to the left).</summary>
    private static Vector3 RolledUp(float deg)
    {
        float r = deg * MathF.PI / 180f;
        return new Vector3(-MathF.Sin(r), MathF.Cos(r), 0);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(10f)]
    [InlineData(-35f)]
    [InlineData(90f)]
    [InlineData(-120f)]
    public void Roll_reads_the_angle_with_left_positive(float deg)
        => Assert.Equal(deg, TiltSteerMath.RollLeftDegrees(Forward, Up, RolledUp(deg)), 3);

    [Fact]
    public void Pitching_the_controller_forward_does_not_steer()
    {
        // tipped 40° nose down, no roll: up leans toward forward
        float p = 40f * MathF.PI / 180f;
        var up = new Vector3(0, MathF.Cos(p), -MathF.Sin(p));
        Assert.Equal(0f, TiltSteerMath.RollLeftDegrees(Forward, Up, up), 3);
    }

    [Fact]
    public void Turning_the_hand_left_or_right_does_not_steer()
    {
        // a yaw keeps up where it was
        Assert.Equal(0f, TiltSteerMath.RollLeftDegrees(Forward, Up, Up), 3);
    }

    [Fact]
    public void Level_up_is_the_car_up_square_to_forward()
    {
        var f = Vector3.Normalize(new Vector3(0, -0.5f, -1));   // pointing down a little
        var u = TiltSteerMath.LevelUp(f, Vector3.UnitY);
        Assert.Equal(0f, Vector3.Dot(u, f), 4);
        Assert.True(u.Y > 0.8f);
    }

    [Fact]
    public void Deadzone_gives_nothing_and_range_gives_full_lock()
    {
        var s = new TiltSettings { Range = 90, Deadzone = 2 };
        Assert.Equal(0f, TiltSteerMath.Steer(1.9f, s));
        Assert.Equal(0f, TiltSteerMath.Steer(-2f, s));
        Assert.Equal(1f, TiltSteerMath.Steer(90f, s), 4);
        Assert.Equal(-1f, TiltSteerMath.Steer(-150f, s), 4);
        Assert.Equal(0.5f, TiltSteerMath.Steer(46f, s), 4);   // halfway between 2 and 90, linear
    }

    [Fact]
    public void A_softer_curve_gives_less_steer_halfway()
    {
        var lin = new TiltSettings { Range = 90, Deadzone = 0 };
        var soft = new TiltSettings { Range = 90, Deadzone = 0, Curve = TiltSettings.Curves["relaxed"] };
        var sharp = new TiltSettings { Range = 90, Deadzone = 0, Curve = TiltSettings.Curves["aggressive"] };
        float l = TiltSteerMath.Steer(45f, lin), s = TiltSteerMath.Steer(45f, soft), a = TiltSteerMath.Steer(45f, sharp);
        Assert.True(s < l && l < a, $"relaxed {s} < linear {l} < aggressive {a}");
        Assert.InRange(s, 0.28f, 0.31f);   // 0.5 ^ 1.75
    }

    [Fact]
    public void Anti_deadzone_starts_the_steer_at_its_value()
    {
        var s = new TiltSettings { Range = 90, Deadzone = 2, AntiDeadzone = 0.1f };
        Assert.Equal(0f, TiltSteerMath.Steer(2f, s));
        Assert.InRange(TiltSteerMath.Steer(2.01f, s), 0.1f, 0.101f);
        Assert.InRange(TiltSteerMath.Steer(-2.01f, s), -0.101f, -0.1f);
        Assert.Equal(1f, TiltSteerMath.Steer(90f, s), 4);
    }

    [Fact]
    public void Invert_swaps_the_sides()
        => Assert.Equal(-TiltSteerMath.Steer(30f, new TiltSettings()), TiltSteerMath.Steer(30f, new TiltSettings { Invert = true }), 5);

    [Fact]
    public void Pedal_has_its_own_deadzone()
    {
        var s = new TiltSettings { PedalDeadzone = 0.05f };
        Assert.Equal(0f, TiltSteerMath.Pedal(0.05f, s));
        Assert.Equal(1f, TiltSteerMath.Pedal(1f, s), 4);
        Assert.InRange(TiltSteerMath.Pedal(0.525f, s), 0.49f, 0.51f);
    }

    [Fact]
    public void Smoothing_moves_part_way_and_none_jumps()
    {
        Assert.Equal(1f, TiltSteerMath.Smooth(0f, 1f, 16f, 0f));
        float half = TiltSteerMath.Smooth(0f, 1f, 30f, 30f);
        Assert.InRange(half, 0.62f, 0.64f);   // 1 - e^-1
    }

    [Fact]
    public void Axis_is_clamped_to_the_engine_range()
    {
        Assert.Equal(32767, TiltSteerMath.ToAxis(1.5f));
        Assert.Equal(-32767, TiltSteerMath.ToAxis(-1f));
        Assert.Equal(0, TiltSteerMath.ToAxis(0f));
    }

    [Fact]
    public void The_default_file_reads_as_the_defaults_with_no_complaint()
    {
        var problems = new List<string>();
        var s = TiltSettings.Parse(TiltSteer.ReadIni(TiltSteer.DefaultText), problems);
        Assert.Empty(problems);
        Assert.Equal(new TiltSettings().ToString(), s.ToString());
    }

    [Fact]
    public void A_typo_keeps_the_default_and_is_named()
    {
        var problems = new List<string>();
        var s = TiltSettings.Parse(TiltSteer.ReadIni("[steer]\nrange = ninety\ncurve = relaxed\nactivate = sometimes\n[pedals]\non = no"), problems);
        Assert.Equal(90f, s.Range);
        Assert.Equal(1.75f, s.Curve);
        Assert.Equal(TiltActivate.Hold, s.Activate);
        Assert.False(s.Pedals);
        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.StartsWith("steer.range=ninety"));
        Assert.Contains(problems, p => p.StartsWith("steer.activate=sometimes"));
    }

    [Fact]
    public void A_deadzone_past_the_range_is_refused()
    {
        var problems = new List<string>();
        var s = TiltSettings.Parse(new Dictionary<string, string> { ["steer.range"] = "10", ["steer.deadzone"] = "20" }, problems);
        Assert.Equal(0f, s.Deadzone);
        Assert.Single(problems);
    }
}
