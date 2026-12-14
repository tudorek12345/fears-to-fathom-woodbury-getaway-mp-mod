# Woodbury Co-op 0.4.51 validation

Tested on Windows on 14 December 2026. **Protocol 9 requires the same complete package on both PCs.** The mod targets the x64 Mono build of Woodbury Getaway on Unity 2021.3.33f1. [Download manifest](../site/downloads/build-info.json) · [Player instructions](../INSTALL.txt) · [Discord announcement](../site/downloads/woodbury-0.4.51-discord.txt)

## What passed

| Check | Result and scope |
| --- | --- |
| Release build | Zero warnings and zero errors. The test scripts check each runtime report against the DLL being packaged. |
| Automated checks | 1,710 managed checks covering pose, wire format, interactions, board state, checkpoints and transport, plus 79 snapshot and log checks. Both native CTest targets passed, including separation of Steam diagnostics from binary output. |
| LAN scene sweep | Two game processes on one PC, TCP and UDP, with rendering enabled. All ten build scenes passed. Disclaimer was boot-only. Office was visited twice, before and after the additive typing game. Menu, appearance, pose, story field and snapshot checks ran. No mod runtime errors or retry backlog warnings were classified. |
| Traveler | 154 isolated pose captures from both perspectives across six gameplay worlds and the additive typing scene. All 154 had distinct hashes and between 205 and 263 of 1,536 sampled pixels different from the background. The sample catches blank renders. Natural gait and hand placement still need visual testing on every prop. |
| Shared inventory | The paired LAN run verified the cup and lid interaction, alignment to the visible hand, lid consumption, spawned can pickup and removal. |
| Basement Ouija | On LAN, the host applied 118 guest movement samples. The guest observed 45 board frames during the measured window. Both rendered views passed the light check, with 4,101 bright samples in total across two 3,600-point grids. Both players left the table. |
| Spacewar with Steam | The standalone helper and a fresh Unity host using the packaged binaries each initialized App ID 480, created a lobby and reached Steam relay readiness on this PC. The helper exited when its game process closed. |
| Spacewar with a local peer | Two test helpers linked the production host and guest through a local named pipe. Tests covered Hello, acceptance, 384 ordered world updates and 12 guest input replies. Separate fixtures exercised a dropped first probe, the relay retry event, rejection and disconnect. These checks use simulated peer identities. The same test transport ran the two game processes through the board route with both exits, 118 guest movement applications and 45 observed frames. The Office carry route also passed through both helper processes, including grip alignment, guest lid use, spawned can pickup and removal. |

## What the tests did

- The scene sweep used the game’s scene loader and selected scripted probes. It verified entry and synchronization in each scene. The route went through the main menu, Office, the typing game, Office again, Parking Lot, Road Trip, Pizzeria, Cabin, Dark Cabin, credits and menu return.
- The Office probe used the native cup and lid dispensers, staged coffee in the cup, attached a lid from a guest request, then picked up and destroyed an instance of the vending prefab. The guest checked its grip, replicated fill state, inert can and removal. This skips the recipe and vending purchase dialogue. Both players share the host’s inventory.
- The board probe used a named Cabin start, staged the basement table and advanced dialogue programmatically. Guest input passed through the normal co-op messages while native timers ran. The probe checked YES, the two questions, the scare and release of both players. The board box was supplied for the exit. The walk to the table and subsequent story choices still need a full playthrough.
- The official Steam client and a single signed-in account were available. App ID 480 ran in the separate helper. The local test peer uses a named pipe on this PC. Live two-account join, sustained Internet traffic, real relay failover, the reported early disconnect and gameplay reconnect remain unverified.
- Two base installation errors were recorded separately. The game’s own Steam library lacks `SteamAPI_ManualDispatch_Init`, and calls to `Steamworks.Data.Achievement.Trigger` then fail in the credits. The game library was left in place. The helper uses its own Steam runtime.
- The [0.4.50 development notes](VALIDATION-0.4.50.md) describe earlier checkpoint, passenger, death and credits work. The release evidence covers only the routes listed here.

## Reproduced defects

The additive typing mini-game retains the Office. During a paired run, a worker’s Office parent path caused `Invalid NPC parent path` between snapshot begin and end. The wire validator now recognizes only non-vehicle Office NPCs under the Office hierarchy during that overlay. A subsequent run completed the return to Office. Room occlusion also hid the model in several isolated Office pose captures. Disabling occlusion on the probe camera restored the full set.

