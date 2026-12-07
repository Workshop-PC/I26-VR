# Noted this session

Noted during the session in progress, not answered yet.

### I-0011 · DUPLICATE · game/Scripts/Vr/TiltSteerMath.cs
- **What:** About 77 lines match I26-VR/game/Scripts/Vr/TiltSteerMath.cs, starting at line 1.
- **Where:** `from line 1`
- **Suggested fix:** If it is a shared helper, keep one copy and use it from both places.
- **Seen:** 2026-12-07
- **Verdict:** keep: not a copy in the code: the match is the same file in the repo's main clone (I26-VR) while this work sits in a git worktree of it (I26-VR-pd); one file once merged
<!-- inspector {"id": "I-0011", "kind": "DUPLICATE", "path": "game/Scripts/Vr/TiltSteerMath.cs", "detail": "I26-VR/game/Scripts/Vr/TiltSteerMath.cs", "value": 77, "seen": "2026-12-07", "what": "About 77 lines match I26-VR/game/Scripts/Vr/TiltSteerMath.cs, starting at line 1.", "fix": "If it is a shared helper, keep one copy and use it from both places.", "examples": ["from line 1"], "note": "", "session": "b551d234-5216-4c27-a0c8-f60bedb0fb61"} -->

### I-0012 · LOOSE-NUMS · game/Scripts/Vr/WheelGhost.cs
- **What:** 2 lines use a number written straight into the code instead of a named setting.
- **Where:** `38: public const float RimM = 0.10f;` · `40: public const float SqueezeStart = 0.3f;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: both are already named constants with a comment each (RimM, the knuckle point's distance up the grip axis; SqueezeStart, the squeeze that counts as reaching), used by name
<!-- inspector {"id": "I-0012", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/WheelGhost.cs", "detail": "", "value": 2, "seen": "2026-12-07", "what": "2 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["38: public const float RimM = 0.10f;", "40: public const float SqueezeStart = 0.3f;"], "note": "", "session": "b551d234-5216-4c27-a0c8-f60bedb0fb61"} -->

### I-0013 · DUPLICATE · game/Scripts/Vr/VrRecorders.cs
- **What:** About 29 lines match I26-VR/game/Scripts/Vr/VrRecorders.cs, starting at line 1.
- **Where:** `from line 1`
- **Suggested fix:** If it is a shared helper, keep one copy and use it from both places.
- **Seen:** 2026-12-07
- **Verdict:** keep: not a copy in the code: the match is the same file in the repo's main clone (I26-VR) while this work sits in a git worktree of it (I26-VR-pd); one file once merged
<!-- inspector {"id": "I-0013", "kind": "DUPLICATE", "path": "game/Scripts/Vr/VrRecorders.cs", "detail": "I26-VR/game/Scripts/Vr/VrRecorders.cs", "value": 29, "seen": "2026-12-07", "what": "About 29 lines match I26-VR/game/Scripts/Vr/VrRecorders.cs, starting at line 1.", "fix": "If it is a shared helper, keep one copy and use it from both places.", "examples": ["from line 1"], "note": "", "session": "b551d234-5216-4c27-a0c8-f60bedb0fb61"} -->
