# Decided

Answered, with the reason. Raised again only if it gets clearly worse.

### I-0001 · LOOSE-NUMS · game/Scripts/Vr/Vr.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `24: public const float DefaultScale = 0.8f;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value); every use reads the name
<!-- inspector {"id": "I-0001", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/Vr.cs", "detail": "", "value": 1, "seen": "2026-12-01", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["24: public const float DefaultScale = 0.8f;"], "note": "", "session": "22953090-2be8-4aa2-b877-657d571791d6", "verdict_value": 1} -->

### I-0002 · LOOSE-NUMS · game/Scripts/Vr/VrRig.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `26: private static readonly Vector3 HandBlock = new(0.04f, 0.03f, 0.10f);`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value); every use reads the name
<!-- inspector {"id": "I-0002", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/VrRig.cs", "detail": "", "value": 1, "seen": "2026-12-01", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["26: private static readonly Vector3 HandBlock = new(0.04f, 0.03f, 0.10f);"], "note": "", "session": "22953090-2be8-4aa2-b877-657d571791d6", "verdict_value": 1} -->

### I-0003 · LOOSE-NUMS · game/Scripts/Vr/JitterLog.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `37: private const int MarkChars = 176;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value, copied from the C header where it is one); every use reads the name
<!-- inspector {"id": "I-0003", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/JitterLog.cs", "detail": "", "value": 1, "seen": "2026-12-01", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["37: private const int MarkChars = 176;"], "note": "", "session": "574bc71e-e2db-434d-8513-d315cd37114c", "verdict_value": 1} -->

### I-0004 · LOOSE-NUMS · game/Scripts/Vr/GhostHand.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `31: private const int WordChars = 47;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value, copied from the C header where it is one); every use reads the name
<!-- inspector {"id": "I-0004", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/GhostHand.cs", "detail": "", "value": 1, "seen": "2026-12-01", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["31: private const int WordChars = 47;"], "note": "", "session": "574bc71e-e2db-434d-8513-d315cd37114c", "verdict_value": 1} -->

### I-0005 · LOOSE-NUMS · game/Scripts/Vr/VrRecorders.cs
- **What:** 2 lines use a number written straight into the code instead of a named setting.
- **Where:** `25: private const float StillDeg = 0.05f;` · `29: private const int SpaceMarkEveryFrames = 450;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value, copied from the C header where it is one); every use reads the name
<!-- inspector {"id": "I-0005", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/VrRecorders.cs", "detail": "", "value": 2, "seen": "2026-12-01", "what": "2 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["25: private const float StillDeg = 0.05f;", "29: private const int SpaceMarkEveryFrames = 450;"], "note": "", "session": "574bc71e-e2db-434d-8513-d315cd37114c", "verdict_value": 2} -->

### I-0006 · DUPLICATE · game/Scripts/Vr/GhostHand.cs
- **What:** About 14 lines match I26-VR/game/Scripts/Vr/JitterLog.cs, starting at line 91.
- **Where:** `from line 91`
- **Suggested fix:** If it is a shared helper, keep one copy and use it from both places.
- **Seen:** 2026-12-01
- **Verdict:** fix later: interstate-76 board row "[PD] move the C# BeG0nE ports into the Lanes plugin's begone/ (fork+PR), with one shared file writer for the open/close/buffer code"
<!-- inspector {"id": "I-0006", "kind": "DUPLICATE", "path": "game/Scripts/Vr/GhostHand.cs", "detail": "I26-VR/game/Scripts/Vr/JitterLog.cs", "value": 14, "seen": "2026-12-01", "what": "About 14 lines match I26-VR/game/Scripts/Vr/JitterLog.cs, starting at line 91.", "fix": "If it is a shared helper, keep one copy and use it from both places.", "examples": ["from line 91"], "note": "", "session": "574bc71e-e2db-434d-8513-d315cd37114c", "verdict_value": 14} -->
