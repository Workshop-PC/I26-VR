using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace I76.Game.Vr;

/// <summary>
/// BeG0nE's Camera Jitter recorder, ported line for line from the Lanes plugin's <c>begone/camera-jitter/jitterlog.h</c> (version 1):
/// the same file in the same folder, the same line kinds, so Lanes' rider files it and <c>jitter_log_check.py</c> reads it.
/// <para>
/// It writes down three moments a frame: the headset pose as read (<c>P</c>), the camera as placed (<c>C</c>) and a picture going out
/// (<c>F</c>), plus each controller read (<c>L</c>/<c>R</c> with a tracked flag, for Occlusion Drift) and free-text marks (<c>M</c>).
/// It writes ONLY between <see cref="VrOn"/> and <see cref="VrOff"/>: a flat run writes nothing.
/// </para>
/// <para>
/// One buffered text file per VR session, <c>%LOCALAPPDATA%\BeG0nE\jitter\&lt;game&gt;_&lt;yyyymmdd-hhmmss&gt;.jl</c>, flushed once a
/// second from <see cref="Present"/>. Thread-safe. Rotations are yaw / pitch / roll in degrees; <see cref="PoseQ"/> and friends convert
/// a quaternion in the OpenXR convention (x right, y up, z back), which is Godot's too. The checker compares the camera with the pose,
/// so both must be logged in the same space.
/// </para>
/// Differences from the C header, none of which changes a line the C header would write: names with spaces get '_' (a space would
/// break the header's <c>key=value</c> list and the file name); a mark too long for the C header's 200-byte line is cut instead of
/// dropped, and a line break in it becomes a space; <c>'l'</c> counts as the left hand; the clock does not overflow after ten days of
/// uptime (the header's <c>QuadPart * 1000000 / freq</c> does, on a 10 MHz counter).
/// Pure .NET: nothing here touches Godot, so the tests run it without the engine.
/// </summary>
public sealed class JitterLog
{
    public const int Version = 1;
    /// <summary>Written out when fuller than <see cref="FlushAt"/> or older than <see cref="FlushUs"/>; a line that would not fit flushes first.</summary>
    private const int BufferChars = 65536;
    private const int FlushAt = BufferChars - 256;
    private const long FlushUs = 1_000_000;
    /// <summary>The C header keeps 63 characters of each name (a 64-byte array).</summary>
    private const int NameChars = 63;
    /// <summary>The C header's mark line is 200 bytes with its time and kind; the text gets what is left, with room to spare.</summary>
    private const int MarkChars = 176;
    private const double Rad2Deg = 57.2957795;

    /// <summary>The recorder the game uses.</summary>
    public static JitterLog Shared { get; } = new();

    private readonly object _gate = new();
    private readonly string? _folder;
    private readonly Func<long> _clockUs;
    private readonly Func<long> _wallMs;
    private readonly Func<DateTime> _localNow;
    private readonly StringBuilder _buf = new(BufferChars);
    private FileStream? _file;
    private volatile bool _on;
    private long _t0, _lastFlush;
    private string _game = "game", _runtime = "unknown";

    /// <param name="folder">Where the files go; null = <c>%LOCALAPPDATA%\BeG0nE\jitter</c>. Tests give their own (Lanes' rider files
    /// whatever lands in the real folder as a VR session).</param>
    /// <param name="clockUs">A steady clock in microseconds; null = <see cref="Stopwatch"/>.</param>
    /// <param name="wallMs">The PC's clock, ms since 1970, written once in the header (frames.py lines a recording up with it).</param>
    /// <param name="localNow">The local time the file is named after.</param>
    public JitterLog(string? folder = null, Func<long>? clockUs = null, Func<long>? wallMs = null, Func<DateTime>? localNow = null)
    {
        _folder = folder;
        _clockUs = clockUs ?? StopwatchUs;
        _wallMs = wallMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        _localNow = localNow ?? (() => DateTime.Now);
    }

    /// <summary>The file of the session now running, or the last one.</summary>
    public string? FilePath { get; private set; }

    public bool IsOn => _on;

    /// <summary>
    /// Names only, no file yet. <paramref name="runtime"/> says WHERE the session ran and the checker never pools places: "flat" for a
    /// flat run, else the headset runtime's own name with no spaces; "sim" in it marks the simulator.
    /// </summary>
    public void Init(string? game, string? runtime)
    {
        lock (_gate)
        {
            _game = Name(game, "game");
            _runtime = Name(runtime, "unknown");
        }
    }

