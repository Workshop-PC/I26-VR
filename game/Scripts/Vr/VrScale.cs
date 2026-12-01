using Godot;

namespace I76.Game.Vr;

/// <summary>
/// The headset's render scale, set where it is decided and checked there. OpenXR makes its eye buffers (the swapchains) at the
/// size the interface reports when the session gets ready, after Main._Ready; Godot's docs say the multiplier is to be set before
/// the interface initialises, which <c>--xr-mode on</c> does before any script runs. So the multiplier is set, and the size read
/// before and after: when the reported size did not move, the scale goes on the main viewport's 3D scale instead (RenderScale,
/// in VR) and the log says which lever took.
/// </summary>
public static class VrScale
{
    /// <summary>How far, in pixels per axis, the size after may sit from the one expected and still count as taken (rounding).</summary>
    private const int SlackPx = 4;

    public static void Apply(OpenXRInterface xr, float scale)
    {
        Vector2 before = xr.GetRenderTargetSize();
        xr.RenderTargetSizeMultiplier = scale;
        Vector2 after = xr.GetRenderTargetSize();
        Vector2 want = before * scale;
        if (before.X <= 0 || before.Y <= 0)
        {
            Vr.ViewScale = 1f;
            GD.Print($"vr: scale {scale:0.##}: render target size unknown ({before.X:0}x{before.Y:0}), multiplier set, not checked");
        }
        else if (System.Math.Abs(after.X - want.X) <= SlackPx && System.Math.Abs(after.Y - want.Y) <= SlackPx)
        {
            Vr.ViewScale = 1f;
            GD.Print($"vr: scale {scale:0.##} by the OpenXR multiplier: eye buffer {before.X:0}x{before.Y:0} -> {after.X:0}x{after.Y:0}");
        }
        else
        {
            Vr.ViewScale = scale;
            GD.Print($"vr: scale {scale:0.##}: the multiplier did not take (eye buffer {before.X:0}x{before.Y:0} -> {after.X:0}x{after.Y:0}); "
                + "the 3D view is scaled instead (Scaling3DScale)");
        }
    }
}
