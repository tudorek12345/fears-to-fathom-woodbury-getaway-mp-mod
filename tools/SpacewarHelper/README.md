# Woodbury Spacewar helper

Adapted from tudorek12345's local MWCMP `tools/SpacewarHelper` and `Net/SpacewarWire.cs`. Woodbury uses its own lobby identity (`tudorek12345.woodbury.spacewar.v1`), a two-member limit and its own executable. MWCMP lobbies cannot join this mod.

Build on Windows x64 with CMake, MSVC C++ build tools and an official Steamworks SDK:

```powershell
.\tools\SpacewarHelper\Build.ps1 -SteamworksSdk "<sdk-directory>"
```

This builds the helper, runs native core and stdout-isolation tests, and stages `build/spacewar-package/Spacewar`. Deploy/package scripts copy that directory to `BepInEx/plugins/Spacewar`. SDK headers and game assemblies are not shipped. Keep the helper's `steam_api64.dll` in its own directory.

Open Multiplayer (F11) and choose Spacewar on both PCs. Use separate Steam accounts. The guest keeps that screen open. The host chooses **Host game**, searches by Steam name or ID and selects **Invite**. The guest can accept or decline. For a manual join, copy the new ID after each restart. There is no host migration.

## Steam friends in 0.4.52

The plugin opens one idle helper for the Spacewar menu and hands it to the host or guest on connection. Closing the menu before connecting releases it. Switching to LAN also stops the listener. The host’s in-game F11 panel uses the existing connection. Keep the helper and plugin together. IPC version 7 adds presence to friends and the expected host and name to invitations. The game protocol remains 9.

The helper enumerates immediate friends and only sends invitations from a validated lobby with a free seat. Steam acknowledging a send does not prove delivery. Both the invite callback and Steam join requests trigger a lobby metadata lookup. Only Woodbury lobbies from matching friends on the same release and protocol can prompt a guest. Acceptance rechecks the owner and membership before starting the packet handshake. No invitations autojoin. See [Valve’s lobby invitation documentation](https://partner.steamgames.com/doc/api/ISteamMatchmaking#InviteUserToLobby).

The helper uses App ID 480 only in its process and directory. The mod sends its existing frames through bounded, reliable, ordered Steam messages, split into 64 KiB chunks. Snapshot reliability takes priority; unreliable pose/voice channels are future work. [Valve documents the ordering contract here](https://partner.steamgames.com/doc/api/ISteamNetworkingMessages#SendMessageToUser).

`scripts/Test-PlayerPoseRegression.ps1` tests the real managed stream against a fake helper, including fragmentation, unauthorized senders, excessive lobby membership and peer departure. These tests do not establish Internet/relay performance or two-account interoperability. To probe real friend enumeration, lobby creation and a roster refresh without sending any invites after building the regression executable:

```powershell
.\tests\SyncRegression\bin\Release\net472\SyncRegression.exe --probe "<absolute-path-to-built-Spacewar-directory>"
```

Startup input accepts one UTF-8 BOM emitted by .NET Framework on UTF-8 Windows. Later frames remain strictly binary; repeated/midstream preambles and invalid lengths are rejected. The native core suite covers this without a Steamworks SDK.

## Joining in 0.4.51

The host and guest check lobby membership, then exchange reliable probes before starting the game handshake. If the first probe arrives before the guest starts sending, the guest replies immediately. Pending probes repeat at one-second intervals. They stop as soon as the peer sends a valid packet.

For an initial Steam rendezvous failure (5008) with both relays ready and the SDK configuration accepted, the native process closes that peer session, keeps the lobby and emits a single `RelayRetry` event (113). The managed stream starts another bounded probe window in that same process. An established connection loss still ends the session. Install the helper and plugin together.

`Test-SyncRegression.ps1` runs two production managed endpoints through two test-only helper processes connected by a local named pipe. It also checks a dropped probe, a relay retry and terminal failures. `SyncRegression.exe --probe <Spacewar directory>` exercises the real App ID 480 host on one account. A test across accounts still requires two players.
