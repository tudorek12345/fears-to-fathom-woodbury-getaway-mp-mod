# Changelog

## Unreleased

- Give each Pages deployment attempt a unique archive name and wait for GitHub to list it. This prevents a fresh upload from being missed or a retry from selecting multiple uploads.

- Wait for the paired Unity test processes to exit before copying logs and restoring preferences. Running the next smoke test immediately could otherwise report that the game was still open.

- Add Steam friend search by name or ID, presence, paging, refresh, host invitations, and explicit accept or decline to Spacewar in 0.4.52. Reuse the idle Steam helper when connecting. Verify the advertised host against the actual owner, check the exact build and isolate optional invite failures from gameplay. Bundle IPC 7 with protocol 9.
- Redesign Multiplayer and Character with a dark forest skyline, clearer session controls and a separate friend list. Add host invitations and scrolling to the F11 overlay. Keep hotkeys on the active menu connection and identify Spacewar correctly in guest logs.
- Test the friend list, declined and failed invites, duplicate callbacks, invalid owners and paired invitation through handshake and game traffic. Extend the single-account Steam probe to check friends before and after hosting.
- Refresh the bundled instructions, short README, website screenshots, setup guide, validation report and Discord release notes. Tie website downloads and notes to the packaged build.


- Shorten the README and point players to the official website for the bundled mod. Keep the download link and build number in the automatic refresh and publish the same v0.4.51 archive on GitHub Releases.

- Allow packaging the exact DLL used by the game probes after a commit changes Source Link metadata. This path requires a matching full scene sweep, checks every supplied report hash and runs the regression suite.

- Publish the 0.4.51 test overlay with release notes, installation instructions and a validation report. Refresh the Pages site with original winter artwork, responsive navigation, a screenshot viewer, connection guides, checksum copy, feature search, a separate Dark Cabin entry and a manifest-driven build summary.

- Prepare Woodbury Co-op 0.4.51 with game protocol 9. Both players need the complete package. New configs follow the host into the Cabin by default, and scene discovery dumps are opt-in.
- Animate the traveler’s fingers, one-handed and two-handed grips, separate held items, directional stride, turns, sprinting, and foot contact. The pose capture camera ignores baked room occlusion when rendering an isolated traveler.
- Track authored items across reparenting, dispenser cups and lids, and vending cans from spawn through pickup and removal. Follow the visible grip and replicate cup contents. Route guest requests through native interaction checks and reject stale session, scene and reach data.
- Synchronize the basement Ouija camera, table, lights, sound cues, planchette, scripted answers, both rounds, scare and exit. Accept bounded guest movement during the current question and discard stale samples and repeat seat requests.
- Preserve Office NPC parent paths only for Office characters during the additive typing game. This fixes a reproduced snapshot stall when leaving the Office for the mini-game.
- Repair Spacewar startup, relay and reconnect handling. Publish the validated roster before packets, repeat missed probes, retry one eligible initial 5008 inside the same helper and separate Steam diagnostics from connection status. Protect a replacement guest’s Hello and clear old lobby and avatar state.
- Add ordered two-helper transport tests, board and carry routes, capture visibility checks and local Spacewar peer runs. Improve paired launch paths, loopback isolation and preference restoration. Label test transports in the package manifest, reject fixture packaging and validate the download size and hash before site refresh.

- Refresh the README, parity notes and website gallery for 0.4.50 using actual paired driving, F5 and character captures. The validation report records failures, repairs and remaining full-story/Spacewar limits.

- Checkpoint log validation separately requires the game's own four Dark Cabin startup markers from both processes, so mirrored sequence fields alone cannot certify native resume execution.

- Initialize the native Mike look-at target before mirroring Cabin `TalkingDriving`; a fresh rendered run caught `HandlePlayerStates` dereferencing that missing target. Until the target exists, retain the valid driving state rather than entering an incomplete native dialogue state.

- Apply the requested obstruction-only partner hiding to Cabin driving dialogue as well. Reassert held client response subtitles after native Cabin UI clears them, reset prompt ownership across scene changes, and leave freecam camera ownership alone during Cabin ride synchronization.

- The Cabin rendered route exposed two enabled client cameras and dialogue recovery forcing a driving player into the walking state. Mirror the native truck/walking presentation switch without running story callbacks, preserve driving dialogue state, and bind the seat to the native car camera. Hide the bottom brand mark while native subtitles are visible.

- Extend rendered vehicle coverage to the Cabin intro on both players. Attachment checks require an active local seat and an existing peer, rather than accepting zero error when no attachment was measured.

- Preserve checkpoint entry settings in process-local memory and restore them on scene activation before native startup; the paired checkpoint route exposed the client consuming `FROM_MENU=0` and staying in the Cabin driving setup. Log the actual entry sequence and menu flag on both players and test one-shot intent consumption.

- Resolve the named checkpoint immediately when F5 opens, and clear owned response subtitles on disconnect; timed ambient subtitle updates do not replace a held dialogue response prompt.

- Keep the native client subtitle visible while the host waits on a response, and clear only that owned prompt when the menu ends. Cancel previous native subtitle timers before a new host line; the decompiled ShowSubText implementation does not retain their handles. Vehicle dialogue probes check the actual native text component.

