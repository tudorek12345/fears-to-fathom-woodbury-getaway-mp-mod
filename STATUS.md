# Woodbury Co-op v0.6.0 · 30 December 2026

**Experimental Windows build.** Both players need the [full ZIP](https://tudorek12345.github.io/fears-to-fathom-woodbury-getaway-mp-mod/downloads/woodbury-coop-v0.6.0.zip?v=0.6.0). Check `BUILD_INFO.json` for release and plugin `0.6.0`, protocol `11` and Steam helper IPC `9`. Multiplayer should show `0.6.0-rc1-p11-ipc9` on both PCs.

## What passed locally

The automated suite passed 2,592 checks, including movement, message handling and simulated Steam traffic. The following in-game checks ran with a host and guest on one Windows PC using the packaged plugin.

| Route | What the pair checked |
| --- | --- |
| Interrupted drive | The pair switched seats, recovered from a 624 ms gap in truck updates and finished the next conversation once after the guest rejoined. The test checked movement, passenger placement and cameras in Road Trip, Pizzeria and the Cabin intro. |
| Checkpoints | Both players reached all 12 supported restart points. Resume returns to a checkpoint and may restart an interrupted conversation or puzzle. |
| Items | The pair checked two occupied hands, drinking, dropping, handing an item over and competing for a pickup. |
| Scene coverage | The pair covered 10 scenes, counting the startup disclaimer once. Scripted checks compared selected story, inventory, character and animation states, including the return to Office after typing. |
| Deaths and credits | All three death variants returned to the menu. Both players saw the eight credit panels during a test with shorter waits. |
| Rejoins | At eight points including typing and an occupied truck, the guest committed one snapshot and applied two held events. Duplicate readiness messages caused no extra placement or displacement. |
| Vending and phone | Purchases reached the native game in Office and Pizzeria. Two phone notifications played, and replaying the second message produced no third alert. |
| Cabin | Both sides followed a catch and release, cooking and serving plates. The guest rejoined once per Ouija round and both players agreed on the turn. |
| Typing and Jenga | The pair retried a failed word and returned to Office. Both saw the Jenga turn handoff and a separate tower collapse. |
| Simulated Spacewar | The guest handed over an item with delayed, lost, duplicated and reordered movement packets. This test ran locally with a simulator. |


## What remains unverified

The scripted routes sample selected events. They leave other dialogue branches, competing inputs and a continuous Office-to-credits playthrough open. Live invitations and reconnection on separate Steam accounts, Internet driving and live microphone use still need testing. The local game also logged a native Steam initialization warning during the scene checks.

[Player notes](https://tudorek12345.github.io/fears-to-fathom-woodbury-getaway-mp-mod/downloads/woodbury-0.6.0-notes.txt) · [Setup and controls](INSTALL.txt)

## Previous release · v0.5.0 Hotfix 1

**In-game version** `0.5.0` · **Protocol** `10` · **Experimental test build**

Two instances on one PC passed targeted checks for driving, guest typing, Jenga and both Ouija rounds. A continuous campaign and live two-account Steam play are still unverified.

The [Hotfix 1 archive](https://github.com/tudorek12345/fears-to-fathom-woodbury-getaway-mp-mod/releases/tag/v0.5.0-hotfix1) lists `0.5.0-hotfix1` in `BUILD_INFO.json`. It cannot join v0.6.0 sessions.

[Chapter status](https://tudorek12345.github.io/fears-to-fathom-woodbury-getaway-mp-mod/#sync) · [Changes](CHANGELOG.md)
