# Noted this session

Noted during the session in progress, not answered yet.

### I-0009 · LOOSE-NUMS · game/Scripts/Vr/TiltSteerMath.cs
- **What:** 7 lines use a number written straight into the code instead of a named setting.
- **Where:** `99: public float PedalDeadzone = 0.05f;` · `105: ["linear"] = 1f, ["relaxed"] = 1.75f, ["aggressive"] = 0.6f,` · `134: Num("steer.range", ref s.Range, 5f, 270f);`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: these are the settings table itself: each default is a named TiltSettings field with its comment, the curves are the named Curves table, and the Parse bounds are each key's allowed range written beside the key it limits
<!-- inspector {"id": "I-0009", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/TiltSteerMath.cs", "detail": "", "value": 7, "seen": "2026-12-07", "what": "7 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["99: public float PedalDeadzone = 0.05f;", "105: [\"linear\"] = 1f, [\"relaxed\"] = 1.75f, [\"aggressive\"] = 0.6f,", "134: Num(\"steer.range\", ref s.Range, 5f, 270f);"], "note": "", "session": "33b83c9f-d430-4eff-8177-eb7c9f2804b3"} -->

### I-0010 · LOOSE-NUMS · game/Scripts/Vr/TiltSteer.cs
- **What:** 3 lines use a number written straight into the code instead of a named setting.
- **Where:** `24: private const float GripOn = 0.6f, GripOff = 0.4f;   // grip travel that takes and lets go` · `25: private const ulong ReloadEveryMs = 1000, LogEveryMs = 2000;` · `207: ; smoothing in ms, 0 = none (try 30 to 60 if the steer shivers)`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: lines 24-25 are already named constants (GripOn/GripOff, ReloadEveryMs/LogEveryMs) with comments; line 207 is text inside the default tilt.cfg the player reads, not code
<!-- inspector {"id": "I-0010", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/TiltSteer.cs", "detail": "", "value": 3, "seen": "2026-12-07", "what": "3 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["24: private const float GripOn = 0.6f, GripOff = 0.4f;   // grip travel that takes and lets go", "25: private const ulong ReloadEveryMs = 1000, LogEveryMs = 2000;", "207: ; smoothing in ms, 0 = none (try 30 to 60 if the steer shivers)"], "note": "", "session": "33b83c9f-d430-4eff-8177-eb7c9f2804b3"} -->