- All-scene seated-pose detection accepts the additional vehicle-attachment flags while still requiring the seated bit and complete head/torso/arm rig on both players. The earlier exact text match incorrectly rejected the new valid flag combination.

- Preserve Pizzeria Mike's native intro-truck parent rather than moving him to the later parked truck. Attached NPC poses carry parent-relative transforms and bypass independent world smoothing; individual renderer snapshots replace the remaining Pizzeria blanket visibility override.
- Host dialogue and client camera/menu recovery respect F5 input capture instead of re-enabling player control or relocking the cursor while the tools own input.

- New dialogue-choice entries also populate the native subtitle once; the compact response panel retains just the choices. This preserves the spoken prompt when a menu includes a continuation response.

- All-scene log classification now fails on NPC renderer parity mismatches as well as managed/native crashes; parity-enabled sweeps log matching renderer inventories.

- Vehicle regression captures now check camera/peer attachment error after rendering, reject black gameplay images and fail on NPC renderer-layout mismatches. Renderer identities are actor-relative so native Mike reparenting does not invalidate his mesh inventory.

- Do not emit walking footsteps from vehicle movement while attached to a seat or during RoadTrip; reset the distance sampler on exit. Add protocol regressions for disabled renderer bits, malformed/truncated inventories, and the maximum supported inventory.

- NPC/vehicle visibility now carries a bounded per-renderer snapshot with a hierarchy signature in protocol 8. Both NPC registries apply the host's individual enabled bits instead of enabling every child renderer from one aggregate flag, which could expose disabled helper panels. Mismatched layouts are reported and deferred.

- Preserve the host Pizzeria intro/fade opacity and visibility after late native client startup; keep native startup coroutines running. Hide a nearby traveler only when it obstructs a scripted driving dialogue shot, as requested, and restore visibility when the shot clears. Compact choice-only panels keep continuation prompts unobtrusive.

- Profile client/host sync stages during the vehicle probe. Cache inactive-inclusive, path-sorted pizza prop lists within each coordinator transaction instead of searching and sorting them for every received field; invalidate on folded-box inventory changes.

- Avoid hiding seated partners against their own transmitted camera position; only suppress a body that overlaps the local camera. Choice overlays omit the repeated subtitle and leave native subtitle space clear.
- Vehicle diagnostics capture native and both passenger views with frozen test-only look input and report frame, plugin and coordinator mean/p95 timings. Paired tests wait for the slower peer to finish capture.
- Replace seat-mesh/truck-bed offsets with native camera anchors split across the passenger bench, correct traveler head height, refresh vehicle-local camera attachment before rendering, and transmit the chosen seat in validated protocol-8 pose flags. Remote seats follow the current local vehicle without separate prediction.
- Passenger hints appear briefly at the top right; ordinary mirrored dialogue uses native subtitles instead of a duplicate choice panel. Traveler materials use the native human diffuse shader where available.

- Guard native weather-particle teardown when scene unloading occurs before its visibility callback is initialized; preserve normal callback cleanup when the dependency exists.
- Prevent local traffic sensors from starting acceleration/braking coroutines on disabled client car brains or cars without an initialized spline. Native host traffic retains its callbacks.
- Add an isolated paired checkpoint route covering all twelve supported restart targets, including same-scene Cabin changes and peer checkpoint-entry settings.
- Rendered development tests cap test-instance frame rates, allow longer native loads and stop checkpoint traversal on a failed handshake; these settings are opt-in diagnostics only.
- Keep one-shot checkpoint start settings out of live story-flag replication, reset their application cache for new scene generations, and retain the resumed checkpoint while native setup still reports an earlier sequence enum.
- Package the developer/checkpoint guide and record matching-DLL development reports in release metadata; update the roadmap to describe native checkpoint limits, passenger implementations and targeted ending tests.

- Shared native deaths now preserve the host's selected run/close jumpscare variant, instead of always playing one run variant on the client. The development route exercises all three variants and the complete native credits loop with shortened test-only waits, comparing host/client credit-panel states.

- 0.4.50 / protocol 8 development: host-owned co-op checkpoint files use bounded native checkpoint IDs, checksum validation, atomic replacement and backups. Main-menu Resume and F5 tools show the named restart point. Scene-entry settings survive native consumption for late joiners; newer same-scene generations reload the client and stale scene requests are ignored.
- F5 developer menu: local freecam with input/cursor restoration, flight speed/FOV controls, scene dumps, overlay toggle, checkpoint controls and explicitly armed host catch/credits tests. The freecam retains a main camera for native UI and restores the gameplay camera on exit/scene changes.
- Freecam keeps the original camera as the network pose source and blocks transmitted movement keys while tools capture input. Focused graphics tests use real window rendering so the IMGUI developer panel can be inspected.
- Passenger positions now originate from each local player and travel in normal validated pose packets; remote replicas no longer independently override the seat. Added Cabin intro seat resolution alongside RoadTrip/Pizzeria and retained F12/Shift+F12 controls.
- Custom traveler retains all appearance options, with subtler facial proportions, woven matte clothing, turn/hip motion, alternating foot contacts and terrain-aware leg placement. New regression and paired development probes cover checkpoints, camera restoration, seats and native death/credits transitions; validation is in progress.

