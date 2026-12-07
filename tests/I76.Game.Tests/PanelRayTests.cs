using System.Numerics;
using I76.Game.Vr;
using Xunit;

namespace I76.Game.Tests;

/// <summary>The menu panel's ray and pointer (Vr/PanelRay.cs, board row I26-004): where a ray lands, and the mouse it makes.</summary>
public sealed class PanelRayTests
{
    private static readonly Vector2 Panel = new(1.4f, 0.7875f), Window = new(1920, 1080);

    [Fact]
    public void ARayStraightAtTheCentreLandsInTheWindowsMiddle()
    {
        var h = PanelRay.Hit(new Vector3(0, 0, 1.1f), -Vector3.UnitZ, Panel);
        Assert.NotNull(h);
        Assert.Equal(0.5f, h!.Value.Uv.X, 4);
        Assert.Equal(0.5f, h.Value.Uv.Y, 4);
        Assert.Equal(1.1f, h.Value.Dist, 4);
        Assert.Equal(new Vector2(960, 540), PanelRay.ToPixels(h.Value.Uv, Window));
    }

    [Fact]
    public void TheTopLeftCornerIsPixelZeroAndUpIsUp()
    {
        var h = PanelRay.Hit(new Vector3(-0.7f, 0.39375f, 0.5f), -Vector3.UnitZ, Panel)!.Value;
        Assert.Equal(Vector2.Zero, PanelRay.ToPixels(h.Uv, Window));
        var low = PanelRay.Hit(new Vector3(0.35f, -0.2f, 0.5f), -Vector3.UnitZ, Panel)!.Value;
        Assert.True(low.Uv.X > 0.5f && low.Uv.Y > 0.5f);   // right of centre and below it: a larger x and y on the window
    }

    [Fact]
    public void ASlantedRayLandsWhereItCrossesThePlane()
    {
        var dir = Vector3.Normalize(new Vector3(0.2f, 0.1f, -1f));
        var h = PanelRay.Hit(new Vector3(0, 0, 1f), dir, Panel)!.Value;
        Assert.Equal(0.5f + 0.2f / Panel.X, h.Uv.X, 4);
        Assert.Equal(0.5f - 0.1f / Panel.Y, h.Uv.Y, 4);
        Assert.Equal(new Vector3(0.2f, 0.1f, -1f).Length(), h.Dist, 4);
    }

    [Fact]
    public void ARayAwayBehindOrBesideMissesIt()
    {
        Assert.Null(PanelRay.Hit(new Vector3(0, 0, 1f), Vector3.UnitZ, Panel));            // pointing away
        Assert.Null(PanelRay.Hit(new Vector3(0, 0, -0.5f), Vector3.UnitZ, Panel));         // from behind
        Assert.Null(PanelRay.Hit(new Vector3(0, 0, 1f), Vector3.UnitX, Panel));            // along it
        Assert.Null(PanelRay.Hit(new Vector3(0.71f, 0, 1f), -Vector3.UnitZ, Panel));       // just beside
    }

    [Fact]
    public void ThePanelKeepsTheWindowsShape()
    {
        Assert.Equal(0.7875f, PanelRay.HeightFor(1.4f, Window), 4);
        Assert.Equal(1.4f, PanelRay.HeightFor(1.4f, Vector2.Zero));
    }

    // ----- the pointer -----

    private static readonly Vector2 A = new(100, 200), B = new(400, 300);

    [Fact]
    public void ATriggerPullClicksWhereTheRayPoints()
    {
        var p = new PanelPointer();
        Assert.Equal(new[] { (PointerAct.Move, A) }, p.Frame(null, A, 0, 0));
        Assert.Empty(p.Frame(null, A, 0, 0.5f));                               // a half pull: nothing
        Assert.Equal(new[] { (PointerAct.Down, A) }, p.Frame(null, A, 0, 0.65f));
        Assert.Empty(p.Frame(null, A, 0, 0.45f));                              // inside the gap: still down
        Assert.True(p.IsDown);
        Assert.Equal(new[] { (PointerAct.Up, A) }, p.Frame(null, A, 0, 0.3f));
        Assert.False(p.IsDown);
    }

    [Fact]
    public void AShakeUnderHalfAPixelIsNotSent()
    {
        var p = new PanelPointer();
        p.Frame(null, A, 0, 0);
        Assert.Empty(p.Frame(null, A + new Vector2(0.3f, 0), 0, 0));
        Assert.Equal(new[] { (PointerAct.Move, A + new Vector2(0.6f, 0)) }, p.Frame(null, A + new Vector2(0.6f, 0), 0, 0));
    }

    [Fact]
    public void TheHandThatPullsAtThePanelTakesThePointer()
    {
        var p = new PanelPointer();
        p.Frame(A, B, 0, 0);
        Assert.Equal(1, p.Owner);                                              // the right hand to start with
        Assert.Equal(new[] { (PointerAct.Move, A), (PointerAct.Down, A) }, p.Frame(A, B, 0.9f, 0));
        Assert.Equal(0, p.Owner);
        Assert.Empty(p.Frame(A, B, 0.9f, 0.9f));                               // the other trigger while down: ignored
        Assert.Equal(new[] { (PointerAct.Up, A) }, p.Frame(A, B, 0, 0.9f));
    }

    [Fact]
    public void ThePointerPassesToTheOtherHandWhenItsRayLeaves()
    {
        var p = new PanelPointer();
        p.Frame(null, B, 0, 0);
        Assert.Equal(new[] { (PointerAct.Move, A) }, p.Frame(A, null, 0, 0));
        Assert.Equal(0, p.Owner);
    }

    [Fact]
    public void AButtonIsNeverLeftDown()
    {
        var p = new PanelPointer();
        p.Frame(null, A, 0, 1f);
        Assert.Equal(new[] { (PointerAct.Up, A) }, p.Frame(null, null, 0, 0));       // let go off the panel: up where it last was
        p.Frame(null, B, 0, 1f);
        Assert.True(p.IsDown);
        Assert.Equal((PointerAct.Up, B), p.Cancel());                         // the panel went away
        Assert.Null(p.Cancel());
    }

    [Fact]
    public void ATriggerAlreadyHeldWhenThePanelComesUpDoesNotClick()
    {
        var p = new PanelPointer();
        p.Begin(0f, 1f);                                                       // the throttle held as the game paused
        Assert.Equal(new[] { (PointerAct.Move, A) }, p.Frame(null, A, 0, 1f));
        Assert.Empty(p.Frame(null, A, 0, 0.1f));                               // let go: nothing was down
        Assert.Equal(new[] { (PointerAct.Down, A) }, p.Frame(null, A, 0, 1f));         // the next pull clicks
    }
}