    /// <summary>Opens the session's file; logging starts. A second call while on does nothing.</summary>
    public void VrOn()
    {
        lock (_gate)
        {
            if (_on) return;
            string dir = _folder ?? DefaultFolder("jitter");
            try
            {
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, $"{_game}_{_localNow():yyyyMMdd-HHmmss}.jl");
                _file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                FilePath = path;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _file = null;   // as the C header: no file, no logging
                return;
            }
            _t0 = _clockUs();
            _buf.Clear();
            _buf.Append(CultureInfo.InvariantCulture,
                $"#jitterlog {Version} game={_game} runtime={_runtime} pid={Environment.ProcessId} wall_ms={_wallMs()}\n");
            _on = true;
            FlushLocked();
        }
    }

    /// <summary>Flushes and closes; logging stops.</summary>
    public void VrOff()
    {
        lock (_gate)
        {
            if (!_on) return;
            _on = false;
            _buf.Append("#end\n");
            FlushLocked();
            _file?.Dispose();
            _file = null;
        }
    }

    public void PoseYpr(float yawDeg, float pitchDeg, float rollDeg, float x, float y, float z) => Write('P', yawDeg, pitchDeg, rollDeg, x, y, z, -1);
    public void CameraYpr(float yawDeg, float pitchDeg, float rollDeg, float x, float y, float z) => Write('C', yawDeg, pitchDeg, rollDeg, x, y, z, -1);

    public void PoseQ(float qx, float qy, float qz, float qw, float x, float y, float z)
    {
        if (!_on) return;
        var (yaw, pitch, roll) = QToYpr(qx, qy, qz, qw);
        Write('P', yaw, pitch, roll, x, y, z, -1);
    }

    public void CameraQ(float qx, float qy, float qz, float qw, float x, float y, float z)
    {
        if (!_on) return;
        var (yaw, pitch, roll) = QToYpr(qx, qy, qz, qw);
        Write('C', yaw, pitch, roll, x, y, z, -1);
    }

    /// <summary>One controller read: <paramref name="side"/> 'L' or 'R'; <paramref name="tracked"/> false when the runtime lost it.</summary>
    public void HandYpr(char side, bool tracked, float yawDeg, float pitchDeg, float rollDeg, float x, float y, float z) =>
        Write(Side(side), yawDeg, pitchDeg, rollDeg, x, y, z, tracked ? 1 : 0);

    public void HandQ(char side, bool tracked, float qx, float qy, float qz, float qw, float x, float y, float z)
    {
        if (!_on) return;
        var (yaw, pitch, roll) = QToYpr(qx, qy, qz, qw);
        Write(Side(side), yaw, pitch, roll, x, y, z, tracked ? 1 : 0);
    }

    /// <summary>A picture went out; also the once-a-second flush.</summary>
    public void Present()
    {
        if (!_on) return;
        Write('F', 0, 0, 0, 0, 0, 0, -1);
        lock (_gate)
        {
            if (_on && (_clockUs() - _lastFlush > FlushUs || _buf.Length > FlushAt)) FlushLocked();
        }
    }

    /// <summary>A free-text line, e.g. "session focused".</summary>
    public void Mark(string? text)
    {
        if (!_on || text is null) return;
        string t = text.Replace('\r', ' ').Replace('\n', ' ');
        if (t.Length > MarkChars) t = t[..MarkChars];
        Put(now => string.Create(CultureInfo.InvariantCulture, $"{now} M {t}\n"));
    }

    /// <summary>jitterlog.h's jl_q_to_ypr, the same sums in single precision: yaw about y, pitch about x, roll about z, degrees.</summary>
    public static (float Yaw, float Pitch, float Roll) QToYpr(float qx, float qy, float qz, float qw)
    {
        float sp = 2.0f * (qw * qx - qy * qz);
        if (sp > 1.0f) sp = 1.0f;
        if (sp < -1.0f) sp = -1.0f;
        float yaw = (float)Math.Atan2(2.0f * (qw * qy + qx * qz), 1.0f - 2.0f * (qy * qy + qx * qx)) * (float)Rad2Deg;
        float pitch = (float)Math.Asin(sp) * (float)Rad2Deg;
        float roll = (float)Math.Atan2(2.0f * (qw * qz + qx * qy), 1.0f - 2.0f * (qx * qx + qz * qz)) * (float)Rad2Deg;
        return (yaw, pitch, roll);
    }

    private void Write(char kind, float yaw, float pitch, float roll, float x, float y, float z, int extra)
    {
        if (!_on) return;
        Put(now =>
        {
            var c = CultureInfo.InvariantCulture;
            string head = string.Create(c, $"{now} {kind} {F3(yaw)} {F3(pitch)} {F3(roll)} {F4(x)} {F4(y)} {F4(z)}");
            return extra < 0 ? head + "\n" : string.Create(c, $"{head} {extra}\n");
        });
    }

    /// <summary>Times the line inside the lock, so lines from two threads are in time order in the file.</summary>
    private void Put(Func<long, string> line)
    {
        lock (_gate)
        {
            if (!_on) return;
            string s = line(_clockUs() - _t0);
            if (_buf.Length + s.Length >= BufferChars) FlushLocked();
            _buf.Append(s);
        }
    }

    private void FlushLocked()
    {
        if (_file is not null && _buf.Length > 0)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(_buf.ToString());
                _file.Write(bytes, 0, bytes.Length);
                _file.Flush();
            }
            catch (IOException) { /* a full disk loses lines, never the game */ }
            _buf.Clear();
        }
        _lastFlush = _clockUs();
    }

    private static char Side(char side) => side is 'L' or 'l' ? 'L' : 'R';

    internal static string F3(float v) => ((double)v).ToString("F3", CultureInfo.InvariantCulture);
    internal static string F4(float v) => ((double)v).ToString("F4", CultureInfo.InvariantCulture);

    /// <summary>A name as the header and the file name can carry it: no white space, at most 63 characters, never empty.</summary>
    internal static string Name(string? s, string fallback)
    {
        if (string.IsNullOrEmpty(s)) return fallback;
        var b = new StringBuilder(Math.Min(s.Length, NameChars));
        foreach (char ch in s)
        {
            if (b.Length == NameChars) break;
            b.Append(char.IsWhiteSpace(ch) ? '_' : ch);
        }
        return b.ToString();
    }

    /// <summary><c>%LOCALAPPDATA%\BeG0nE\&lt;tool&gt;</c>, or a folder of that name here when there is no LOCALAPPDATA (as the C header).</summary>
    internal static string DefaultFolder(string tool)
    {
        string? local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        return Path.Combine(string.IsNullOrEmpty(local) ? "." : local, "BeG0nE", tool);
    }

    /// <summary>Microseconds of a steady clock, without the overflow of ticks * 1e6 / frequency.</summary>
    internal static long StopwatchUs()
    {
        long t = Stopwatch.GetTimestamp(), f = Stopwatch.Frequency;
        return t / f * 1_000_000 + t % f * 1_000_000 / f;
    }
}
