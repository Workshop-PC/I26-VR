using Godot;

namespace I76.Game.Vr;

/// <summary>
/// VR for this run: on when Godot was started with <c>--xr-mode on</c> and OpenXR came up (the I26-VR fork; flat play is upstream's,
/// untouched). Godot starts OpenXR itself before any script runs; <see cref="Start"/> only finds it, so <see cref="On"/> is fixed for
/// the run. Every VR hook elsewhere is <c>if (Vr.On)</c>. See docs/vr.md.
/// </summary>
public static class Vr
{
    /// <summary>OpenXR is up and the main viewport draws to the headset.</summary>
    public static bool On { get; private set; }

    public static OpenXRInterface? Xr { get; private set; }

    /// <summary>The 3D scale the main viewport keeps in VR: 1 when the OpenXR render-target multiplier took, else the multiplier.</summary>
    public static float ViewScale { get; internal set; } = 1f;

    /// <summary>
    /// The render scale per axis of the headset's recommended eye buffer (I76_VR_SCALE, default 0.8): the 2026-12-01 frame-rate
    /// check on a GTX 1660 SUPER projected 72 Hz at 0.8 with the three cuts below, 90 Hz near 0.7.
    /// </summary>
    public const float DefaultScale = 0.8f;
    public const float MinScale = 0.5f, MaxScale = 1.5f;

    /// <summary>
    /// The rear mirror's highest mode in VR (I76_VR_MIRROR: 0 off, 1 objects only, 2 full; default 0): a whole second world view, 3.1 ms of
    /// GPU at 4.67 Mpx on the 2026-12-01 check. The ` key still cycles it in play.
    /// </summary>
    public static int MirrorCap { get; private set; } = 2;

    /// <summary>
    /// The frame-rate cuts and comfort switches VR starts with, as the capture hooks they already are. A hook the player set is left
    /// alone. Draw Distance Original and plants off: GPU 18.5 -> 10.8 ms with the mirror off (2026-12-01). Crash Blur (a double image)
    /// and the smoke layer (a compositor pass not written for two views) are off in VR (notes: VR-DESIGN section 8).
    /// </summary>
    private static readonly (string Name, string Value)[] Defaults =
    [
        ("I76_DRAW_DISTANCE", "0"),
        ("I76_VEG_PLANTS", "0"),
        ("I76_CRASH_BLUR", "0"),
        ("I76_SMOKE_LAYER", "0"),
    ];

    private static bool _started;

    /// <summary>Called once, first thing in Main._Ready (again on a scene reload: no effect).</summary>
    public static void Start(Node host)
    {
        if (_started) return;
        _started = true;
        if (XRServer.FindInterface("OpenXR") is not OpenXRInterface xr || !xr.IsInitialized())
        {
            if (OS.GetCmdlineArgs().Contains("--xr-mode")) GD.Print("vr: --xr-mode given but OpenXR is not initialised (no runtime, or it refused): flat");
            return;
        }
        Xr = xr;
        On = true;
        foreach (var (name, value) in Defaults) SetDefault(name, value);
        MirrorCap = int.TryParse(OS.GetEnvironment("I76_VR_MIRROR"), out int m) ? System.Math.Clamp(m, 0, 2) : 0;
        host.GetViewport().UseXR = true;
        // OpenXR paces the frames (xrWaitFrame): no VSync on the desktop window and no cap of our own (FrameLimiter returns in VR)
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        float scale = float.TryParse(OS.GetEnvironment("I76_VR_SCALE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s)
            ? System.Math.Clamp(s, MinScale, MaxScale) : DefaultScale;
        VrScale.Apply(xr, scale);
        GD.Print($"vr: on ({xr.GetName()}), mirror at most {MirrorCap}, refresh {xr.DisplayRefreshRate:0.#} Hz of [{string.Join(", ", xr.GetAvailableDisplayRefreshRates())}]");
        // the session node outlives Main's scene (a reload after the installer or the game chooser)
        host.GetTree().Root.CallDeferred(Node.MethodName.AddChild, new VrSession { Name = "VrSession" });
        // BeG0nE's jitter recorder: writes only while the headset session runs (Lanes PROTOCOL section 18)
        VrRecorders.Start(xr, host.GetTree().Root);
        // the menus' and the HUD's picture on a quad, and the controllers' ray as the mouse (I26-004)
        host.GetTree().Root.CallDeferred(Node.MethodName.AddChild, new VrPanel { Name = "VrPanel" });
    }

    /// <summary>The mirror mode the player chose, held to <see cref="MirrorCap"/> in VR.</summary>
    public static int Mirror(int setting) => On ? System.Math.Min(setting, MirrorCap) : setting;

    private static void SetDefault(string name, string value)
    {
        if (OS.HasEnvironment(name)) { GD.Print($"vr: {name}={OS.GetEnvironment(name)} kept (set by the player)"); return; }
        // both: some hooks are read through System.Environment, some through OS.GetEnvironment, and on Linux .NET's own setter
        // does not reach the process environment Godot reads
        System.Environment.SetEnvironmentVariable(name, value);
        OS.SetEnvironment(name, value);
        GD.Print($"vr: {name}={value}");
    }
}
