using Godot;

namespace I76.Game.Vr;

/// <summary>
/// The cockpit eye in VR: an XR origin at the driver's eye (VLOC[0]) under the car, the tracked head as the cockpit camera, and the
/// two hands. The car carries the origin (CarNode.Place puts it each frame, before the draw), the headset moves the camera inside
/// it, and nothing else writes the camera (Cockpit.Head reads it in VR). An XRCamera3D is a Camera3D, so every
/// <c>CockpitCamera.Current</c> test in the game keeps working.
/// </summary>
public static class VrRig
{
    /// <summary>
    /// The origin last built: the one the headset uses (only one origin is current). Null once that origin is freed: a mission
    /// reload (the menu's Replay) frees the old car with its origin, and IsInsideTree on a freed node throws
    /// ObjectDisposedException (the first simulator run, 2026-12-01: 21 throws from VrSession after a Replay).
    /// </summary>
    public static XROrigin3D? Origin
    {
        get => GodotObject.IsInstanceValid(_origin) ? _origin : null;
        private set => _origin = value;
    }
    private static XROrigin3D? _origin;

    /// <summary>The render layers the cockpit is drawn on (the hands' markers, VrPanel's quad): the XR camera sees them.</summary>
    public static uint Layers { get; private set; } = 1;

    /// <summary>A hand's marker until hands are modelled: a small block where the controller's grip is (metres; the game's units are metres).</summary>
    private static readonly Vector3 HandBlock = new(0.04f, 0.03f, 0.10f);

    public static XRCamera3D Build(Node3D car, Vector3 eye, float near, float far, uint layers)
    {
        var origin = new XROrigin3D { Name = "VrOrigin", Position = eye };
        var cam = new XRCamera3D { Name = "Eye", Near = near, Far = far };
        origin.AddChild(cam);
        origin.AddChild(Hand("LeftHand", "left_hand", layers));
        origin.AddChild(Hand("RightHand", "right_hand", layers));
        car.AddChild(origin);
        origin.Current = true;
        Origin = origin;
        Layers = layers;
        VrSession.Recentre("a new cockpit");
        return cam;
    }

    private static XRController3D Hand(string name, string tracker, uint layers)
    {
        var hand = new XRController3D { Name = name, Tracker = tracker, Pose = "grip" };
        hand.AddChild(new MeshInstance3D
        {
            Name = "Marker", Mesh = new BoxMesh { Size = HandBlock }, Layers = layers, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        return hand;
    }
}