- Spacewar helper accepts one UTF-8 byte-order mark at process startup, fixing binary IPC corruption caused by .NET Framework on UTF-8 Windows. Native tests reject repeated/midstream preambles and invalid sizes; managed transport regressions force UTF-8 input encoding. CI also runs the native framing suite without requiring the Steamworks SDK. The tester's two-PC disconnect still requires verification.

- Transport regression failures now include the actual connection status, retained reason and captured transport logs so clean-runner failures can be diagnosed.

- Publication: concise README and website separate implemented sync from verified story parity, remove estimated percentages from the primary status views, and show six actual 0.4.49 menu/character captures. Keep lazy gallery images visible while loading and prevent status badges from overflowing phone layouts. Run the managed regression gate on Windows before Pages deployment.

> Both players need plugin 0.4.51 and wire protocol 9.

- October 24 character release validation: 873 managed/log checks and both native helper suites pass. Fresh TCP-only and TCP+UDP sweeps pass all ten build scenes on the same DLL, including changed partner appearances in every gameplay scene and the retained Office typing world, with zero mod runtime errors. A paired graphics run verifies the menu, visible outfit/face previews and both remote bodies after live edits. The package was refreshed and independently verified against all 30 file checksums; game preferences were restored byte-for-byte. Status/site metadata and evidence are updated in `docs/VALIDATION-0.4.49.md`; the tester's two-account Spacewar disconnect and complete story playthrough remain unverified.
- Character editor: modern Co-op/Character tabs, isolated 3D preview, face/body framing, rotation and explicit Apply/Discard. Saved catalog choices cover face shape, skin, hair/color, three outerwear silhouettes, jacket/trouser/boot colors and accessories. Auto avatars use an original skinned winter-traveler model consistently across gameplay scenes; explicit legacy avatar overrides remain available.
- Appearance synchronization: bounded catalog indices travel reliably in a session-scoped, revision-checked message. Scene-created replicas retain their partner's appearance; disconnects clear it. Wire protocol 7 deliberately rejects older peers. Character geometry, meshes, materials and preview targets are owned and cleaned up by the mod.
- Character validation: production TCP tests cover both appearance directions, malformed payloads, stale sessions/revisions and draft behavior. Opt-in scene probes change distinct host/client looks and verify remote appearance across scene transitions.

- Snapshot recovery: failed, incomplete, stale, or unbracketed snapshots no longer open the Live gate; host catch-up retries also run with host pausing disabled, and forced snapshots clear Office/ParkingLot delta caches before resending state. Wire format remains protocol 5.
- Validation: smoke checks require applied state and both roles Live in the same gameplay scene/session/generation, reject stale log fallback, and flag failed snapshots and unresolved objects older than 15 seconds. Build/deploy helpers stop on compiler failure. Added standalone snapshot/log regression checks.

> Plugin 0.3.0 -> 0.4.44 - wire protocol 3 -> 5.
> Old < 0.3 / proto < 2 clients/hosts are rejected cleanly via Hello/HelloAck.

- Steamworks launch setup: F11 now exposes a clear local/test/custom selector; source defaults direct/Steam launches to Steamworks test mode while the local two-instance script continues to force LAN/local mode.

- Distribution: added `Build-TestPackage.ps1` to compile, run regressions, verify DLL metadata, and package the loader at archive root with a clean co-op config, checksums, and build manifest. Replaced the mislabeled 0.4.39 archive with a 0.4.44 test package; full gameplay validation is pending.
- Site/status: source dates and recent changes exclude automated refresh noise; deployment verifies the archive hash/version against its manifest. Download copy is generated from package metadata, coverage is explicitly estimated, and shared Cabin death is marked implemented with historical log evidence. Removed the failed visitor counter, compacted mobile navigation, and kept anchor headings below the sticky header.

### Co-op Cabin

- Shared chaser/death: Cabin Rick/HostEndGame now soft-targets the nearest fresh player anchor on the host, so the connected client can be chased/caught instead of Rick only measuring the local host player. A catch on either player resolves through the host's real `DeathManager` and mirrors the native death sequence on the client.
- Diagnostics: Cabin chaser/death flow now logs explicit host target selection, host/client death triggers, mirrored native death starts, and return-to-main-menu markers so manual catch passes can be verified from session logs.
- Cabin-dark cleanup: inactive optional board-game/Ouija object flags now count as applied when the target object is absent in `CabinSceneDark`, missing scalar Ouija state no longer blocks snapshot health, and normal Cabin-only NPCs are no longer expected/critical in dark-scene phases where they are not loaded.
- Scene transition reliability: fixed dark-cabin scene matching to use the real `CabinSceneDark` key from decompiled `SceneNameKeys`, so Cabin-dark readiness, retry backoff, manager flags, and NPC brain adapters no longer miss the scene because of the older `CabinDarkScene` alias.
- NPC interpolation: Cabin and generic scene `NpcBrainState` receivers now feed a shared per-frame receive-time smoother with short bounded prediction, so Pizzeria/RoadTrip/Office/ParkingLot NPC brain actors no longer only move when lower-rate state packets arrive. Moving Cabin Mike still defers to the existing high-frequency `AiTransform` smoother.
- Prediction: client-side AI/NPC visual smoothing now extrapolates briefly from buffered host samples, bounded by the existing remote-player prediction settings, so Mike and other host-authored actors move with less visible packet-step snapping while host packets remain authoritative.

