using System.Collections.Generic;
using System.Numerics;

namespace I76.Game.Vr;

/// <summary>What the pointer does to the game's mouse this frame (window pixels, as the OS would give them).</summary>
public enum PointerAct { Move, Down, Up }

/// <summary>
/// The menu panel's ray, free of Godot so it can be tested (board row I26-004; notes VR-DESIGN section 16). The panel is a quad
/// in its own frame: centred on the origin, facing +Z, <c>size</c> metres wide and high. A hit becomes a point on the game's
/// window, (0, 0) top left, so the menus' own hit tests (EscapeMenu._Input reads <c>mb.Position</c> from the root viewport)
/// see an ordinary mouse.
/// </summary>
public static class PanelRay
{
    /// <summary>
    /// Where a ray (in the panel's frame) meets the panel's front: (u, v) from the top left, 0..1 each, and the distance along the
    /// ray. Null when it points away, starts behind the panel, or passes beside it.
    /// </summary>
    public static (Vector2 Uv, float Dist)? Hit(Vector3 from, Vector3 dir, Vector2 size)
    {
        if (from.Z <= 0f || dir.Z >= -1e-6f) return null;
        float t = -from.Z / dir.Z;
        var p = from + dir * t;
        if (System.MathF.Abs(p.X) > size.X / 2 || System.MathF.Abs(p.Y) > size.Y / 2) return null;
        return (new Vector2(p.X / size.X + 0.5f, 0.5f - p.Y / size.Y), t * dir.Length());
    }

    /// <summary>The window pixel under a panel point (the panel shows the whole window, so the two share their proportions).</summary>
    public static Vector2 ToPixels(Vector2 uv, Vector2 window) => new(uv.X * window.X, uv.Y * window.Y);

    /// <summary>The panel's height for a width, so it shows the window undistorted.</summary>
    public static float HeightFor(float width, Vector2 window) => window.X <= 0 ? width : width * window.Y / window.X;
}

/// <summary>
/// The two rays as one mouse. The trigger clicks (pressed at <see cref="PressAt"/>, released at <see cref="ReleaseAt"/>, a gap so
/// a half-pull does not flicker); the hand that last pulled its trigger at the panel holds the pointer, and it passes to the other
/// hand when its own ray leaves the panel. A button is never left down: a release off the panel is sent where the pointer last
/// was, and <see cref="Cancel"/> lets go when the panel goes away.
/// </summary>
public sealed class PanelPointer
{
    public const float PressAt = 0.6f, ReleaseAt = 0.4f;
    /// <summary>A move smaller than this (pixels) is not sent: a held hand shakes.</summary>
    public const float MoveMinPx = 0.5f;

    private readonly bool[] _trig = new bool[2];
    private Vector2? _last;
    private bool _down;

    /// <summary>The hand holding the pointer: 0 left, 1 right.</summary>
    public int Owner { get; private set; } = 1;

    public bool IsDown => _down;

    /// <summary>One frame: each hand's hit on the panel in window pixels (null: off it) and trigger travel.</summary>
    public List<(PointerAct Act, Vector2 At)> Frame(Vector2? left, Vector2? right, float trigLeft, float trigRight)
    {
        var acts = new List<(PointerAct, Vector2)>();
        Vector2?[] hit = [left, right];
        float[] trig = [trigLeft, trigRight];
        bool[] pressed = new bool[2], released = new bool[2];
        for (int i = 0; i < 2; i++)
        {
            bool now = _trig[i] ? trig[i] > ReleaseAt : trig[i] >= PressAt;
            pressed[i] = now && !_trig[i];
            released[i] = !now && _trig[i];
            _trig[i] = now;
        }
        if (!_down)
        {
            for (int i = 0; i < 2; i++)
                if (pressed[i] && hit[i] is not null) Owner = i;
            if (hit[Owner] is null && hit[1 - Owner] is not null) Owner = 1 - Owner;
        }
        if (hit[Owner] is { } p && (_last is not { } l || Vector2.Distance(l, p) >= MoveMinPx))
        {
            acts.Add((PointerAct.Move, p));
            _last = p;
        }
        if (!_down && pressed[Owner] && hit[Owner] is { } at)
        {
            acts.Add((PointerAct.Down, at));
            _down = true;
        }
        else if (_down && (released[Owner] || !_trig[Owner]))
        {
            acts.Add((PointerAct.Up, hit[Owner] ?? _last!.Value));
            _down = false;
        }
        return acts;
    }

    /// <summary>
    /// The panel came up: the triggers as they are now, with no edge, so a trigger already held (the throttle, as the game paused)
    /// must be let go before it clicks.
    /// </summary>
    public void Begin(float trigLeft, float trigRight)
    {
        _trig[0] = trigLeft >= PressAt;
        _trig[1] = trigRight >= PressAt;
    }

    /// <summary>The panel went away: the button let go where the pointer last was, if it was down.</summary>
    public (PointerAct Act, Vector2 At)? Cancel()
    {
        if (!_down) return null;
        _down = false;
        return (PointerAct.Up, _last!.Value);
    }
}
