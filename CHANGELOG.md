# Woodbury Co-op changelog

## Unreleased

- Retire the temporary v0.7.0 deployment workflow after GitHub left it queued through the one-time runner session. The standard Pages workflow remains active.

- Add a one-time, owner-dispatched Pages job for the v0.7.0 release during the hosted runner delay. Require the reviewed site tree and the same package and privacy checks as the standard workflow.

- Restore workflow publishing after the temporary branch deployment check. Offer GitHub’s lightweight container for manual deployments and retain the standard Ubuntu push job.

- Allow a manual Pages deployment on a standard macOS runner while Linux is queued. Run the same package checks and confirm the website still matches main before publishing.

- Link the GitHub player guides directly to the release asset and bundled instructions so downloads stay available during a Pages deployment.

- Allow a manual Pages deployment on a GitHub-hosted Linux ARM64 runner when the standard queue stalls. Keep the same ZIP and source checks.

- Show in-game backgrounds from paired sessions. Pause the scene rotation or select another view. Reduced motion starts on a still.

- Verify the versioned Windows ZIP, plugin and helper against the player manifest before updating Pages. Keep the legacy Hotfix 1 archive at its original URL.
- Check the release identifier and matching player notes when deploying bundles that share a menu version.

- Keep the public release tree focused on the website, downloads and player guides. Check the package version, file size and SHA-256 before deploying the site.

## v0.7.0 · Windows test build · 2026-12-30

Both players need the [complete Windows ZIP](https://github.com/tudorek12345/fears-to-fathom-woodbury-getaway-mp-mod/releases/download/v0.7.0/Woodbury-Co-op-v0.7.0.zip). Compare build `0.7.0-rc1-p12-ipc9` on both PCs. This version uses protocol 12 and Steam helper IPC 9.

### Two rods at the lake

- Choose your own bait, cast alongside your partner and decide whether to keep each catch. Only the player fishing sees their reel and catch controls.
- Keep three common carp each. The two counters show your personal totals. The bucket shows shared story progress.
- At 3/3 each, talk to Mike if he is still by the water. Both players can follow the bucket into the kitchen.
- Fishing checkpoints save both totals and story milestones. Resume with a fresh cast. Keep a backup of your v0.6.0 checkpoint before upgrading.

### Chapter changes and recovery

- Both players see a loading notice when leaving the Pizzeria. Old clicks and seat updates no longer carry into the Cabin.
- The guest’s truck catches up gradually after delayed updates. The game can still move it abruptly when placing it on the road.
- A guest can return to the same Jenga turn or Ouija round after reconnecting. The typing game ignores letters sent for a previous word.
- F8 separates movement delivery from playback. F10 saves a timeline on each PC so you can compare both views.

### What passed locally

- Two game windows on one PC passed 13 of 13 scripted runs. The players agreed on all 96 transitions back to live play across those runs.
- Both players fished at once. A mid-reel disconnect cancelled the guest’s line and preserved both totals. Dinner started once.
- Four Cabin loads paused for 1, 6, 8 and 12 seconds. Each ended with one arrival. Loading can still cause a visible pause.
- The tests covered all 10 scenes and 12 checkpoint resumes. In a separate TCP test, a replacement guest rejoined the same host after the guest process stopped.

### Still to test

- Hands-on fishing with natural catches and a continuous campaign from Office to credits without chapter jumps.
- Live invitations between separate Steam accounts, Internet driving and reconnects, and real microphones. Voice starts off.

## v0.6.0 · Windows test build · 2026-12-30

Both players need the [complete ZIP](https://tudorek12345.github.io/fears-to-fathom-woodbury-getaway-mp-mod/downloads/woodbury-coop-v0.6.0.zip?v=0.6.0). Compare build `0.6.0-rc1-p11-ipc9` in Multiplayer before joining. This update uses protocol 11 and Steam helper IPC 9.

### Rejoining and driving

- Accept the returning guest’s first movement update on LAN. If UDP goes quiet, movement continues over TCP until both sides can use UDP again.
- Keep delayed friend-list or invitation errors from ending a Spacewar session. Release the guest slot when a join is abandoned.
- Smooth truck movement after delayed updates. The host resolves competing seat requests and each passenger keeps their own view. Press **F12** to ride along and **Shift+F12** to request the other side.
- Smooth sideways steps, gaze and hand movement. Keep passengers, other characters and traffic attached to the right vehicle as scenes change.

### Shared story and interactions

- Keep guest story progress separate from local saves. Preserve the host’s checkpoint entry when the guest joins. Ignore repeated loading messages so they cannot move an already seated guest.
- Check the shared world before applying it, retry missing items and retain events that arrive while the guest waits for the host to confirm the scene.
- Keep the Office loaded during typing retries. Synchronize doors, parking lot interactions, Pizzeria props, phone alerts and dialogue choices. Guard against duplicate purchases and responses.
- Use the guest’s selected hand for dropping, drinking and giving. An empty hand leaves the other item alone. Give feedback when an action is out of reach or the receiving hand is occupied.
- Reject outdated Jenga and Ouija moves. Retry missing fishing rods and synchronize cooking ingredients, meals, plates and resets. Update shared hiding, pursuit, scares and ending state in the Cabin.

### Voice and troubleshooting

- Clear queued voice when a player mutes, changes roles, loads a scene or disconnects. Proximity voice starts disabled in the ZIP.
- Check the build and connection with **F8**. Press **F10** on both PCs after a problem to save matching timelines. See [setup and controls](INSTALL.txt) and [test coverage](STATUS.md).

## v0.5.0 Hotfix 1 · Windows test build · 2026-12-22

- Smooth out passenger movement during Road Trip and the drives to the pizzeria and cabin.
- Keep nearby travelers from blocking the driver or the Ouija pickup view.
- Let guests try again after missing a Jenga block. Fix a rendering error when tracing starts.
- Both players need the full update. The menu still shows 0.5.0. Check `BUILD_INFO.json` for `0.5.0-hotfix1`.

## v0.5.0 · Windows test build · 2026-12-22

- Customize your traveler with new bodies, clothing, walking animations and hand poses.
- Guests can carry loose items and drinks, hand them to the host, help with typing, play Jenga and guide the Ouija planchette.
- Improved scene loading, dialogue choices, checkpoints and synchronization for vehicles, doors, phones, fishing and cooking.
- Steam Spacewar now offers automatic or relay-only routing, connection details and retries after a temporary disconnect.

Local two-player checks covered all ten build scenes, eight reconnects, twelve checkpoints and a ten-minute session. Steam hosting was checked on one account. A two-account Steam session over the Internet and a continuous co-op campaign still need testing.