- NPC brains: host-authoritative `NpcBrainState` sync for Mike variants (MikeCabin, MikeFishing, MikePostEating, MikeAfterHiding, MikeCabinCookController), hiker/window (CabinHiker + HikerCabinController + HostFixingSink), Nora, and cat — registry-based actor IDs, client-side local brain suppression, snapshot buffering, stale-sequence drops, throttled diagnostics.gated on `CurrentSequence` (HikerSequence / HostAtDoor / HostHittingDoor) instead of `gameObject.activeSelf` to stop client clumping.
- Mini-games (Jenga + Ouija): full controller state, piece/drag mini-game state, audio, initial position, planchette/table transform correction, dining-table colliders as stable mask, basement/Ouija active objects, spectator camera state. Client local mini-game brains suppressed. Compact overlay line. Mike's held Ouija table/tablet setup mirrored. False `cabinGame=5` pending/missing fixed by removing invalid Jenga collider keys, accepting diagnostic Jenga piece counts, accepting inactive mini-game level visuals, logging unresolved Cabin game keys with values/ages.
- Cooking/eating: casserole/oven prop sync via story flags + transform correction, Mike cook/eating visuals, plate masks, eating rig weights, living-room TV clip identity + playback time. Pre-Eating leak visuals suppressed on clients.
- Ambient: light switches (basement/closet/outside), bedroom TV playback, flashlight light, sink/dishwashing visuals, seated-eating player/plate visuals.
- Opening RV/truck driving intro: RV state, lights, brake/turn values, bobblehead speed, radio (clip + playback time), bag/door/light actives, truck visual transforms.
- Randomized traffic pool synced + AiTransform correction so pools no longer diverge silently. Pizzeria/RoadTrip traffic cars now mirror host car active/spline/speed/timer metadata while client-side car loop brains stay disabled.
- Seated proxies: remote player transform sending follows active seated bodies (couch, Ouija table, board-game seats, bed) instead of dropping with the disabled first-person controller.
- Post-eating/hiding: MikePostEating, shed/understairs hiding flags, key active triggers, toolshed crash breadcrumbs. Mike target selection prefers `Mike Post Eating` during hiding while game still reports broad `Eating` sequence.
- Mike animation event replication (`CabinGM.MikeAnim.StateHash/Loop/Phase10/Transition/NextStateHash`).

### Co-op Pizzeria

