# VR (the I26-VR fork)

I26 played seated in the cockpit in a headset, through Godot's OpenXR. Work in progress: not meant for a playthrough yet, and
it can cause nausea and discomfort. Flat play is upstream's, unchanged; every VR change is behind `Vr.On`.

## Starting it

```
godot --path game --xr-mode on -- --install "<Interstate '76 folder>" --mission a01 --skip-movies --skip-cutscenes
```

`--xr-mode on` makes Godot start OpenXR (the active OpenXR runtime: SteamVR, Meta's, or a simulator). Without a runtime the
game says `vr: --xr-mode given but OpenXR is not initialised` and runs flat. `I76_NO_SCRIPT_CAM=1` keeps the script cameras
(cut-scenes, death) off while only the cockpit view works in VR.

## What is in so far (stage 1, steps a and b)

- `game/Scripts/Vr/Vr.cs`: finds OpenXR, turns the main viewport to XR, VSync and the frame cap off (OpenXR paces the
  frames), and starts with the frame-rate cuts and comfort switches as defaults (docs/dev-hooks.md, "VR").
- `VrScale.cs`: the render scale (`I76_VR_SCALE`, 0.8), checked where it is decided; the log says which lever took.
- `VrRig.cs`: an XR origin at the driver's eye (VLOC[0]) under the player's car, the tracked head as the cockpit camera,
  both hands as small blocks.
- `VrSession.cs`: the seated recentre (once tracking settles, on the runtime's own recentre, or holding a controller's menu
  button 1 s), each logged with the head's place before and after.
- `Cockpit.Head`: in VR the glance keys, look stick, mouse, head sway and target glance are skipped and the camera is
  never written; the head's angles are read back, so the side-window arms, the reticle rule and "looking away" follow
  the real head.
- `JitterLog.cs`, `GhostHand.cs`: C# ports of the BeG0nE recorders from the Lanes plugin (`jitterlog.h`, `ghosthand.h`),
  writing the same files to `%LOCALAPPDATA%\BeG0nE\jitter` and `...\ghost-hand` while a headset session runs, and nothing
  in flat play. Tested against the plugin's own checkers (`tests/I76.Game.Tests/BeG0nERecorderTests.cs`).
- `VrRecorders.cs`: the jitter recorder in the session: the head as tracked, the camera as placed (both in the origin's
  space), each controller with its tracked flag, every picture, and marks for the session's states and each recentre.
  Ghost Hand is wired with the wheel grab.

Not yet: the other views (chase, cut-scenes, binoculars) on a screen in front of the player, the menus and HUD on a
panel (the 2D layers still draw flat), the 3D wheel.

## Tilt steering and the trigger pedals

`TiltSteer.cs`, `TiltSteerMath.cs`: squeeze a controller's grip and roll the wrist to steer, as if holding a wheel; let go
and the car steers straight. Either hand steers, both together steer with the mean of the two. The right trigger
accelerates, the left trigger brakes (Auto Reverse works as with a pad). A steer key held still wins.

It is tuned in `%APPDATA%\I26\tilt.cfg`, written with every setting at its default and a line on what it does the first
time a VR mission starts. The game re-reads it within a second of a change, so it can be tuned while driving:

- `range`: degrees of roll for full lock (90). Lower turns harder for less tilt.
- `deadzone` (2°) and `anti_deadzone` (0 to 0.5): the still zone round centre, and how much steer the first degree past
  it already gives.
- `curve`: `linear`, `relaxed` (softer centre, more wrist travel for small corrections), `aggressive`, or a number.
- `invert`, `smooth_ms` (0), `hands` (`both`, `left`, `right`), `activate` (`hold`, `toggle`, `always`), `center`
  (`grab`: straight is where the hand was when it took the wheel; `level`: level with the car, plus `center_offset`).
- `[pedals]`: `on`, `deadzone`, `curve`.

The log says `tilt: settings read from ...` with every value, names any line it could not read (the default is kept),
and says when a hand takes the wheel or lets go. `I76_TILT_LOG=1` adds the roll of each hand and the steer every two
seconds while steering.

The idea, and the kinds of tuning, follow ALXGtech's [FrameGyroSteer](https://github.com/ALXGtech/FrameGyroSteer), which
does this for any game on Valve's Steam Frame. No FrameGyroSteer code is used: this is I26-VR's own code, under I26's
GPL-3.0.

## What the log says

Every VR line starts `vr:`. In order: the defaults set, the scale and which lever took (eye buffer before -> after),
`vr: on` with the refresh rate, `vr: BeG0nE jitter recorder ready` with the runtime's name, `vr: jitter log <file>` once the
session begins, the session's state, and each recentre with the head's offset from the eye before and
after.
