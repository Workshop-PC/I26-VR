using Godot;
using I76.Game.Ui;

namespace I76.Game.Boot;

/// <summary>
/// I26-VR: one log line every time the scene tree's pause changes, naming what holds it (board row I26-009).
/// In a run on 2026-12-07 the fps-log lines stopped for about 30 s while frames and the GPU ran on: the game had paused
/// itself and nothing said why. About thirty places set <c>GetTree().Paused</c>; rather than touch each, this node
/// runs while paused, notices the change at the next frame, and says which of Main's known holders is open then.
/// A pause set and lifted within one frame (the first tick's step) is not seen, on purpose. The line for the game running again
/// names what held the pause when it began too: by the time the watch sees it lifted, its holder has usually closed (the
/// loading card's fade read "none of the known holders" there in the 2026-12-07 simulator run).
/// </summary>
public partial class Main
{
    private sealed partial class PauseWatch : Node
    {
        public required Main Host { get; init; }
        private bool _was;
        private ulong _sinceMs;
        private int _sinceFrame;
        private string _heldBy = "";

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            _was = GetTree().Paused;
            _sinceMs = Time.GetTicksMsec();
            _sinceFrame = Host._frames;
            _heldBy = Host.PauseHolders();
            if (_was) GD.Print($"pause: the game is paused as the mission starts ({_heldBy})");
        }

        public override void _Process(double delta)
        {
            bool now = GetTree().Paused;
            if (now == _was) return;
            ulong ms = Time.GetTicksMsec();
            string holders = Host.PauseHolders();
            if (now) GD.Print($"pause: the game is paused at frame {Host._frames} ({holders})");
            else GD.Print($"pause: the game runs again at frame {Host._frames}, after {ms - _sinceMs} ms and {Host._frames - _sinceFrame} frames paused (when it paused: {_heldBy}; now: {holders})");
            if (now) _heldBy = holders;
            (_was, _sinceMs, _sinceFrame) = (now, ms, Host._frames);
        }
    }

    /// <summary>The loading card is fading out to the mission, with the game held still (Main._Ready).</summary>
    private bool _cardFading;

    /// <summary>What is open that pauses the game, in words, for the pause log; every holder that is open is named.</summary>
    private string PauseHolders()
    {
        var open = new System.Collections.Generic.List<string>();
        if (_menu is { End: { } end }) open.Add($"the mission-end menu: {end.Message ?? "no message"}{(end.Cheated ? ", cheated" : "")}");
        else if (_menu is not null) open.Add("the Esc menu");
        if (_picture is not null) open.Add("the map or notepad");
        if (_dev is not null) open.Add("the Developer panel");
        if (_gamePaused) open.Add("the Pause key");
        if (GetNodeOrNull<MoviePlayer>("Movie") is not null) open.Add("a movie");
        if (_cardFading) open.Add("the loading card fading out");
        else if (_loading) open.Add("the loading card");
        if (_ended) open.Add("the mission has ended");
        return open.Count > 0 ? "open: " + string.Join(", ", open)
            : "none of the known holders is open: the briefing, the effects warm-up, a mission-start step, or a pause not listed in MainPauseWatch.cs";
    }
}
