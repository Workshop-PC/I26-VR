using Godot;

namespace I76.Game.Vr;

/// <summary>
/// The OpenXR session's events, and the seated recentre: the player's head is put on the driver's eye, facing the car's forward,
/// once a cockpit is built and tracking has settled, when the runtime asks (its own recentre), and on a long press of either
/// controller's menu button (a short press is Esc). Each recentre logs the head before and after, so a log tells "it did nothing" from "it moved".
/// Lives under the root, so it outlives Main's scene.
/// </summary>
public partial class VrSession : Node
{
    /// <summary>Godot's docs: tracking takes a few frames to settle after the start; recentre this long after the session has focus.</summary>
    private const double RecentreDelayS = 1.5;
    /// <summary>A runtime that never reports focus (a simulator, say) still gets its recentre after this long.</summary>
    private const double RecentreLateS = 5.0;
    /// <summary>The menu button held this long recentres (a short press is Esc, ShortPress).</summary>
    private const double LongPressS = 1.0;

    private static string? _pending;
    private static double _pendingFor;
    private bool _focused;
    private double _held;
    private bool _heldFired;
    private (Vector3 Pos, float YawDeg)? _before;
    private string _beforeWhy = "";

    /// <summary>Ask for a recentre (it waits for tracking); the latest reason is the one logged.</summary>
    public static void Recentre(string why)
    {
        _pending = why;
        _pendingFor = 0;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;   // the pause menu must not hold a recentre
        if (Vr.Xr is not { } xr) return;
        xr.SessionBegun += () => { GD.Print("vr: session begun"); Resumed(); };
        xr.SessionFocussed += () => { _focused = true; GD.Print("vr: session focused"); Recentre("the session has focus"); };
        xr.SessionVisible += () => { _focused = false; GD.Print("vr: session visible, not focused (a system menu over it)"); };
        xr.SessionStopping += () => { GD.Print("vr: session stopping"); Stopped(); };
        xr.SessionLossPending += () => RuntimeEnds("session loss pending");
        xr.InstanceExiting += () => RuntimeEnds("instance exiting");
        xr.PoseRecentered += () => Recentre("the runtime's own recentre");
        xr.RefreshRateChanged += rate => GD.Print($"vr: refresh rate now {rate:0.#} Hz");
    }

    /// <summary>
    /// The frames while the session is stopped with no quit asked. Godot ends the session itself at STOPPING (xrEndSession in
    /// OpenXRAPI::on_state_stopping) and from then on never calls xrWaitFrame, the only thing pacing a VR run (Vr.Start turns VSync
    /// and the frame cap off): the first simulator run drew ~450 frames a second to nobody. Held to this until the session begins
    /// again; the runtime's next word is READY (begun again) or EXITING (<see cref="RuntimeEnds"/>).
    /// </summary>
    private const int StoppedFps = 30;
    private bool _stopped, _idleSaid;

    private void Stopped()
    {
        if (I76.Game.Boot.EngineThreads.Quitting) return;   // a quit is under way: nothing to hold
        _stopped = true;
        _idleSaid = false;
        Engine.MaxFps = StoppedFps;
        GD.Print($"vr: session stopped with no quit asked: frames held to {StoppedFps} a second until it begins again or the runtime says exiting");
    }

    private void Resumed()
    {
        if (!_stopped) return;
        _stopped = false;
        Engine.MaxFps = 0;   // OpenXR paces the frames again (as Vr.Start left it)
        GD.Print("vr: session begun again after a stop: frames paced by OpenXR again");
    }

    /// <summary>
    /// The runtime is ending VR for good (EXITING: the OpenXR spec's "end the XR experience, do not restart it"; LOSS_PENDING:
    /// the instance is going). Godot 4.7.2 only emits the signal and goes on running unpaced, so the game quits here, as for the
    /// window's close button. Not a fall back to flat: Vr.On is fixed for the run (Vr.cs), the cockpit camera is the XR camera,
    /// and no 2D layer was built for a flat window (notes: VR-DESIGN sections 1 and 12).
    /// </summary>
    private void RuntimeEnds(string why)
    {
        if (I76.Game.Boot.EngineThreads.Quitting) { GD.Print($"vr: {why} (a quit is under way)"); return; }
        GD.Print($"vr: {why} with no quit asked: the runtime has ended VR, quitting");
        I76.Game.Boot.EngineThreads.QuitWhenDone(GetTree());
    }

    public override void _Process(double delta)
    {
        if (_stopped && !_idleSaid && Vr.Xr?.GetSessionState() == OpenXRInterface.SessionState.Idle)
        {
            _idleSaid = true;   // Godot has no signal for IDLE: a log tells "the runtime moved on to IDLE" from "stuck in STOPPING"
            GD.Print("vr: session idle (ended at the stop; waiting for the runtime to begin it again or say exiting)");
        }
        if (_before is { } b && Head() is { } now)
        {
            GD.Print($"vr: recentre ({_beforeWhy}): head {Fmt(b.Pos)} yaw {b.YawDeg:0}° -> {Fmt(now.Pos)} yaw {now.YawDeg:0}° from the eye");
            _before = null;
        }
        LongPress(delta);
        if (_pending is null || VrRig.Origin is not { } o || !o.IsInsideTree()) return;
        _pendingFor += delta;
        if (_pendingFor < (_focused ? RecentreDelayS : RecentreLateS)) return;
        _before = Head();
        _beforeWhy = _pending;
        _pending = null;
        XRServer.CenterOnHmd(XRServer.RotationMode.ResetButKeepTilt, false);   // seated: the head onto the origin, height too
        VrRecorders.Mark($"recentre ({_beforeWhy})");   // the head and camera lines jump together here: not jitter
    }

    private void LongPress(double delta)
    {
        bool down = false;
        if (VrRig.Origin is { } o && o.IsInsideTree())
            foreach (var n in o.GetChildren())
                if (n is XRController3D c && c.IsButtonPressed("menu_button")) down = true;
        if (!down)
        {
            if (_held > 0 && !_heldFired) ShortPress();
            _held = 0; _heldFired = false;
            return;
        }
        _held += delta;
        if (_held >= LongPressS && !_heldFired) { _heldFired = true; Recentre("the menu button held"); _pendingFor = RecentreLateS; }
    }

    /// <summary>
    /// A short press of the menu button is Esc, the game's menu key (I26-004): it opens the Esc menu while driving and backs out
    /// of a menu, as on the keyboard. Sent as the keyboard would send it, so Main's own key handling decides what it does.
    /// </summary>
    private static void ShortPress()
    {
        GD.Print("vr: menu button pressed: Esc");
        foreach (bool pressed in new[] { true, false })
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = pressed });
    }

    /// <summary>The head in the origin's frame (the eye): where it is and its yaw, game sense (right positive).</summary>
    private static (Vector3 Pos, float YawDeg)? Head()
    {
        if (VrRig.Origin is not { } o || !o.IsInsideTree() || o.GetNodeOrNull<XRCamera3D>("Eye") is not { } cam) return null;
        return (cam.Position, -Mathf.RadToDeg(cam.Basis.GetEuler(EulerOrder.Yxz).Y));
    }

    private static string Fmt(Vector3 v) => $"({v.X:0.00}, {v.Y:0.00}, {v.Z:0.00}) m";
}