- Pizzeria prop/dialogue fix: client-side pizza-box manager coroutines are now stopped during local brain suppression, folded box lists are coerced to the host count instead of only hidden, animated box state can re-enable cleanly, and mirrored dialogue menus support arrow/WASD or mouse-wheel selection with Enter/click confirmation.
- Dialogue menu mirror: client response menus now stay in the co-op mirrored choice UI instead of being cleared through native subtitle display, and the same confirmation click no longer also fires a world interact request.
- Pizzeria visual stability: synthetic passenger seats now sit farther back/outboard in the truck bed so the second-player body no longer merges into the active driving camera, and the pizza-box folding manager now force-hides client-only folded/animated box leftovers when the host has no folded boxes.
- Props/traffic drift: Pizzeria pizza-box manager and traffic visuals now get a narrow live heartbeat, and folded pizza-box stack masks/counts actively hide client-only leftovers seen in SceneDiscoveryDump diffs.
- Dialogue input: host response menus now keep native PixelCrushers input unlocked/repaired while choices are visible, and client mirrored choices can route a host-authored `DialogueChoice` intent when interaction routing is enabled.
- Vehicle seats: return-to-truck passenger anchors now survive the `MikeDrivingInPizzeriaScene` -> `MikePizzeria.mikeTruckParent` handoff, so the second-player proxy keeps following the truck during `GoBackToCar` / `WaitingInCar` instead of dropping in the snowy Pizzeria lot while the host transitions.
- Vehicle seats: Pizzeria synthetic truck-bed passenger anchors now use wider/deeper left/right offsets and remain valid through Mike's `GoBackToCar` / `WaitingInCar` handoff, reducing host/client body merging during the drive intro and Moe's return-to-truck transition.
- Phone/UI: native notification pulses now include the host active edge in their mirror signature and explicitly clear inactive toast objects, so repeated or re-used message notifications can replay on the client instead of waiting for a later phone state settle.
- Phone/UI: phone mirror payload now carries native notification pulse signatures and retries/applies more quickly, so Pizzeria message toasts and chat surfaces reach the client closer to the host timing instead of only settling after the next half-second poll.
- Vehicle seats: locked passenger-seat proxies refresh from the local truck/seat resolver every frame while packets remain authoritative, reducing packet-step lag and host/client body merging during the Moe's Pizzeria driving intro.
- Visual stability: Pizzeria driving intro now ignores in-cab child seat transforms and uses synthetic rear/truck-bed offsets for second-player bodies, with camera-proximity hiding so the remote anchor/nametag stays alive without blocking the active view.
- NPC smoothing/diagnostics: generic multi-NPC IDs now normalize by component type + object name, noncritical unresolved Pizzeria actors are throttled diagnostics instead of pending spam, and NPC brain application extrapolates briefly from receive-time samples before interpolation.
- Discovery diagnostics: Pizzeria F10 dumps now include a compact summary line for manager/player/Mike/driving/pizza/truck-key state so the next host/client diff points at changed sync fields faster.
- Moe's Pizzeria exit handoff: removed the return-to-car roof passenger anchors so second-player proxies release during free-roam/eating/return-to-car instead of sticking to `roof-left`/`roof-right` while the host transitions scenes.
- Pizza prop sync: pizza boxes, lids, slices, and folding managers now resolve inactive in-scene objects, and dynamic slice keys no longer leave the client stuck with long-running `pizzeria=N` pending retries when the host/client slice lists differ during eating.
- Moe's Pizzeria vehicle handoff: Pizzeria truck intro uses the same second-player passenger-seat system as RoadTrip, with truck-bed seats during the opening drive and release during Pizzeria free-roam/eating/return-to-car instead of putting both players in the host camera seat.
- Moe's Pizzeria Mike-in-car: `DrivingIntro` now force-parents Mike to the truck, disables his NavMesh/capsule, and applies the in-car animator state so the client no longer runs a shaky/floating local Mike while the host drives.
- Diagnostics: pending Pizzeria state retries now include sampled key names/values/ages, so a future `pizzeria=N` warning points at the exact unresolved sync keys instead of only showing a count.
- Mike visibility / handoff: added host-authored `MikeDetail` phase correction for `DrivingIntro`, `ParkedOutside`, `TableSitting`, `Eating`, `GetPizza`, `TrashCan`, `ReturningToCar`, and `WaitingInCar`, including direct parent/nav/collider/animator/renderer/prop correction and diagnostics for phase, renderer count, parent mode, and driving state.
- `MikeDrivingInPizzeriaScene` opening drive: vehicle/path state, engine/key/handbrake audio, headlights/panel/bobblehead, transform correction, client-side driving brain suppression.
- Manager + story progression: current player mode, first-conversation timers, pizza/burp gates, phone UI, text-reply unlocks, soda-can seating, doors, light triggers, phone canvas/network, truck triggers, keys UI + one-shot audio. Pizzeria NPC brain registry now includes Chef and Hobo in addition to Mike, hiker, folding worker, and table NPCs.
- Camera/control: driving freeze, sitting/global FOV zoom, dialogue camera, zoom transitions, main-camera FOV, semantic look-target/look-here IDs for Mike/cashier/hiker/NPC dialogue framing, trash/truck layer switching, editor-start music. Player seat/drive/camera prop state, pizza-on-table visibility, boundary collider masks, out-of-play-zone trigger state.
- Props / media: pizza box/slice/lid + folding-worker prop (with local folding brain suppression), TV/radio media (advert/news clip selection + playback time + radio track), DontDestroyRoadTripMusic fade/playback handoff from RoadTrip.
- Specialised interactables: PizzeriaTVAudioProximity (range + inside-pizzeria volume), PizzeriaChair (interactability/layer through pickup/sitting/eating/burp/get-up), generic triggers (`OnTriggerSub` / `OnTriggerDisplaySub` / `OnTrigger` / `TriggerEventInvoker`), traffic trigger active/enabled + pool state.

### Co-op RoadTrip

- Passenger seats: remote second-player proxies can lock to RoadTrip truck back-left/back-right visual seats with an F12 seatbelt prompt, using the existing host-authored truck `PathVehicleState`/audio sync while keeping story-trigger colliders disabled by default.
- Prediction/grounding: remote player proxies and RoadTrip passenger-seat anchors use conservative visual extrapolation between packets, clamped by `RemotePlayerMaxPredictionDistance`, with host/client packets still authoritative. Proxy visuals now clamp large vertical drift back to real scene surfaces and RoadTrip fallback seats use a lower rear-seat posture.
- Camera + manager timers: dialogue camera activation, car camera rotation/freeze, FOV flags, auto-conversation timers, phone state, road-bump timers, text-reply unlocks. Camera look-target sync for Mike/bus/deer cinematic focus.
- Vehicles + bobblehead: typed `PathVehicleState` smoothing for MikeInCar + MikeTruckInLoopScene/GoingToNora/InParking. Bobblehead active/layer-switched + animator state/speed + transform correction. Car radio playback, school bus active, horror/audio music sources, RoadTrip final-conversation fade/timing fields, RoadTripTruck brake/deer-run + truck/deer audio + deer animation + deer/school-bus transform correction. RedDeer local input brain is registry-synced/suppressed when present. Mike-in-car hidden conversation flags.
- Triggers + traffic: generic triggers (`OnTriggerSub` / `OnTriggerDisplaySub` / `OnTrigger` / `TriggerEventInvoker`), traffic pool/active-state + AiTransform correction + one-shot/speed/spline trigger settings. Car loop spline/speed/timer metadata is host-authored to reduce client-local vehicle drift.

### Co-op Office

