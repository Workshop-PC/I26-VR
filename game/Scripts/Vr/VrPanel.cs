using System.Collections.Generic;
using Godot;
using N = System.Numerics;

namespace I76.Game.Vr;

/// <summary>
/// I26-VR's menus and HUD on a panel (board row I26-004; notes VR-DESIGN sections 4 and 16). In VR the root viewport draws only
/// the 3D world into the headset: no 2D layer reaches either eye (measured 2026-12-01). The menus are left where they are, in the
/// root viewport, and only their PICTURE is moved:
/// <list type="bullet">
/// <item>a <see cref="SubViewport"/> the size of the game's window shares the root's 2D world (its plain canvas items) and has
/// every root <see cref="CanvasLayer"/>'s canvas attached as well, at the layer's own stacking and transform (a canvas may be
/// drawn by several viewports), so it draws exactly what the window would;</item>
/// <item>that picture is a quad in the cockpit: straight ahead of the head when the game pauses (the Esc menu, the mission-end
/// menu, the map), low under the windscreen while driving (the HUD; <c>I76_VR_HUD=0</c> hides it);</item>
/// <item>while the game is paused a ray from either controller's aim pose points at it, and the trigger clicks. The hit is sent
/// as the OS would send the mouse, in window pixels through <see cref="Input.ParseInputEvent"/>, so the menus' own hit tests
/// in the root viewport (EscapeMenu._Input reads <c>mb.Position</c>) work as they are. The SubViewport takes no input.</item>
/// </list>
/// Which step runs last: this node processes always (a paused game too) at the highest priority but one, after CarNode.Place
/// has put the origin, so the ray and the panel are in this frame's origin; the events it sends are read by the menus in the
/// NEXT frame's input, as a real mouse's would be.
/// </summary>
public partial class VrPanel : Node
{
    /// <summary>The menu panel: this far ahead of the head (metres), this much below the eye, this wide.</summary>
    private const float MenuAheadM = 1.1f, MenuBelowM = 0.1f, MenuWidthM = 1.4f;
    /// <summary>The HUD panel while driving: its centre in the origin's frame (x right, y up, z back), its width, its tilt back toward the eye.</summary>
    private static readonly Vector3 HudAt = new(0f, -0.38f, -0.75f);
    private const float HudWidthM = 0.8f, HudTiltDeg = 30f;
    /// <summary>The ray's reach (metres) when it hits nothing, and its look.</summary>
    private const float RayM = 2.0f, RayThickM = 0.004f, DotM = 0.012f;
    /// <summary>Drawn over the cockpit (no depth test) and after it.</summary>
    private const int OnTop = 100;

    private static readonly bool HudOn = OS.GetEnvironment("I76_VR_HUD") != "0";

    private enum Mode { Hidden, Hud, Menu }

