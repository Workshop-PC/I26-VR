# Noted this session

Noted during the session in progress, not answered yet.

### I-0014 · LOOSE-NUMS · game/Scripts/Vr/PanelRay.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `45: public const float PressAt = 0.6f, ReleaseAt = 0.4f;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: already named constants with a comment (PressAt/ReleaseAt, the trigger's click and its gap, as tilt steering's grip)
<!-- inspector {"id": "I-0014", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/PanelRay.cs", "detail": "", "value": 1, "seen": "2026-12-07", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["45: public const float PressAt = 0.6f, ReleaseAt = 0.4f;"], "note": "", "session": "b551d234-5216-4c27-a0c8-f60bedb0fb61"} -->

### I-0015 · LOOSE-NUMS · game/Scripts/Vr/VrPanel.cs
- **What:** 6 lines use a number written straight into the code instead of a named setting.
- **Where:** `28: private const float MenuAheadM = 1.1f, MenuBelowM = 0.1f, MenuWidthM = 1.4f;` · `30: private static readonly Vector3 HudAt = new(0f, -0.38f, -0.75f);` · `31: private const float HudWidthM = 0.8f, HudTiltDeg = 30f;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: the panel's placement and sizes are named constants with comments (MenuAheadM, MenuBelowM, MenuWidthM, HudAt, HudWidthM, HudTiltDeg, RayM, DotM, OnTop); the rest are the pointer's and ray's colours and two guards in Stretch (a zero length, a ray straight up), each used once where it is written
<!-- inspector {"id": "I-0015", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/VrPanel.cs", "detail": "", "value": 6, "seen": "2026-12-07", "what": "6 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["28: private const float MenuAheadM = 1.1f, MenuBelowM = 0.1f, MenuWidthM = 1.4f;", "30: private static readonly Vector3 HudAt = new(0f, -0.38f, -0.75f);", "31: private const float HudWidthM = 0.8f, HudTiltDeg = 30f;"], "note": "", "session": "b551d234-5216-4c27-a0c8-f60bedb0fb61"} -->