- Scene + player state: OfficeLayoutGameManager scene/player mode, first-person enablement, end-scene yellow intro/audio, coffee-sip hand animation, phone/restroom triggers, throw permission, camera FOV.
- Yellow intro + worker monitors: `YellowIntroManager` timer/index/text-visibility mask with local intro suppression. `OfficeWorkerMonitor` video sync (clip identity + playback time + material/renderer) with monitor brain suppression.
- Subcontrollers + appliances: TableManager / ComputerManager / CoffeeMachineManager / OfficePhone / TypeMasterManager / TypingShooterComputerManager. ComputerManager now mirrors private browser/sheets/type-master window state, transition flags, search typing progress, window order/rect transforms, and icon highlight masks. OfficeRadio (track/time/button). OfficeFridge + OfficeMicrowave (door/light/audio). OfficeToiletManager (stall/pee/lid/seat). OfficeJanitor (jumpscare/cleaning). OfficeWorker conversation visual + audio. OfficeLayoutUIManager + peeing UI. Transform correction for actors + movable appliance/toilet parts.
- NPC brains: OfficeJanitor and OfficeWorker now use generic host-authored `NpcBrainState` snapshot/delta sync, including client-side local brain suppression, animator state, visibility, and smoothed transform correction.
- Transition reliability: Office manager refs, field caches, and pending flags are cleared on every scene change so stale Office state cannot leak into later scenes.
- Boundaries + triggers + vending: `OnTriggerOfficeBoundsSub` reminder triggers, generic trigger suite, shared `VendingMachineManager` (cameras, triggers, slot/sliding colliders, soda-can state, audio, player-camera FOV) with client-side vending brain suppression.

### Co-op ParkingLot

- Game/player state: ParkingLotGameManager call timing, intro state, phone ringing, talking/hugging mode, throw permission, first-person, camera FOV. UI/intro/phone flags, including WhiteIntroManager active/text visibility masks. Stranger / Mike / suitcase / truck / car subcontroller state with actor + vehicle transform correction.
- NPC brains: ElevatorStranger, MikeParkingLot, and WalkingCopController now use generic host-authored `NpcBrainState` snapshot/delta sync, including client-side local brain suppression, animator state, visibility, and smoothed transform correction.
- Transition reliability: ParkingLot manager refs, field caches, and pending flags are cleared on every scene change so stale ParkingLot state cannot leak into later scenes.
- Walking cop + elevator: `WalkingCopController` NavMesh brain suppression + animator/target mirroring + transform correction. `ParkingLotElevatorManager` travel/door/audio/anti-throw state + elevator door transforms + truck tailgate transform correction. Anti-throw zones.
- Generic triggers (`OnTriggerSub` / `OnTriggerDisplaySub` / `OnTrigger` / `TriggerEventInvoker`) suppressing client-local trigger brains while mirroring active/entered/triggered/one-shot state.

### Co-op avatars

- Pizzeria avatar stability: Auto/GameModel no longer chooses story-critical `MikePizzeria` as the normal remote-player body; explicit `woodbury_pizzeria_mike` still works for diagnostics, while automatic fallback prefers non-Mike candidates or keeps an invisible nametag anchor.
- Grounding: remote-player clone placement now corrects against the visible renderer bottom every frame, so bad camera/proxy packets cannot leave the avatar floating above floors, stairs, or vehicle-seat anchors.
- Scene-model avatar cleanup: cloned in-scene avatars now strip utility/collider/push-capsule visuals in addition to story carry props, preventing the giant white capsule/egg from rendering during Cabin eating/post-eating while keeping the actual human scene model visible.
- Source / fallback path: Auto → GameModel → AssetBundle → Capsule. Auto prefers safe non-Mike scene humans; Capsule explicit-only; Auto/GameModel stays invisible rather than rendering procedural egg unless capsule explicitly configured. Render-only AssetBundle avatars with no AnimatorController rejected; wrapped avatars grounded to renderer bounds. Cabin House/Host sequence objects rejected from Auto/GameModel fallback.
- Nametags + display names: in-world HOST/CLIENT nametags for remote proxies; fallback role labels deduplicated; themed nametags hidden until a visible gameplay avatar is present. Host/client display names exchanged through Hello/HelloAck; launcher-selected names supported.
- Animation + grounding: scene-model animators force an idle clip when stationary instead of freezing in a cloned walk pose, and cloned hand-held story props (fish/plates/trays/casserole/dishes) are stripped from remote player avatars. Seated proxy raised positions preserved instead of forcing couch-sitting bodies to floor. Remote player animation driven from replicated transform motion. Buffered client-side AI interpolation for smoother Mike/NPC motion. Low-rate NPC brain corrections no longer fight Mike's high-frequency smoothing.
- Remote player body pose: transform senders now prefer active Pizzeria and Office seated/camera-holder body proxies in addition to Cabin proxy bodies. Receiver grounding now prefers NavMesh/walkable floor before incidental raycast hits, rejects table/couch/bed/prop hits as grounding surfaces, and seated-looking remote views hold a sitting clip when available or idle when not.
- AssetBundle tooling: manifest IDs, bundle/id/scale/y-offset config, exact fallback logging, launcher `-RemotePlayerAvatarId` support, Unity 2021.3 avatar bundle project + `Build-AvatarBundle.ps1` + humanoid rig/animation import + basic locomotion AnimatorController + render-only Quaternius bundle install.

### Co-op lifecycle / protocol

