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
panel (the 2D layers still draw flat), the 3D wheel, the triggers.

## What the log says

Every VR line starts `vr:`. In order: the defaults set, the scale and which lever took (eye buffer before -> after),
`vr: on` with the refresh rate, `vr: BeG0nE jitter recorder ready` with the runtime's name, `vr: jitter log <file>` once the
session begins, the session's state, and each recentre with the head's offset from the eye before and
after.
