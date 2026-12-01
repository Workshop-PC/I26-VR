# Decided

Answered, with the reason. Raised again only if it gets clearly worse.

### I-0001 · LOOSE-NUMS · game/Scripts/Vr/Vr.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `24: public const float DefaultScale = 0.8f;`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value); every use reads the name
<!-- inspector {"id": "I-0001", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/Vr.cs", "detail": "", "value": 1, "seen": "2026-12-01", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["24: public const float DefaultScale = 0.8f;"], "note": "", "session": "22953090-2be8-4aa2-b877-657d571791d6"} -->

### I-0002 · LOOSE-NUMS · game/Scripts/Vr/VrRig.cs
- **What:** 1 line uses a number written straight into the code instead of a named setting.
- **Where:** `26: private static readonly Vector3 HandBlock = new(0.04f, 0.03f, 0.10f);`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-01
- **Verdict:** keep: this line is the named setting itself (a const with its doc comment and the reason for the value); every use reads the name
<!-- inspector {"id": "I-0002", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/VrRig.cs", "detail": "", "value": 1, "seen": "2026-12-01", "what": "1 line uses a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["26: private static readonly Vector3 HandBlock = new(0.04f, 0.03f, 0.10f);"], "note": "", "session": "22953090-2be8-4aa2-b877-657d571791d6", "verdict_value": 1} -->
