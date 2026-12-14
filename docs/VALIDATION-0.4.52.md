# Woodbury Co-op 0.4.52 validation

Windows test build, 14 December 2026. Both players need the full v0.4.52 bundle. The game protocol is 9 and the Steam helper protocol is 7. The target is the x64 Mono build of Woodbury Getaway on Unity 2021.3.33f1.

[Official download](https://tudorek12345.github.io/fears-to-fathom-woodbury-getaway-mp-mod/) · [Build manifest](../site/downloads/build-info.json) · [Player instructions](../INSTALL.txt) · [Discord announcement](../site/downloads/woodbury-0.4.52-discord.txt)

## Steam and the menu

| Check | Result |
| --- | --- |
| Real Steam, one account | The standalone helper initialized App ID 480, returned a nonempty friend list, created a lobby, refreshed friends while hosting and reached relay readiness. Steam retried a relay configuration download after a temporary HTTP 504. |
| Real game, one Steam account | Opened Multiplayer, selected Spacewar, loaded the roster, filtered to an empty result, cleared the search and hosted with the Invite button enabled. Refreshed the list and closed the session. No live invitations were sent. |
| Real game, simulated contacts | A separate test driver exercised the Unity buttons and input fields. Paged the list, filtered a name, hosted, observed a send acknowledgement, declined a guest invitation and accepted another. The public menu captures use fictional names and a test lobby. |
| Paired game menus | Two game processes used the local helpers. The host searched for the fictional guest and clicked Invite. The guest saw the expected sender and clicked Accept invite. Both sides reached Live in the main menu at the same scene generation after acknowledging the snapshot. |
| Two local helpers | Searched for a guest, sent an invitation and waited for explicit acceptance before joining. The production client and server exchanged a handshake, 384 ordered world updates and 12 guest replies. Named pipes supplied the simulated Steam link. |
| Guard conditions | Tested stale and duplicate invitations, foreign lobbies, the wrong build, a changed host, non-friends, a rejected send without losing the lobby, a dropped probe, a relay retry and disconnection. |
| Automated checks | The plugin built with zero warnings and errors. 1,726 managed protocol, game and transport checks, 79 snapshot and log checks, and both native CTest targets passed. |

## Game checks

The LAN sweep used two rendered game processes on one PC with TCP and UDP. All ten build scenes passed. Disclaimer was boot-only. The scripted route visited the main menu, Office, the additive typing game, Office again, Parking Lot, Road Trip, Pizzeria, Cabin, Dark Cabin, credits and menu return. The menu, character, animation, story and scene checks passed with zero classified mod runtime errors.

The targeted Office and basement checks passed over LAN and again with two local Spacewar helpers. The LAN host applied 117 guest movement samples at the Ouija board. The local Spacewar host applied 118. Each guest observed 45 board frames in the measured window. Both rendered light checks passed.

The Office test used the native dispensers and staged a cup, lid and vending object. The Ouija route started from a checkpoint and advanced scripted dialogue. It exercised guest input, YES, both rounds, the scare and both exits. These targeted checks skip the story paths leading to the table and the vending purchase dialogue.

The base installation reported a missing SteamAPI_ManualDispatch_Init entry point and an achievement exception in the credits. The game’s own Steam library was left in place. Spacewar uses a separate helper process and Steam library.

## Release checks

The game tests used the same plugin DLL as the archive. All 31 listed file hashes matched after extraction. The shipped helper uses the same Valve-signed Steam runtime as v0.4.51. The final package’s helper loaded the friend list and reached relay readiness. The public website preview was tested at six widths from 320 to 1,440 pixels, including the Spacewar setup, download version, gallery, release links and checksum copy.

## Remaining checks

A second Steam account on another PC is still needed to verify real invitation delivery, callback timing, an Internet join, sustained relay traffic, the reported early disconnect and reconnection. Open Multiplayer → Spacewar on both PCs before inviting. Test both a fresh invitation and the lobby ID fallback after a restart. A complete two-player story playthrough remains unverified.