- Host wait gate: co-op host can pause gameplay while a connected client loads scenes or applies snapshots, with slow SceneChange/snapshot catch-up retries and a `HostWait` overlay diagnostic so the host does not progress into a desynced scene.
- Compatibility: hosts/clients with the same wire protocol now accept compatible patch-version plugin strings instead of rejecting only because the patch label differs; protocol mismatches are still rejected cleanly.
- Explicit `SessionState` machine + `Hello`/`HelloAck` negotiation + session/generation-aware `SceneChange`/`SceneReady` + `SnapshotBegin`/`SnapshotEnd`/`SnapshotAck`. UDP apply gated until `Live`. Bounded `SceneChange` retry + structured pre-Live drop logs.
- Client scene-sync guard: the latest host-transform fast path now drops and logs pre-`Live` transforms instead of applying old-scene host positions while the client is loading or snapshot-applying a new scene.
- Scene-readiness probes for RoadTripLoop, CabinSceneDark, OfficeLayout, ParkingLotScene wait for the real scene managers instead of treating them as managerless. Client `SceneReady` waits up to 15s for scene-specific managers (CabinGameManager, PizzeriaGameManager, RoadTripGameManager) before falling back to `ReadyPartial`. Snapshot state buffered/applied before `Live`.
- Host snapshot emission bracketed; normal world/story/door/holdable/AI deltas gated until `SnapshotAck` moves to `Live`; blind 5-second full-state spam removed in favor of emergency/manual resync paths.
- Wire protocol bumped to 5 with typed `SceneActionIntent`, `UiMirrorState`, `CameraRigState`, `PathVehicleState`, `SceneEventState`, and `VoiceFrame`. Plugin compatibility 0.3.0 -> 0.4.43.

### Co-op UI

- Steam identity fallback: co-op display names now fall back to Steam's local `loginusers.vdf` most-recent persona when the live Facepunch Steam API is unavailable, so nametags can still use Steam names on installs where the bundled native Steam DLL does not expose manual-dispatch exports.
- Steamworks launch compatibility: normal direct/Steam launches default to the public Steamworks test app, while the local two-instance LAN launcher defaults the override off unless explicitly requested; the app-id mode can be selected from the F11 menu, environment variables, launch arguments, or the local pair launcher.
- Host waiting spinner: small themed IMGUI indicator for waiting-to-join, scene-load, snapshot-sync, and reconnect waits; driven by realtime so it keeps animating while host gameplay is paused.
- Dialogue UI mirror: host-authored response menus now mirror through `UiMirrorState` in every scene that raises `DialogueSystemEvents`, rendering through the game's subtitle surface when available while keeping client choices view-only.
- F11 main-menu co-op setup panel: mode selection, host/client connect, LAN endpoint settings, display name, avatar source/id tuning, overlay toggle, SceneDiscoveryDump toggle — no longer need to edit `BepInEx/config/com.woodbury.spectatorsync.cfg` by hand.
- Overlay: `Session: <state> sid=<id> gen=<n>` line plus snapshot ack/retry or pending/missing counts. Compacted into styled two-column-sized panel; sync labels shortened. Always-on bottom-center `F2F WOODBURY CO:OP` brand mark. Expanded host/client connect logs (bind endpoint, session id, remote endpoint, retry reason, disconnect events).
- Dialogue: remote dialogue routed through the game's native subtitle UI when available; client UI conversation suppressed; drift detection retained. Dialogue camera locks forcibly released during Mike conversations.
- Host UI mirroring: Pizzeria + RoadTrip + Office UI managers (intro/fade canvases, dialogue cameras, phone pause/allow/canvas state, RoadTrip transition music, Office peeing UI).
- Phone/text mirroring: host-authored phone message snapshots now ride through `UiMirrorState` snapshots/live deltas, applying message batch visibility, pending-reply flags, sender/notification labels, and network status on the client without calling local notification gameplay methods.
- Death/hiding outcome mirror: Cabin `DeathManager` chase/haunt/caught/dead state, jumpscare light, and post-effect component enabled flags now mirror through host-authored Cabin state so the client follows the same end-state when the hiding/chaser flow catches a player.
- Proximity voice: added config/menu-gated LAN voice frames over the existing co-op transport, spatial remote playback, compact mic/peer level HUD, overlay diagnostics, and host-side loud-voice hooks for Cabin hiker/chaser hiding checks.
- Footsteps: host/client movement now emits config/menu-gated spatial remote footstep events over `SceneEventState`, with stale-event filtering and overlay diagnostics.

### Tooling / diagnostics

