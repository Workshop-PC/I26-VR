using Godot;

namespace I76.Game.Vr;

/// <summary>
/// The OpenXR session's events, and the seated recentre: the player's head is put on the driver's eye, facing the car's forward,
/// once a cockpit is built and tracking has settled, when the runtime asks (its own recentre), and on a long press of either
/// controller's menu button. Each recentre logs the head before and after, so a log tells "it did nothing" from "it moved".
/// Lives under the root, so it outlives Main's scene.
/// </summary>
public partial class VrSession : Node
{
    /// <summary>Godot's docs: tracking takes a few frames to settle after the start; recentre this long after the session has focus.</summary>
    private const double RecentreDelayS = 1.5;
    /// <summary>A runtime that never reports focus (a simulator, say) still gets its recentre after this long.</summary>
    private const double RecentreLateS = 5.0;
    /// <summary>The menu button held this long recentres (a short press stays the runtime's or the game's).</summary>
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
        xr.SessionBegun += () => GD.Print("vr: session begun");
        xr.SessionFocussed += () => { _focused = true; GD.Print("vr: session focused"); Recentre("the session has focus"); };
        xr.SessionVisible += () => { _focused = false; GD.Print("vr: session visible, not focused (a system menu over it)"); };
        xr.SessionStopping += () => GD.Print("vr: session stopping");
        xr.PoseRecentered += () => Recentre("the runtime's own recentre");
        xr.RefreshRateChanged += rate => GD.Print($"vr: refresh rate now {rate:0.#} Hz");
    }

    public override void _Process(double delta)
    {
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
        if (!down) { _held = 0; _heldFired = false; return; }
        _held += delta;
        if (_held >= LongPressS && !_heldFired) { _heldFired = true; Recentre("the menu button held"); _pendingFor = RecentreLateS; }
    }

    /// <summary>The head in the origin's frame (the eye): where it is and its yaw, game sense (right positive).</summary>
    private static (Vector3 Pos, float YawDeg)? Head()
    {
        if (VrRig.Origin is not { } o || !o.IsInsideTree() || o.GetNodeOrNull<XRCamera3D>("Eye") is not { } cam) return null;
        return (cam.Position, -Mathf.RadToDeg(cam.Basis.GetEuler(EulerOrder.Yxz).Y));
    }

    private static string Fmt(Vector3 v) => $"({v.X:0.00}, {v.Y:0.00}, {v.Z:0.00}) m";
}
