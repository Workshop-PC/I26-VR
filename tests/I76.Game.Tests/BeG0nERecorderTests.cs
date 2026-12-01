using System.Diagnostics;
using System.Text.Json;
using I76.Game.Vr;
using Xunit;

namespace I76.Game.Tests;

/// <summary>
/// The C# ports of BeG0nE's recorders (Vr/JitterLog.cs, Vr/GhostHand.cs) against the C headers they copy: the exact lines, and the
/// Lanes checkers' own made-up sessions written through the ports and judged by the checkers themselves
/// (<c>jitter_log_check.py</c>, <c>ghost_hand_check.py</c>; those facts run where the checkers are found, see <see cref="BeG0nE"/>).
/// Every file goes to a folder of the test's own: Lanes' rider files whatever lands in %LOCALAPPDATA%\BeG0nE as a VR session.
/// </summary>
public sealed class BeG0nERecorderTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "i26-begone-" + Guid.NewGuid().ToString("N"));
    private long _now;
    private static readonly DateTime Stamp = new(2026, 12, 1, 15, 4, 5);

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private JitterLog NewJitter() => new(_dir, () => _now, () => 1764597845123, () => Stamp);
    private GhostHand NewGhost() => new(_dir, () => _now, () => Stamp);

    private static string[] Lines(string path)
    {
        using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var r = new StreamReader(s);
        return r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    // ----- the jitter recorder -----

    [Fact]
    public void AFlatRunWritesNothing()
    {
        var j = NewJitter();
        j.Init("I26-VR", "flat");
        j.PoseYpr(1, 2, 3, 4, 5, 6);
        j.Present();
        j.Mark("never");
        j.VrOff();
        Assert.False(j.IsOn);
        Assert.False(Directory.Exists(_dir));
    }

    [Fact]
    public void JitterLinesAreTheCHeadersLines()
    {
        var j = NewJitter();
        j.Init("I26 VR", "OpenXRSimulator");
        _now = 1_000_000;
        j.VrOn();
        Assert.Equal(Path.Combine(_dir, "I26_VR_20261201-150405.jl"), j.FilePath);
        _now += 5;
        j.PoseYpr(12.3456f, -7.5f, 0.0004f, 0.12345f, 1.6f, -0.25f);
        _now += 1000;
        j.CameraQ(0, 0, 0, 1, 0, 1.6f, 0);
        _now += 1;
        j.HandQ('l', false, 0, 0, 0, 1, -0.2f, 1.1f, -0.3f);
        j.HandYpr('R', true, 90, 0, 0, 0.2f, 1.1f, -0.3f);
        j.Mark("session focused\nsecond line");
        _now += 4000;
        j.Present();
        j.VrOff();
        string[] l = Lines(j.FilePath!);
        Assert.Equal($"#jitterlog 1 game=I26_VR runtime=OpenXRSimulator pid={Environment.ProcessId} wall_ms=1764597845123", l[0]);
        Assert.Equal("5 P 12.346 -7.500 0.000 0.1235 1.6000 -0.2500", l[1]);
        Assert.Equal("1005 C 0.000 0.000 0.000 0.0000 1.6000 0.0000", l[2]);
        Assert.Equal("1006 L 0.000 0.000 0.000 -0.2000 1.1000 -0.3000 0", l[3]);
        Assert.Equal("1006 R 90.000 0.000 0.000 0.2000 1.1000 -0.3000 1", l[4]);
        Assert.Equal("1006 M session focused second line", l[5]);
        Assert.Equal("5006 F 0.000 0.000 0.000 0.0000 0.0000 0.0000", l[6]);
        Assert.Equal("#end", l[7]);
        Assert.Equal(8, l.Length);
    }

    [Theory]
    [InlineData(0, 30f, 0f, 0f)]     // a turn about y is yaw
    [InlineData(1, 0f, 20f, 0f)]     // about x is pitch
    [InlineData(2, 0f, 0f, 10f)]     // about z is roll
    public void QuaternionsGiveTheCHeadersAngles(int axis, float yaw, float pitch, float roll)
    {
        float deg = yaw + pitch + roll, h = deg * MathF.PI / 360f, s = MathF.Sin(h), c = MathF.Cos(h);
        var (y, p, r) = JitterLog.QToYpr(axis == 1 ? s : 0, axis == 0 ? s : 0, axis == 2 ? s : 0, c);
        Assert.Equal(yaw, y, 3);
        Assert.Equal(pitch, p, 3);
        Assert.Equal(roll, r, 3);
    }

    [Fact]
    public void LinesReachTheDiskOnceASecond()
    {
        var j = NewJitter();
        j.Init("I26-VR", "OpenXRSimulator");
        j.VrOn();
        _now = 10_000;
        j.PoseYpr(1, 0, 0, 0, 0, 0);
        j.Present();
        Assert.Single(Lines(j.FilePath!));              // the header only: less than a second since the last flush
        _now = 1_200_000;
        j.Present();
        Assert.Equal(4, Lines(j.FilePath!).Length);     // the header, P, F, F
        j.VrOff();
    }

    [Fact]
    public void ASecondVrOnKeepsTheSessionsFile()
    {
        var j = NewJitter();
        j.Init("I26-VR", "OpenXRSimulator");
        j.VrOn();
        string first = j.FilePath!;
        _now = 50;
        j.Mark("focus again");
        j.VrOn();
        j.VrOff();
        Assert.Equal(first, j.FilePath);
        Assert.Contains("50 M focus again", Lines(first));
    }

    [Theory]
    [InlineData("{\"file_format_version\":\"1.0.0\",\"runtime\":{\"name\":\"OpenXR Simulator\",\"library_path\":\".\\\\openxr_simulator.dll\"}}", "OpenXRSimulator")]
    [InlineData("{\"runtime\":{\"name\":\"SteamVR/OpenXR\"}}", "SteamVR/OpenXR")]
    [InlineData("{\"runtime\":{\"library_path\":\"x.dll\"}}", null)]
    [InlineData("{\"runtime\":{\"name\":\"  \"}}", null)]
    [InlineData("not json", null)]
    public void TheRuntimesNameComesFromItsManifest(string json, string? name) => Assert.Equal(name, OpenXrRuntime.FromManifest(json));

    // ----- Ghost Hand -----

    [Fact]
    public void GhostHandLinesAreTheCHeadersLines()
    {
        var g = NewGhost();
        g.Init("I26-VR", "OpenXRSimulator");
        g.VrOn();
        Assert.Equal(Path.Combine(_dir, "I26-VR_20261201-150405.ghl"), g.FilePath);
        _now = 7;
        g.Real('l', true, 0.1f, 1.2f, -0.33333f);
        g.Real('R', false, 0, 0, 0);
        g.Game('L', 0.12f, 1.2f, -0.3f);
        g.Part("wheel rim", 0, 1, -0.4f);
        g.Value("steer", -0.123456f);
        g.Button("LG", true);
        g.Event("grab wheel", "start");
        g.Event("", null);
        g.Value(new string('x', 60), 1);
        _now = 11_111;
        g.Frame();
        g.VrOff();
        string[] l = Lines(g.FilePath!);
        Assert.Equal($"#ghosthand 1 game=I26-VR runtime=OpenXRSimulator pid={Environment.ProcessId}", l[0]);
        Assert.Equal("7 R L 1 0.1000 1.2000 -0.3333", l[1]);
        Assert.Equal("7 R R 0 0.0000 0.0000 0.0000", l[2]);
        Assert.Equal("7 G L 0.1200 1.2000 -0.3000", l[3]);
        Assert.Equal("7 P wheel_rim 0.0000 1.0000 -0.4000", l[4]);
        Assert.Equal("7 V steer -0.12346", l[5]);
        Assert.Equal("7 B LG 1", l[6]);
        Assert.Equal("7 E grab_wheel start", l[7]);
        Assert.Equal("7 E ? ?", l[8]);
        Assert.Equal($"7 V {new string('x', 47)} 1.00000", l[9]);
        Assert.Equal("11111 F", l[10]);
        Assert.Equal("#end", l[11]);
    }

    [Fact]
    public void GhostHandWritesNothingOff()
    {
        var g = NewGhost();
        g.Real('L', true, 1, 2, 3);
        g.Frame();
        g.VrOff();
        Assert.False(Directory.Exists(_dir));
    }

    // ----- judged by the Lanes checkers -----

    /// <summary>jitter_log_check.py's own made-up sessions (its _synth), written through the C# port, judged as its selftest judges them.</summary>
    [BeG0nEFact]
    [Trait("Needs", "BeG0nE")]
    public void TheJitterCheckerJudgesThePortsLogsRight()
    {
        foreach (string kind in new[] { "smooth", "stepped", "lowrate", "stale", "lag", "still" })
        {
            var s = BeG0nE.Check("camera-jitter", "jitter_log_check", JitterSynth(kind));
            int turning = s.GetProperty("seconds_turning").GetInt32(), jitter = s.GetProperty("seconds_jitter").GetInt32();
            string quality = s.GetProperty("quality").GetString()!;
            var causes = s.GetProperty("causes").EnumerateArray().Select(c => c.GetString()!).ToList();
            string seen = $"{kind}: turning {turning}, jitter {jitter}, quality {quality}, causes [{string.Join("; ", causes)}]";
            bool ok = kind switch
            {
                "smooth" => jitter == 0 && quality == "good" && causes.Count == 0,
                "stepped" or "lowrate" => jitter >= turning - 1 && causes.Any(c => c.Contains("renewed less often")),
                "stale" => jitter >= turning - 1 && causes.Any(c => c.Contains("stale pose")),
                "lag" => jitter == 0 && causes.Any(c => c.Contains("trails the pose")),
                _ => quality == "no-movement",
            };
            Assert.True(ok, seen);
        }
    }

    /// <summary>ghost_hand_check.py's own made-up racking sessions (its _synth), written through the C# port.</summary>
    [BeG0nEFact]
    [Trait("Needs", "BeG0nE")]
    public void TheGhostHandCheckerJudgesThePortsLogsRight()
    {
        var clean = BeG0nE.Check("ghost-hand", "ghost_hand_check", GhostSynth("clean"));
        var a = clean.GetProperty("attempts").EnumerateArray().ToList();
        Assert.True(a.Count == 6 && a.All(x => x.GetProperty("done").GetBoolean()), clean.GetProperty("verdict").GetString());
        Assert.Empty(clean.GetProperty("jumps").EnumerateArray());
        Assert.Empty(clean.GetProperty("tracking").EnumerateArray());
        Assert.Equal("good", clean.GetProperty("quality").GetString());

        var lag = BeG0nE.Check("ghost-hand", "ghost_hand_check", GhostSynth("lag"));
        Assert.Equal(3, lag.GetProperty("hands").GetProperty("L").GetProperty("lag_frames").GetInt32());

        var lost = BeG0nE.Check("ghost-hand", "ghost_hand_check", GhostSynth("lost"));
        var tracking = lost.GetProperty("tracking").EnumerateArray().ToList();
        Assert.NotEmpty(tracking);
        Assert.All(tracking, x => Assert.True(x.GetProperty("stacked").GetBoolean()));
        Assert.Contains("occlusion", lost.GetProperty("verdict").GetString());
    }

    /// <summary>jitter_log_check.py's _synth, through PoseQ / CameraQ, so the quaternion sums are in the test too.</summary>
    private string JitterSynth(string kind, double hz = 90, double seconds = 8, double turnDegS = 30)
    {
        var j = new JitterLog(Path.Combine(_dir, kind), () => _now, () => 0, () => Stamp);
        j.Init("selftest", "none");
        _now = 0;
        j.VrOn();
        double dt = 1 / hz;
        int n = (int)(seconds * hz);
        double? last = null, prev = null;
        for (int i = 0; i < n; i++)
        {
            double t = i * dt;
            double pose = kind == "still" ? 0 : turnDegS * t;
            if (kind == "stale" && i % 2 == 1) pose = last!.Value;
            _now = (long)(t * 1e6);
            Q(pose, (qy, qw) => j.PoseQ(0, qy, 0, qw, 0, 1.6f, 0));
            bool write = !(kind == "stepped" && i % 3 != 0) && !(kind == "lowrate" && i % 2 != 0);
            double cam = kind == "lag" && prev is not null ? prev.Value : pose;
            _now = (long)((t + 0.001) * 1e6);
            if (write) Q(cam, (qy, qw) => j.CameraQ(0, qy, 0, qw, 0, 1.6f, 0));
            _now = (long)((t + 0.005) * 1e6);
            j.Present();
            (prev, last) = (last, pose);
        }
        j.VrOff();
        return j.FilePath!;

        static void Q(double yawDeg, Action<float, float> use) => use((float)Math.Sin(yawDeg * Math.PI / 360), (float)Math.Cos(yawDeg * Math.PI / 360));
    }

    /// <summary>ghost_hand_check.py's _synth: six racks, the left hand pulling back 8 cm from a gun hand at the origin.</summary>
    private string GhostSynth(string kind, double hz = 90, int racks = 6)
    {
        var g = new GhostHand(Path.Combine(_dir, kind), () => _now, () => Stamp);
        g.Init("selftest", "test");
        _now = 0;
        g.VrOn();
        double t = 0, dt = 1 / hz, need = 0.06;
        int lag = kind == "lag" ? 3 : 0;
        var hist = new List<(double X, double Y, double Z)>();
        for (int r = 0; r < racks; r++)
        {
            int n = (int)(0.6 * hz);
            _now = (long)(t * 1e6);
            g.Value("rack_need", (float)need);
            g.Event("rack", "start");
            double reached = 0;
            for (int i = 0; i < n; i++)
            {
                double ph = Math.Sin(Math.PI * i / (n - 1)), pull = 0.08 * ph;
                var left = (X: 0.0, Y: 0.0, Z: 0.30 - pull);
                var right = (X: 0.0, Y: 0.0, Z: 0.0);
                bool tracked = !(kind == "lost" && r % 2 == 0 && n / 3 < i && i < n / 2);
                if (!tracked) left = (0.0, 0.0, 0.12);   // stacked over the gun hand while hidden
                hist.Add(left);
                var drawn = hist[Math.Max(0, hist.Count - 1 - lag)];
                drawn = (drawn.X + 0.02, drawn.Y, drawn.Z);
                double ratio = Math.Min(1.0, Math.Max(0.0, (0.30 - Math.Abs(left.Z - right.Z)) / need));
                reached = Math.Max(reached, ratio);
                _now = (long)(t * 1e6);
                g.Real('L', tracked, (float)left.X, (float)left.Y, (float)left.Z);
                g.Real('R', true, (float)right.X, (float)right.Y, (float)right.Z);
                g.Game('L', (float)drawn.X, (float)drawn.Y, (float)drawn.Z);
                g.Value("rack", (float)ratio);
                g.Frame();
                t += dt;
            }
            bool ok = reached >= 1.0 && !(kind == "lost" && r % 2 == 0);
            _now = (long)(t * 1e6);
            g.Event("rack", ok ? "done" : "fail");
            for (int i = 0; i < (int)(0.3 * hz); i++)
            {
                _now = (long)(t * 1e6);
                hist.Add((0, 0, 0.30));
                g.Real('L', true, 0, 0, 0.30f);
                g.Real('R', true, 0, 0, 0);
                g.Game('L', 0.02f, 0, 0.30f);
                g.Frame();
                t += dt;
            }
        }
        g.VrOff();
        return g.FilePath!;
    }
}