- `scripts/Compare-SceneDiscoveryDump.ps1` diffs host/client SceneDiscoveryDump logs by scene/component/field and produces parseable `SceneDumpDiff` lines for identifying remaining unsynced state. F10 manual `SceneDiscoveryDump` hotkey gated by `[Debug] SceneDiscoveryDump`; the diagnostic is enabled by default for current iteration runs.
- SceneDiscoveryDump timed diagnostics: optional `[Debug] SceneDiscoveryDumpIntervalSeconds` emits parseable `SceneDiscoveryDumpTimed*` blocks at a fixed realtime interval, and `Launch-CoopPair.ps1` can write the interval into host/client configs for long parity runs.
- Experimental scene dump crawler: optional host-side `[Debug] SceneDiscoveryDumpCrawler` cycles through a configured scene list, emits parseable `SceneDiscoveryDumpCrawler*` blocks, waits for the co-op peer to be `Live` by default, and can be launched through `scripts/Launch-SceneDumpCrawler.ps1` for faster all-scene field inventory collection.
- `Run-CoopSmoke.ps1` end-to-end smoke flow + `Launch-CoopPair.ps1` per-instance Unity log files + instance-cap safety + default windowed launch args. Default to manual co-op startup unless `-AutoStartHost` / `-AutoConnectClient`.
- Session log filenames include mode + ms timestamp + pid so same-PC host/client runs don't collide. Throttled overlay/status logging. Mike-sync-target log throttled on `Transform.GetInstanceID()`. Client "runtime state held local" log bucketed per-reason. Shutdown retry noise quieted after intentional disconnects.
- Avatar diagnostics: source, fallback reason, renderer count, bounds, animator count, enabled-collider count in BepInEx + session logs.
- Restored missing `sharedassets5.assets.resS` / `sharedassets6.assets.resS` from cleanup backup after Unity logs showed missing streamed texture data.

## 0.2.30
- Co-op: enqueue TCP host transforms for main-thread apply and update applied latch timestamps from ApplyHostTransform.

## 0.2.29
- Co-op: apply host transforms when latch sequence advances and log apply failures (rate-limited).

## 0.2.28
- Co-op: add host-state counters (enqueued/sent/read/applied) and host-transform latch stats to overlay/logs for debugging.

## 0.2.27
- Co-op: apply host transforms when the latest TCP/UDP receive timestamp advances (fallback when latch consumption stalls).

## 0.2.26
- Co-op: consume latest host transform by sequence ID to avoid missing updates due to counter/seq race.

## 0.2.25
- Co-op: apply host transforms when network transform counters advance to avoid missed updates.

## 0.2.24
- Co-op: apply host transforms based on latest network timestamps, not only queued messages.

## 0.2.23
- Co-op: host transforms are now latched in the client receive loop and consumed on the main thread to avoid missed updates.

## 0.2.22
- Co-op client: accept host transforms regardless of player id and track last host id for debugging.
- Co-op overlay/logging: show per-channel transform receive stats (TCP/UDP) and last source.
- Co-op dialogue overlay: enforce a minimum display time and ignore premature clear messages.

## 0.2.21
- Co-op: host transform sending now runs in the server loop using the cached transform (TCP/UDP heartbeat at SendHz) to avoid stalls.

## 0.2.20
- Added env var overrides for config/mode/ports (WSS_CONFIG, WSS_MODE, WSS_UDP, WSS_HOST_IP, WSS_HOST_PORT, WSS_UDP_PORT).

## 0.2.19
- Co-op: if host can't sample a fresh transform on Ping, reply with cached transform.

## 0.2.18
- Co-op: stop using `TcpClient.Connected` for connection gating to avoid false disconnects.

## 0.2.17
- Co-op: handle Ping on host thread and reply with Pong carrying a fresh host transform.
- Force `Application.runInBackground` to keep host/client ticking when unfocused.

## 0.2.16
- Fix TCP framing reads for co-op/spectator streams and centralize the frame reader.
- Prioritize TCP messages over UDP to avoid starving reliable state updates.

## 0.2.15
- Co-op: piggyback host transform on Pong replies as a reliable fallback for host updates.

## 0.2.14
- Co-op AI sync: replicate NavMeshAgent transforms and disable local NavMeshAgent on clients.
- Client: spawn a full host proxy (not just a capsule) when possible.
- Added UnityEngine.AIModule reference for NavMeshAgent use.

## 0.2.13
- Client: suppress trigger scripts/colliders and interactables to reduce local story drift.
- Dialogue: added start/advance/choice/end events with drift detection and overlay instrumentation.
- Co-op host: keep sending transforms before SceneReady; freecam uses unscaled delta time.

## 0.2.12
- Added heartbeat logging for host/client send/receive timing in session logs.
- Throttled overlay snapshot logging to reduce log spam.

## 0.2.11
- Added per-session log file and overlay/status logging for easier debugging.

## 0.2.10
- Co-op: send TCP fallback player transforms and use best available camera during cutscenes.

## 0.2.9
- Co-op: mirror host dialogue/subtext lines to client and suppress local dialogue UI.

## 0.2.8
- Co-op client: force FROM_MENU when host provides START_SEQ to prevent driving intro.

## 0.2.7
- Co-op client: set Cabin start sequence prefs to skip driving intro reliably.

## 0.2.6
- Co-op client: force skip cabin intro if stuck in driving sequence and snap to host.

## 0.2.5
- Co-op scene sync: include build index and handle null async loads with fallback.

## 0.2.4
- Co-op client: defer gameplay lock while loading scenes and add load-timeout fallback.
- Co-op overlay: show scene load progress percent.

## 0.2.3
- Added optional co-op auto-start host and auto-connect client config entries.

## 0.2.2
- Co-op scene handshake (SceneReady + resend) and full snapshot after ready.
- Added co-op debug overlay lines (ping/UDP/scene sync/queues).

## 0.2.1
- Added UDP channel for high-frequency camera/transform updates with TCP fallback.

## 0.2.0
- Experimental co-op scaffolding: host/client modes, interaction relay, and world state sync.

## 0.1.0
- Initial MVP: host/spectator, scene sync, camera sync, progress markers.
