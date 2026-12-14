# Co-op tools and checkpoints

Press **F5** during play to open the developer menu. It uses the game's available menu font. The menu captures local movement and interaction input; world simulation and network synchronization continue.

- **Freecam:** WASD moves, Q/E changes height, Shift increases speed, and the mouse wheel changes field of view. F5 reopens the tools; Escape restores the player camera and input. Changing scenes also restores them.
- **Save checkpoint:** host only. The menu names the native checkpoint that will be restored. Saving during a chase, death or additive minigame is disabled.
- **Resume checkpoint:** host only, available in F5 and the native Multiplayer page. The peer follows the scene reload through the normal readiness/snapshot handshake.
- **Dump scene state / sync overlay:** inspect the current session and write scene diagnostics to the logs.
- **Host story tests:** enable the explicit test toggle before triggering a native catch or jumping to credits. These change the current story; they are development shortcuts.
- **Vehicle ride-along:** F12 toggles it; Shift+F12 changes side. Seat identity is transmitted with the player pose; both replicas attach to their own synchronized vehicle. RoadTrip, Pizzeria and the Cabin intro have seat adapters.

The save file is `BepInEx/config/WoodburyCoop/checkpoint.dat`, with the previous successful save in `.bak`. It is separate from the game's preferences. Files have a version, bounded scene/checkpoint values and checksum; writes use atomic replacement. No save is uploaded.

Resume restarts an existing native checkpoint, including its scripted setup. It does not preserve the exact camera position, interrupted dialogue, puzzle move or arbitrary moment. Office, Parking Lot, Road Trip and Pizzeria resume at chapter arrival. Cabin provides arrival, fishing, board game and hide-and-seek checkpoints; the dark chapter provides midnight, hiker, Rick and basement checkpoints.

`scripts/Run-DevelopmentSmoke.ps1` launches an isolated local host/client test, uses a temporary checkpoint file, archives logs, and restores PlayerPrefs. Its full route checks camera restoration, same-scene resume, three vehicle scenes, all three native death variants, and the complete native credits loop with shorter test-only panel waits. `-CaptureGraphics -FocusedGraphics` limits the graphics route to menus and Office to avoid loading every chapter's graphics assets into both processes. Neither route is a full story playthrough.

`-CheckpointsOnly` tests all twelve supported native restart targets through the real save-file resume path and requires the peer to reach Live, with matching Cabin checkpoint-entry settings.

The checkpoint route uses rendered player windows and checks native setup after loading. Development probes cap only their test processes at 30 FPS and raise the async loading budget. Focused graphics validation rejects missing/black developer-menu captures; layout still receives a visual review.

`-VehiclesOnly -CaptureGraphics` records both players in RoadTrip, Pizzeria and the Cabin intro, both seat choices, frame/coordinator timings and renderer inventories. It checks camera/body attachment after rendering, rejects black driving captures and fails on renderer mismatches. The host preserves individual disabled helper meshes; vehicle-attached NPCs use parent-relative poses. Scripted dialogue shots hide a nearby traveler only when it obstructs the shot.
