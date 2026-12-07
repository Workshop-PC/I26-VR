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

### I-0007 · OVER-HARD · game/Scripts/Boot/Main.cs
- **What:** 3537 lines: past 1500, splitting it is the job now.
- **Suggested fix:** Split it move-only on a branch, tagged pre-split-<date>, proven to change nothing (PROTOCOL section 6).
- **Seen:** 2026-12-07
- **Verdict:** keep: Main.cs is upstream vahokif/I26's file; the fork stays mergeable with upstream (VR-DESIGN charter rule 4) and puts its own code in new files (MainPauseWatch.cs); a split of this file belongs upstream, not in the fork
<!-- inspector {"id": "I-0007", "kind": "OVER-HARD", "path": "game/Scripts/Boot/Main.cs", "detail": "", "value": 3537, "seen": "2026-12-07", "what": "3537 lines: past 1500, splitting it is the job now.", "fix": "Split it move-only on a branch, tagged pre-split-<date>, proven to change nothing (PROTOCOL section 6).", "examples": [], "note": "", "session": "33b83c9f-d430-4eff-8177-eb7c9f2804b3", "verdict_value": 3537} -->

### I-0008 · LONG-FUNCTION · game/Scripts/Boot/Main.cs
- **What:** SpawnCarSteps() at line 1003 is 201 lines long.
- **Suggested fix:** Pull its separate jobs out into named helpers so each can be read on one screen.
- **Seen:** 2026-12-07
- **Verdict:** keep: SpawnCarSteps() is upstream's code; the fork's only line in it creates PauseWatch beside upstream's PausedClock; breaking it into helpers in the fork would turn every upstream merge into a conflict
<!-- inspector {"id": "I-0008", "kind": "LONG-FUNCTION", "path": "game/Scripts/Boot/Main.cs", "detail": "SpawnCarSteps", "value": 201, "seen": "2026-12-07", "what": "SpawnCarSteps() at line 1003 is 201 lines long.", "fix": "Pull its separate jobs out into named helpers so each can be read on one screen.", "examples": [], "note": "", "session": "33b83c9f-d430-4eff-8177-eb7c9f2804b3", "verdict_value": 201} -->

### I-0009 · LOOSE-NUMS · game/Scripts/Vr/TiltSteerMath.cs
- **What:** 7 lines use a number written straight into the code instead of a named setting.
- **Where:** `119: public float PedalDeadzone = 0.05f;` · `125: ["linear"] = 1f, ["relaxed"] = 1.75f, ["aggressive"] = 0.6f,` · `154: Num("steer.range", ref s.Range, 5f, 270f);`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: these are the settings table itself: each default is a named TiltSettings field with its comment, the curves are the named Curves table, and the Parse bounds are each key's allowed range written beside the key it limits
<!-- inspector {"id": "I-0009", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/TiltSteerMath.cs", "detail": "", "value": 7, "seen": "2026-12-07", "what": "7 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["119: public float PedalDeadzone = 0.05f;", "125: [\"linear\"] = 1f, [\"relaxed\"] = 1.75f, [\"aggressive\"] = 0.6f,", "154: Num(\"steer.range\", ref s.Range, 5f, 270f);"], "note": "", "session": "33b83c9f-d430-4eff-8177-eb7c9f2804b3", "verdict_value": 7} -->

### I-0010 · LOOSE-NUMS · game/Scripts/Vr/TiltSteer.cs
- **What:** 3 lines use a number written straight into the code instead of a named setting.
- **Where:** `24: private const float GripOn = 0.6f, GripOff = 0.4f;   // grip travel that takes and lets go` · `25: private const ulong ReloadEveryMs = 1000, LogEveryMs = 2000;` · `207: ; smoothing in ms, 0 = none (try 30 to 60 if the steer shivers)`
- **Suggested fix:** Give each new number a name in the project's settings table, with a comment, and use the name.
- **Seen:** 2026-12-07
- **Verdict:** keep: lines 24-25 are already named constants (GripOn/GripOff, ReloadEveryMs/LogEveryMs) with comments; line 207 is text inside the default tilt.cfg the player reads, not code
<!-- inspector {"id": "I-0010", "kind": "LOOSE-NUMS", "path": "game/Scripts/Vr/TiltSteer.cs", "detail": "", "value": 3, "seen": "2026-12-07", "what": "3 lines use a number written straight into the code instead of a named setting.", "fix": "Give each new number a name in the project's settings table, with a comment, and use the name.", "examples": ["24: private const float GripOn = 0.6f, GripOff = 0.4f;   // grip travel that takes and lets go", "25: private const ulong ReloadEveryMs = 1000, LogEveryMs = 2000;", "207: ; smoothing in ms, 0 = none (try 30 to 60 if the steer shivers)"], "note": "", "session": "33b83c9f-d430-4eff-8177-eb7c9f2804b3"} -->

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
