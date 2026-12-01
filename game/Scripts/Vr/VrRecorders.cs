using Godot;

namespace I76.Game.Vr;

/// <summary>
/// BeG0nE's Camera Jitter recorder (<see cref="JitterLog"/>) wired into the headset session (Lanes PROTOCOL section 18; notes
/// VR-DESIGN section 7). A flat run writes nothing: the file opens when the OpenXR session begins or gets focus, and closes when it stops
/// (or the process ends). Each frame, in this order:
/// <list type="number">
/// <item><c>P</c>, the head as read: the <c>head</c> tracker's adjusted pose (reference frame and world scale applied, the transform
/// Godot places XR nodes with), at <see cref="SceneTree.ProcessFrame"/>, before any node's _Process;</item>
/// <item><c>C</c>, the camera as placed: the XR camera's transform inside the origin, from this node, last of all nodes
/// (<see cref="Node.ProcessPriority"/> at its highest, so after CarNode.Place); with <c>L</c>/<c>R</c>, each controller and its tracked flag;</item>
/// <item><c>F</c>, a picture out: <see cref="RenderingServer.FramePostDraw"/>.</item>
/// </list>
/// P and C are in the same space (the origin's), which the checker needs: it compares the camera's yaw with the pose's. The car's own
/// turning is in neither. <see cref="SpaceCheck"/> marks the log if the two ever disagree while the head is still.
/// Ghost Hand (<see cref="GhostHand"/>) is named here and wired with the wheel grab (VR-DESIGN section 5, step f): until then the game draws
/// no hand of its own, so there is nothing to compare the controllers with.
/// </summary>
public partial class VrRecorders : Node
{
    public const string GameName = "I26-VR";
    /// <summary>The head counts as still when its yaw moved less than this since the last frame (degrees).</summary>
    private const float StillDeg = 0.05f;
    /// <summary>P and C further apart than this with the head still: logged in different spaces, or the camera is not the tracker's.</summary>
    private const float SpaceDiffDeg = 1f;
    /// <summary>A disagreement is marked at most once in this many frames (5 s at 90 Hz).</summary>
    private const int SpaceMarkEveryFrames = 450;

    private static bool _started;
    private static float _lastPoseYaw, _poseYaw;
    private static bool _havePose;
    private int _sinceSpaceMark = SpaceMarkEveryFrames;

    /// <summary>Called once from <see cref="Vr.Start"/> when OpenXR is up.</summary>
    public static void Start(OpenXRInterface xr, Node root)
    {
        if (_started) return;
        _started = true;
        string runtime = OpenXrRuntime.Name();
        JitterLog.Shared.Init(GameName, runtime);
        GhostHand.Shared.Init(GameName, runtime);
        xr.SessionBegun += () => On("session begun");
        xr.SessionFocussed += () => On("session focused");
        xr.SessionVisible += () => JitterLog.Shared.Mark("session visible, not focused");
        xr.SessionStopping += Off;
        xr.PoseRecentered += () => JitterLog.Shared.Mark("the runtime's recentre");
        RenderingServer.FramePostDraw += JitterLog.Shared.Present;
        System.AppDomain.CurrentDomain.ProcessExit += (_, _) => Off();
        root.GetTree().ProcessFrame += LogPose;
        root.CallDeferred(Node.MethodName.AddChild, new VrRecorders
        {
            Name = "VrRecorders", ProcessPriority = int.MaxValue, ProcessMode = ProcessModeEnum.Always,
        });
        GD.Print($"vr: BeG0nE jitter recorder ready, runtime {runtime} (a file in %LOCALAPPDATA%\\BeG0nE\\jitter once the session begins)");
    }

    /// <summary>A free-text line in the jitter log (a recentre, the theatre switching, ...); nothing when no session runs.</summary>
    public static void Mark(string text) => JitterLog.Shared.Mark(text);

    private static void On(string why)
    {
        bool was = JitterLog.Shared.IsOn;
        JitterLog.Shared.VrOn();
        JitterLog.Shared.Mark(why);
        if (!was && JitterLog.Shared.FilePath is { } f) GD.Print($"vr: jitter log {f}");
    }

    private static void Off()
    {
        JitterLog.Shared.Mark("session stopping");
        JitterLog.Shared.VrOff();
        GhostHand.Shared.VrOff();
    }

    private static void LogPose()
    {
        if (!JitterLog.Shared.IsOn) return;
        if (XRServer.GetTracker("head") is not XRPositionalTracker head || head.GetPose("default") is not { } pose || !pose.HasTrackingData)
        {
            _havePose = false;
            return;
        }
        Transform3D t = pose.GetAdjustedTransform();
        Quaternion q = t.Basis.GetRotationQuaternion();
        JitterLog.Shared.PoseQ(q.X, q.Y, q.Z, q.W, t.Origin.X, t.Origin.Y, t.Origin.Z);
        _lastPoseYaw = _havePose ? _poseYaw : JitterLog.QToYpr(q.X, q.Y, q.Z, q.W).Yaw;
        _poseYaw = JitterLog.QToYpr(q.X, q.Y, q.Z, q.W).Yaw;
        _havePose = true;
    }

    public override void _Process(double delta)
    {
        if (!JitterLog.Shared.IsOn || VrRig.Origin is not { } o || !o.IsInsideTree()) return;
        if (o.GetNodeOrNull<XRCamera3D>("Eye") is { } cam)
        {
            Transform3D t = cam.Transform;
            Quaternion q = t.Basis.GetRotationQuaternion();
            JitterLog.Shared.CameraQ(q.X, q.Y, q.Z, q.W, t.Origin.X, t.Origin.Y, t.Origin.Z);
            SpaceCheck(JitterLog.QToYpr(q.X, q.Y, q.Z, q.W).Yaw);
        }
        foreach (var n in o.GetChildren())
        {
            if (n is not XRController3D c) continue;
            Transform3D t = c.Transform;
            Quaternion q = t.Basis.GetRotationQuaternion();
            JitterLog.Shared.HandQ(c.Tracker.ToString() == "left_hand" ? 'L' : 'R', c.GetHasTrackingData(), q.X, q.Y, q.Z, q.W, t.Origin.X, t.Origin.Y, t.Origin.Z);
        }
    }

    /// <summary>
    /// Proves the log's premise: with the head still, the camera's yaw should be the pose's. A mark says by how much it is not, so a
    /// report can tell "the camera lags" from "the two were logged in different spaces".
    /// </summary>
    private void SpaceCheck(float camYaw)
    {
        _sinceSpaceMark++;
        if (!_havePose || Mathf.Abs(Wrap(_poseYaw - _lastPoseYaw)) >= StillDeg) return;
        float d = Wrap(camYaw - _poseYaw);
        if (Mathf.Abs(d) <= SpaceDiffDeg || _sinceSpaceMark < SpaceMarkEveryFrames) return;
        _sinceSpaceMark = 0;
        JitterLog.Shared.Mark($"space check: head still, camera yaw {d:0.0} deg off the pose (different spaces, or the camera is not the tracker's)");
    }

    private static float Wrap(float deg) => Mathf.PosMod(deg + 180f, 360f) - 180f;
}
