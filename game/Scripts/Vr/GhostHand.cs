using System.Globalization;
using System.Text;

namespace I76.Game.Vr;

/// <summary>
/// BeG0nE's Ghost Hand recorder, ported line for line from the Lanes plugin's <c>begone/ghost-hand/ghosthand.h</c> (version 1): the
/// same file in the same folder, the same lines, so Lanes' rider files it and <c>ghost_hand_check.py</c> reads it.
/// <para>
/// Once a frame, all positions in the SAME space (metres): where each real controller is (<see cref="Real"/>, with its tracked flag),
/// where the game draws each hand (<see cref="Game"/>), the moving parts (<see cref="Part"/>; in I26 the wheel), what the mod measured
/// (<see cref="Value"/>), the buttons that matter (<see cref="Button"/>), then <see cref="Frame"/>. Around every hand gesture
/// <c>Event("grab_wheel", "start")</c> ... <c>Event("grab_wheel", "done" | "fail" | "cancel")</c>. A frame holds whatever arrived since
/// the last one, the last line of a kind winning.
/// </para>
/// <para>
/// It writes ONLY between <see cref="VrOn"/> and <see cref="VrOff"/>. One buffered text file per VR session,
/// <c>%LOCALAPPDATA%\BeG0nE\ghost-hand\&lt;game&gt;_&lt;yyyymmdd-hhmmss&gt;.ghl</c>, flushed once a second from <see cref="Frame"/>.
/// Thread-safe. Differences from the C header, none of which changes a line it would write: names with spaces get '_' in the header
/// and the file name; the clock does not overflow (see <see cref="JitterLog"/>).
/// </para>
/// Pure .NET: nothing here touches Godot, so the tests run it without the engine.
/// </summary>
public sealed class GhostHand
{
    public const int Version = 1;
    private const int BufferChars = 65536;
    private const int FlushAt = BufferChars - 256;
    private const long FlushUs = 1_000_000;
    /// <summary>A name or outcome in a line keeps 47 characters, white space made '_' (ghosthand.h's gh_word, ghosthand.lua's word()).</summary>
    private const int WordChars = 47;

    /// <summary>The recorder the game uses.</summary>
    public static GhostHand Shared { get; } = new();

    private readonly object _gate = new();
    private readonly string? _folder;
    private readonly Func<long> _clockUs;
    private readonly Func<DateTime> _localNow;
    private readonly StringBuilder _buf = new(BufferChars);
    private FileStream? _file;
    private volatile bool _on;
    private long _t0, _lastFlush;
    private string _game = "game", _runtime = "unknown";

    /// <param name="folder">Where the files go; null = <c>%LOCALAPPDATA%\BeG0nE\ghost-hand</c>. Tests give their own.</param>
    /// <param name="clockUs">A steady clock in microseconds; null = the Stopwatch.</param>
    /// <param name="localNow">The local time the file is named after.</param>
    public GhostHand(string? folder = null, Func<long>? clockUs = null, Func<DateTime>? localNow = null)
    {
        _folder = folder;
        _clockUs = clockUs ?? JitterLog.StopwatchUs;
        _localNow = localNow ?? (() => DateTime.Now);
    }

    public string? FilePath { get; private set; }

    public bool IsOn => _on;

    /// <summary>Names only, no file yet (the runtime as for <see cref="JitterLog.Init"/>).</summary>
    public void Init(string? game, string? runtime)
    {
        lock (_gate)
        {
            _game = JitterLog.Name(game, "game");
            _runtime = JitterLog.Name(runtime, "unknown");
        }
    }

    public void VrOn()
    {
        lock (_gate)
        {
            if (_on) return;
            string dir = _folder ?? JitterLog.DefaultFolder("ghost-hand");
            try
            {
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, $"{_game}_{_localNow():yyyyMMdd-HHmmss}.ghl");
                _file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                FilePath = path;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _file = null;
                return;
            }
            _t0 = _clockUs();
            _buf.Clear();
            _buf.Append(CultureInfo.InvariantCulture, $"#ghosthand {Version} game={_game} runtime={_runtime} pid={Environment.ProcessId}\n");
            _on = true;
            FlushLocked();
        }
    }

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

    /// <summary>A controller as the headset tracks it.</summary>
    public void Real(char side, bool tracked, float x, float y, float z) =>
        Put(now => $"{now} R {Side(side)} {(tracked ? 1 : 0)} {JitterLog.F4(x)} {JitterLog.F4(y)} {JitterLog.F4(z)}\n");

    /// <summary>The hand the game draws.</summary>
    public void Game(char side, float x, float y, float z) =>
        Put(now => $"{now} G {Side(side)} {JitterLog.F4(x)} {JitterLog.F4(y)} {JitterLog.F4(z)}\n");

    /// <summary>A moving part (in I26, the wheel's rim point the hand holds).</summary>
    public void Part(string? name, float x, float y, float z) =>
        Put(now => $"{now} P {Word(name)} {JitterLog.F4(x)} {JitterLog.F4(y)} {JitterLog.F4(z)}\n");

    /// <summary>What the mod measured; <c>&lt;gesture&gt;_need</c> gives the metres a gesture needs, so misses can be judged.</summary>
    public void Value(string? name, float v) =>
        Put(now => $"{now} V {Word(name)} {((double)v).ToString("F5", CultureInfo.InvariantCulture)}\n");

    public void Button(string? name, bool down) => Put(now => $"{now} B {Word(name)} {(down ? 1 : 0)}\n");

    /// <summary><paramref name="what"/>: start, done, fail or cancel.</summary>
    public void Event(string? name, string? what) => Put(now => $"{now} E {Word(name)} {Word(what)}\n");

    /// <summary>End of the frame; also the once-a-second flush.</summary>
    public void Frame()
    {
        if (!_on) return;
        Put(now => $"{now} F\n");
        lock (_gate)
        {
            if (_on && (_clockUs() - _lastFlush > FlushUs || _buf.Length > FlushAt)) FlushLocked();
        }
    }

    /// <summary>ghosthand.h's gh_word: empty is "?", space, tab and line breaks become '_', at most 47 characters.</summary>
    internal static string Word(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "?";
        var b = new StringBuilder(Math.Min(s.Length, WordChars));
        foreach (char ch in s)
        {
            if (b.Length == WordChars) break;
            b.Append(ch is ' ' or '\t' or '\n' or '\r' ? '_' : ch);
        }
        return b.ToString();
    }

    private static char Side(char side) => side is 'L' or 'l' ? 'L' : 'R';

    /// <summary>The line is built only while on, and timed inside the lock so two threads' lines stay in time order.</summary>
    private void Put(Func<long, string> line)
    {
        if (!_on) return;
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
}
