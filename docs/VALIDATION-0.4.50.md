# 0.4.50 validation and known limits

Historical development pass for game protocol 8. Its fixes shipped together with [0.4.51](VALIDATION-0.4.51.md), which uses protocol 9. These observations refer to the earlier development binaries.

## Repairs traced to logs and decompiled behavior

- Passenger positions previously used stale world coordinates and inconsistent eye/body heights. Seats now use the current vehicle transform, native camera anchor and a transmitted side. Local camera correction runs before rendering; remote occupants use the receiving vehicle frame rather than separate prediction.
- The white panel near Mike came from enabling every renderer below an NPC/vehicle, including native disabled helpers. Protocol 8 carries bounded per-renderer enabled bits and an actor-relative inventory signature. Mismatches fail diagnostics and defer the affected snapshot.
- Pizzeria's phase handler moved Mike onto the later parked truck during the driving intro. His native parent is now preserved; vehicle-attached NPCs carry parent-relative poses.
- Repeated scene searches and sorting in pizza-prop application caused reproduced client frame stalls. These lookups now share the existing coordinator transaction cache. A controlled local pair, capped at 30 FPS, improved Pizzeria client incoming processing from 72.49 ms mean to 3.45 ms mean and observed frame rate from 9.4 to 28.0 FPS. This is a specific diagnostic comparison, not a general hardware benchmark. Archives: `20261024-040039-155` and `20261024-040500-617` under `build/development-smoke`.
- Cabin had two active client cameras, and its dialogue recovery changed `TalkingDriving` into walking state. The client now mirrors the native truck/walking camera ownership without replaying story callbacks. The rendered route also exposed a null look-at target in native `HandlePlayerStates` at IL offset `0x027a`; the serialized Mike target is initialized before entering that state.
- Native `SubTextManager.ShowSubText` starts expiry coroutines without keeping their handles. The client stops previous timers before showing a host line and holds a response prompt until that menu ends. Ordinary speech uses native subtitles; the smaller overlay contains responses. A nearby traveler is hidden only when it obstructs a scripted driving shot.
- The twelve-checkpoint route detected the client entering later Cabin checkpoints with `FROM_MENU=0`, leaving it in the driving setup. Resume settings are kept as a process-local one-shot intent and reapplied on activation. The test checks actual native setup as well as the network handshake; a Live session alone is insufficient.
- Native weather teardown, orphan crouch triggers and disabled client traffic sensors receive targeted lifecycle guards. Game assemblies are references only and are not distributed or replaced.

## Added behavior

F5 provides local freecam, camera/input restoration, scene diagnostics, host checkpoint Save/Resume and explicitly armed catch/credits tests. The freecam does not become the transmitted player camera. The menu names the restart point.

Checkpoint saves restore predefined native starts, not arbitrary positions, dialogue or puzzle moves: four early chapter arrivals, Cabin 0/6/10/15 and CabinDark 0/2/3/5. Files are bounded, checksummed and atomically replaced with a backup. Native Multiplayer and Character pages remain, including every appearance choice. The custom traveler gains refined face/clothing surfaces, hip/torso turn motion and terrain-aware foot placement; it remains a stylized model and has no facial-expression or finger-bone animation.

## Validation record

See the [0.4.51 validation record](VALIDATION-0.4.51.md) for the published package and the routes repeated with its DLL.

## Limits

Scene-entry sweeps, selected native field digests and targeted catch/credits routes do not establish a complete two-player story playthrough. All endings through natural progression, gameplay reconnect, all-scene visual calibration and two-account Internet Spacewar gameplay remain unverified. The reported Spacewar join-then-disconnect problem is not certified fixed by same-machine LAN tests.

The game's missing `SteamAPI_ManualDispatch_Init` and associated native achievement failure are recorded separately as environment errors. No Steam game DLL is replaced. `Collect-CoopDiagnostics.ps1` captures local logs and installed file hashes; nothing is uploaded automatically.