During board development, the guest initially received the board transforms while its table view was dark. Both cameras now render the lit board. [Host view](../site/assets/showcase/051/ouija-host.png) · [Guest view](../site/assets/showcase/051/ouija-client.png)

When a new lobby member sent the first packet early, the route could stall until the connection timer expired. The helper publishes the validated peer before delivering packets and the managed stream repeats startup probes. A qualifying initial 5008 used to close the helper that held the new routing setting. The helper now retains the lobby for one relay attempt, with a separate bounded timeout. An established peer loss still ends the session.

## Reproduction and provenance

Run the following on an isolated copy with compatible local references and the loader installed. The paired scripts share the game’s Windows preferences. They back up and restore them and decline to launch over an existing game.

```powershell
.\scripts\Build.ps1
.\scripts\Test-SyncRegression.ps1
.\scripts\Run-AllSceneSmoke.ps1 -GameDir $scratch -SceneSeconds 25 -ProbeMenuAndAnimations -ProbeStoryParity -ProbeCharacterAppearance -CaptureGraphics -NoBuild
.\scripts\Run-DevelopmentSmoke.ps1 -GameDir $scratch -OuijaOnly -CaptureGraphics -NoBuild
.\scripts\Run-DevelopmentSmoke.ps1 -GameDir $scratch -CarryOnly -NoBuild
```

For the test peer, use a separate scratch installation with the compiled test executable from `tests/FakeSpacewar/bin/Release/net472` in the helper directory and add `-SpacewarFixture` to a development route. This option checks the installed test executable hash. The distribution contains the real native helper. [Native build and one-account probe instructions](../tools/SpacewarHelper/README.md)

| Artifact | SHA-256 |
| --- | --- |
| Game executable | `c1ba938a543fc9f4288efc7931a981a42a20ec9a211968db2d0f38ebcf2baa67` |
| Assembly-CSharp.dll | `3887a630a9c9602f9d673170e2360be55c8afa6478c0636db5d31185c3c0b68f` |
| WoodburySpectatorSync.dll | `ff442404debe493b7be2d9c5bb7c3e64573125a9fbec7d6ad5ff149afe1d6b89` |
| Woodbury.Spacewar.exe | `4118ecf5a4325a6b394e2d363517fb0abe3b802b746cd9315c833ee045004735` |
| LAN scene report | `08c86820ca7b45bd5deaee764c0695c6c4124f81910e781aaa4a3f79eb71af0e` |

A rebuild after committing changed the PE timestamp, module ID and Source Link debug identifiers. Packaging used the preserved, scene-tested DLL with `-TestedPluginPath`. The extracted archive passed all 31 listed SHA-256 checks, including the plugin and native helper. The shipped Steam runtime matches the previous public package.

The [build manifest](../site/downloads/build-info.json) also records the source commit, archive checksum and SHA-256 of each passing development report. Raw game logs and inspection data remain local.

### Static inspection

The following locations in the tested Assembly-CSharp.dll informed the implementation. They describe the inspected build. Runtime results are listed separately above.

| Area | Inspected methods and RVAs | Local evidence ID |
| --- | --- | --- |
| Board | StartPlaying 0x53bb8, ContinuePlaying 0x53c24, HandleMouseMovement 0x53fc8, MoveToYes 0x54105 | `ev_7609ccb1ba24bb6cbcb6ef3f298ae09825d13a567e93661d72bc2d5bc35efdb0` |
| Hands and interaction | PlayerController.Interact 0x6ef20, CoffeeCup.Clicked 0x59324, Holdable.GoToPosition 0x5b090 and Throw 0x5b12c | `ev_02f87c0bae7001592234140ca44b2b1d245128a2573ef6ca33dd63c11f6b8144` |
| Dispensers | CupDispenser.Clicked 0x5a480, LidDispenser.Clicked 0x5b2b8 | `ev_66756c0f35fbfa8c02bd0951c7158da45963b05760a86a4d14e34194105a59b0` |
| Vending | DropCanToFloor 0xbcd58 | `ev_785e4b8bbbd93bca6b891c109abfeae9a6219ab6653b564694fb2b0a53ecc1fa` |