    private SubViewport _view = null!;
    private readonly Dictionary<CanvasLayer, Rid> _layers = [];
    private MeshInstance3D? _quad, _dot;
    private readonly MeshInstance3D?[] _ray = new MeshInstance3D?[2];
    private XROrigin3D? _origin;
    private Mode _mode = Mode.Hidden;
    private readonly PanelPointer _pointer = new();
    private Vector2 _lastSent;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = int.MaxValue - 1;   // after CarNode.Place; VrRecorders (the recorders) is the very last
        var root = GetTree().Root;
        _view = new SubViewport
        {
            Name = "PanelView", TransparentBg = true, GuiDisableInput = true, Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always, World2D = root.World2D,
            Size = (Vector2I)root.GetVisibleRect().Size,
        };
        AddChild(_view);
        GetTree().NodeAdded += n => { if (n is CanvasLayer l) Callable.From(() => Attach(l)).CallDeferred(); };
        GetTree().NodeRemoved += n => { if (n is CanvasLayer l) Detach(l); };
        foreach (var l in Layers(root)) Attach(l);
        GD.Print($"vr: menu panel ready, the window's {_view.Size.X}x{_view.Size.Y} 2D picture on a quad (HUD while driving {(HudOn ? "on" : "off, I76_VR_HUD=0")})");
    }

    private static IEnumerable<CanvasLayer> Layers(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is CanvasLayer l) yield return l;
            if (c is not SubViewport) foreach (var d in Layers(c)) yield return d;   // a SubViewport's own layers are its own picture
        }
    }

    /// <summary>A root layer's canvas drawn by the panel's view too. Layers of another viewport (the mirror, the theatre) are left alone.</summary>
    private void Attach(CanvasLayer l)
    {
        if (!IsInstanceValid(l) || !l.IsInsideTree() || _layers.ContainsKey(l) || l.CustomViewport is not null || l.GetViewport() != GetTree().Root) return;
        var canvas = l.GetCanvas();
        RenderingServer.ViewportAttachCanvas(_view.GetViewportRid(), canvas);
        _layers[l] = canvas;
        Place(l, canvas);
    }

    private void Detach(CanvasLayer l)
    {
        if (!_layers.Remove(l, out var canvas)) return;
        RenderingServer.ViewportRemoveCanvas(_view.GetViewportRid(), canvas);
    }

    /// <summary>The layer's order and transform in the panel's view, as CanvasLayer sets them in its own viewport.</summary>
    private void Place(CanvasLayer l, Rid canvas)
    {
        var vp = _view.GetViewportRid();
        RenderingServer.ViewportSetCanvasStacking(vp, canvas, l.Layer, l.GetIndex());
        RenderingServer.ViewportSetCanvasTransform(vp, canvas, l.GetFinalTransform());
    }

    public override void _Process(double delta)
    {
        var size = (Vector2I)GetTree().Root.GetVisibleRect().Size;
        if (size != _view.Size && size.X > 0 && size.Y > 0) _view.Size = size;
        foreach (var (l, canvas) in _layers)
            if (IsInstanceValid(l)) Place(l, canvas);

        if (VrRig.Origin is not { } o || !o.IsInsideTree()) { if (_origin is not null) Release(); _origin = null; _mode = Mode.Hidden; return; }
        if (o != _origin || !IsInstanceValid(_quad)) Build(o);
        var want = GetTree().Paused ? Mode.Menu : HudOn ? Mode.Hud : Mode.Hidden;
        if (want != _mode) Switch(o, want);
        if (_mode == Mode.Menu) Point(o);
    }

    /// <summary>The quad, the pointer's dot and the two rays, under the origin (they go with it when a mission reload frees the car).</summary>
    private void Build(XROrigin3D o)
    {
        Release();
        _origin = o;
        _mode = Mode.Hidden;
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = _view.GetTexture(),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true, RenderPriority = OnTop,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
        };
        _quad = new MeshInstance3D { Name = "VrPanel", Mesh = new QuadMesh(), MaterialOverride = mat, Visible = false, Layers = VrRig.Layers, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        o.AddChild(_quad);
        var spot = Solid(new Color(1f, 0.85f, 0.2f));
        _dot = new MeshInstance3D { Name = "VrPointer", Mesh = new SphereMesh { Radius = DotM / 2, Height = DotM }, MaterialOverride = spot, Visible = false, Layers = VrRig.Layers, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        o.AddChild(_dot);
        for (int i = 0; i < 2; i++)
        {
            _ray[i] = new MeshInstance3D { Name = i == 0 ? "VrRayLeft" : "VrRayRight", Mesh = new BoxMesh { Size = new Vector3(RayThickM, RayThickM, 1f) }, MaterialOverride = Solid(new Color(1f, 1f, 1f, 0.5f)), Visible = false, Layers = VrRig.Layers, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            o.AddChild(_ray[i]);
        }
    }

    private static StandardMaterial3D Solid(Color c) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        NoDepthTest = true, RenderPriority = OnTop + 1,
    };

    private void Switch(XROrigin3D o, Mode want)
    {
        if (_mode == Mode.Menu) { Release(); ShowRays(false); }
        _mode = want;
        if (_quad is null) return;
        _quad.Visible = want != Mode.Hidden;
        float width = want == Mode.Menu ? MenuWidthM : HudWidthM;
        ((QuadMesh)_quad.Mesh).Size = new Vector2(width, PanelRay.HeightFor(width, ToN(_view.Size)));
        if (want == Mode.Menu)
        {
            // straight ahead of the head as it is now (its yaw only), facing it; it stays there while the menu is up
            var head = o.GetNodeOrNull<XRCamera3D>("Eye")?.Transform ?? Transform3D.Identity;
            float yaw = head.Basis.GetEuler(EulerOrder.Yxz).Y;
            var turn = new Basis(Vector3.Up, yaw);
            _quad.Transform = new Transform3D(turn, head.Origin + turn * new Vector3(0, -MenuBelowM, -MenuAheadM));
            _pointer.Begin(Trigger(o, 0), Trigger(o, 1));
            GD.Print($"vr: menu panel up {MenuAheadM} m ahead of the head (yaw {Mathf.RadToDeg(yaw):0}°); point a controller at it, the trigger clicks");
        }
        else if (want == Mode.Hud) _quad.Transform = new Transform3D(new Basis(Vector3.Right, -Mathf.DegToRad(HudTiltDeg)), HudAt);
    }

    /// <summary>Each hand's aim ray against the panel; the pointer's moves and clicks as the game's mouse.</summary>
    private void Point(XROrigin3D o)
    {
        if (_quad is null) return;
        var toPanel = _quad.Transform.AffineInverse();
        var size = ToN(((QuadMesh)_quad.Mesh).Size);
        var window = ToN(_view.Size);
        var hits = new N.Vector2?[2];
        var ends = new Vector3?[2];
        var aims = new Transform3D?[2];
        for (int i = 0; i < 2; i++)
        {
            if (Aim(i) is not { } aim) continue;
            aims[i] = aim;
            Vector3 from = toPanel * aim.Origin, dir = toPanel.Basis * -aim.Basis.Z;
            if (PanelRay.Hit(ToN(from), ToN(dir), size) is not { } h) continue;
            hits[i] = PanelRay.ToPixels(h.Uv, window);
            ends[i] = aim.Origin + -aim.Basis.Z.Normalized() * h.Dist;
        }
        foreach (var (act, at) in _pointer.Frame(hits[0], hits[1], Trigger(o, 0), Trigger(o, 1))) Send(act, new Vector2(at.X, at.Y));
        int owner = _pointer.Owner;
        for (int i = 0; i < 2; i++)
        {
            if (_ray[i] is not { } ray) continue;
            ray.Visible = aims[i] is not null && (i == owner || hits[i] is not null);
            if (aims[i] is { } a) Stretch(ray, a.Origin, ends[i] ?? a.Origin + -a.Basis.Z.Normalized() * RayM);
        }
        if (_dot is not null)
        {
            _dot.Visible = ends[owner] is not null;
            if (ends[owner] is { } e) _dot.Position = e;
        }
    }

    /// <summary>The ray as a thin box from the hand to where it ends.</summary>
    private static void Stretch(MeshInstance3D ray, Vector3 from, Vector3 to)
    {
        var d = to - from;
        float len = Mathf.Max(0.001f, d.Length());
        var b = Basis.LookingAt(d / len, Mathf.Abs((d / len).Dot(Vector3.Up)) > 0.99f ? Vector3.Back : Vector3.Up);
        ray.Transform = new Transform3D(new Basis(b.X, b.Y, b.Z * len), from + d / 2);   // the unit box stretched along its own Z
    }

    /// <summary>A hand's aim pose in the origin's frame (the pose OpenXR gives for pointing), or null when not tracked.</summary>
    private static Transform3D? Aim(int hand)
        => XRServer.GetTracker(hand == 0 ? "left_hand" : "right_hand") is XRPositionalTracker t && t.GetPose("aim") is { } p && p.HasTrackingData
            ? p.GetAdjustedTransform() : null;

    private static float Trigger(XROrigin3D o, int hand)
        => o.GetNodeOrNull<XRController3D>(hand == 0 ? "LeftHand" : "RightHand") is { } c && c.GetHasTrackingData() ? (float)c.GetFloat("trigger") : 0f;

    /// <summary>The pointer as the OS would send the mouse: window pixels, the left button.</summary>
    private void Send(PointerAct act, Vector2 at)
    {
        InputEvent e = act == PointerAct.Move
            ? new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = at - _lastSent, ButtonMask = _pointer.IsDown ? MouseButtonMask.Left : 0 }
            : new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = act == PointerAct.Down, Position = at, GlobalPosition = at,
                ButtonMask = act == PointerAct.Down ? MouseButtonMask.Left : 0,
            };
        _lastSent = at;
        Input.ParseInputEvent(e);
        if (act != PointerAct.Move) GD.Print($"vr: panel click {(act == PointerAct.Down ? "down" : "up")} at ({at.X:0}, {at.Y:0}) of {_view.Size.X}x{_view.Size.Y}");
    }

    private void Release()
    {
        if (_pointer.Cancel() is { } up) Send(up.Act, new Vector2(up.At.X, up.At.Y));
    }

    private void ShowRays(bool on)
    {
        foreach (var r in _ray) if (r is not null) r.Visible = on;
        if (_dot is not null) _dot.Visible = on;
    }

    private static N.Vector2 ToN(Vector2 v) => new(v.X, v.Y);
    private static N.Vector2 ToN(Vector2I v) => new(v.X, v.Y);
    private static N.Vector3 ToN(Vector3 v) => new(v.X, v.Y, v.Z);
}