/// <summary>A fact that needs the Lanes BeG0nE checkers and Python; skipped without them.</summary>
public sealed class BeG0nEFactAttribute : FactAttribute
{
    public BeG0nEFactAttribute()
    {
        if (BeG0nE.Dir is null)
            Skip = "set BEGONE_DIR to the Lanes plugin's begone/ folder (or install Lanes) to judge the recorders' files with its checkers";
    }
}

/// <summary>Where the checkers are: BEGONE_DIR, else the newest Lanes in the home folder's Claude plugin cache. Python: BEGONE_PYTHON or python.</summary>
public static class BeG0nE
{
    public static string? Dir { get; } = Find();

    private static string? Find()
    {
        if (Environment.GetEnvironmentVariable("BEGONE_DIR") is { Length: > 0 } d)
            return Directory.Exists(d) ? d : null;
        string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "plugins", "cache", "lanes-plugin", "lanes");
        if (!Directory.Exists(cache)) return null;
        return Directory.GetDirectories(cache)
            .Select(v => (Ver: Version.TryParse(Path.GetFileName(v), out var x) ? x : null, Dir: Path.Combine(v, "begone")))
            .Where(v => v.Ver is not null && File.Exists(Path.Combine(v.Dir, "camera-jitter", "jitter_log_check.py")))
            .OrderByDescending(v => v.Ver)
            .Select(v => v.Dir)
            .FirstOrDefault();
    }

    /// <summary>Runs the checker's own check() on the file (python -I, the checker imported from its folder) and returns its summary.</summary>
    public static JsonElement Check(string tool, string module, string log)
    {
        var psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("BEGONE_PYTHON") is { Length: > 0 } p ? p : "python")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
        };
        foreach (string a in new[] { "-I", "-c", "import sys, json; sys.path.insert(0, sys.argv[1]); m = __import__(sys.argv[2]); print(json.dumps(m.check(sys.argv[3]), default=str))",
                     Path.Combine(Dir!, tool), module, log })
            psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        string stdout = proc.StandardOutput.ReadToEnd(), stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        Assert.True(proc.ExitCode == 0, $"{module} failed on {log}: {stderr}");
        return JsonDocument.Parse(stdout).RootElement.Clone();
    }
}
