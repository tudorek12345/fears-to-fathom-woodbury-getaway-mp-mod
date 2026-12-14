using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Coop;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.UI
{
    public sealed class CoopMainMenuPanel
    {
        private readonly Settings _settings;
        private bool _manualVisible;
        private Vector2 _scroll;
        private string _friendSearch = "";
        private int _friendPage;
        private bool _showFriends;
        public bool NativeMenuBound { get; set; }
        private Rect _rect = new Rect(24f, 120f, 360f, 430f);
        private string _lobbyIdText = "0";
        private string _hostIpText;
        private string _hostPortText;
        private string _udpPortText;
        private string _displayNameText;
        private string _avatarIdText;
        private string _avatarScaleText;
        private string _avatarYOffsetText;
        private string _steamworksAppIdText;
        private GUIStyle _windowStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _smallButtonStyle;
        private GUIStyle _fieldStyle;
        private Texture2D _panelTexture;

        public CoopMainMenuPanel(Settings settings)
        {
            _settings = settings;
            RefreshTextFromSettings();
        }

        public bool IsVisible
        {
            get
            {
                if (_settings == null || _settings.CoopMenuEnabled == null || !_settings.CoopMenuEnabled.Value)
                {
                    return _manualVisible;
                }

                return _manualVisible || (IsMainMenu() && !NativeMenuBound);
            }
        }

        public void Toggle()
        {
            _manualVisible = !_manualVisible;
            _showFriends = false; _friendSearch = ""; _friendPage = 0; _scroll = Vector2.zero;
            RefreshTextFromSettings();
        }

        public void Draw(CoopServer server, CoopClient client, Overlay overlay, Action<string> sessionWrite)
        {
            if (!IsVisible) return;

            EnsureStyles();
            UnlockCursorForMenu();
            _rect.width = Mathf.Min(380f, Mathf.Max(320f, Screen.width - 48f));
            _rect.height = Mathf.Min(510f, Mathf.Max(390f, Screen.height - 70f));
            _rect.y = Mathf.Clamp(_rect.y, 0, Mathf.Max(0, Screen.height - _rect.height));
            _rect = GUI.Window(44270, _rect, id => DrawWindow(id, server, client, overlay, sessionWrite), "Woodbury Co-op", _windowStyle);
        }

        private void DrawWindow(int id, CoopServer server, CoopClient client, Overlay overlay, Action<string> sessionWrite)
        {
            GUILayout.BeginVertical();
            _scroll = GUILayout.BeginScrollView(_scroll, false, false, GUILayout.ExpandHeight(true));
            GUILayout.Space(4f);
            GUILayout.Label("Session", _headerStyle);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !(server?.IsRunning ?? false) && !(client?.IsRunning ?? false);
            DrawModeButtons(sessionWrite);
            GUI.enabled = enabled;
            GUILayout.Space(6f);

            GUILayout.Label("Connection", _headerStyle);
            DrawTransportRow(server, client);
            if (_settings.Transport.Value == CoopTransport.Spacewar)
            {
                DrawTextRow("Lobby ID", ref _lobbyIdText, 190f);
                if (server != null && server.SpacewarLobbyId != 0)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Host: " + server.SpacewarLobbyId, _labelStyle);
                    if (GUILayout.Button("Copy ID", _buttonStyle)) GUIUtility.systemCopyBuffer = server.SpacewarLobbyId.ToString();
                    GUILayout.EndHorizontal();
                    if (!server.IsClientConnected && server.SteamSession != null) DrawHostFriends(server.SteamSession);
                }
                string status = _settings.ModeSetting.Value == Mode.CoopHost ? server?.ConnectionStatus : client?.Status;
                if (!string.IsNullOrEmpty(status)) GUILayout.Label(status, _labelStyle);
            }
            else
            {
                DrawTextRow("Host IP", ref _hostIpText, 140f);
                DrawTextRow("TCP Port", ref _hostPortText, 80f);
                DrawTextRow("UDP Port", ref _udpPortText, 80f);
                DrawBoolRow("UDP", _settings.UdpEnabled, sessionWrite);
            }
            DrawBoolRow("Voice", _settings.CoopVoiceChatEnabled, sessionWrite);
            DrawBoolRow("Footsteps", _settings.CoopFootstepSyncEnabled, sessionWrite);
            DrawBoolRow("Auto host", _settings.CoopAutoStartHost, sessionWrite);
            DrawBoolRow("Auto connect", _settings.CoopAutoConnectClient, sessionWrite);
            DrawActionButtons(server, client, sessionWrite);
            GUILayout.Space(6f);

            GUILayout.Label("Player", _headerStyle);
            DrawTextRow("Name", ref _displayNameText, 190f);
            DrawBoolRow("Local player", _settings.CoopUseLocalPlayer, sessionWrite);
            DrawBoolRow("Route clicks", _settings.CoopRouteInteractions, sessionWrite);
            DrawAvatarSourceButtons(sessionWrite);
            DrawTextRow("Avatar ID", ref _avatarIdText, 190f);
            DrawTextRow("Scale", ref _avatarScaleText, 80f);
            DrawTextRow("Y offset", ref _avatarYOffsetText, 80f);
            GUILayout.Space(6f);

            GUILayout.Label("Debug", _headerStyle);
            DrawOverlayRow(overlay, sessionWrite);
            DrawBoolRow("Scene dump", _settings.SceneDiscoveryDump, sessionWrite);
            DrawBoolRow("Dump crawler", _settings.SceneDiscoveryDumpCrawler, sessionWrite);

            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply", _buttonStyle, GUILayout.Height(28f)))
            {
                ApplyTextSettings(sessionWrite);
            }
            if (GUILayout.Button("Reload", _buttonStyle, GUILayout.Height(28f)))
            {
                RefreshTextFromSettings();
                sessionWrite?.Invoke("Co-op menu: reloaded values from config");
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("F11 toggles this panel", _labelStyle);
            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, _rect.width, 24f));
        }

        // The F11 overlay in story scenes uses the existing host connection only.
        // Incoming invites are handled in Multiplayer before entering the story.
        private void DrawHostFriends(SpacewarStream session)
        {
            if (session == null) return;
            if (GUILayout.Button(_showFriends ? "Hide Steam friends" : "Invite Steam friends", _buttonStyle))
            {
                _showFriends = !_showFriends;
                if (_showFriends) { _friendPage = 0; session.RefreshFriends(); }
            }
            if (!_showFriends) return;
            session.PollSocial();
            var previous = _friendSearch;
            DrawTextRow("Search", ref _friendSearch, 200f);
            if (_friendSearch != previous) _friendPage = 0;
            var results = SteamFriend.Filter(session.Friends, _friendSearch);
            int last = Math.Max(0, (results.Length - 1) / 4);
            _friendPage = Mathf.Clamp(_friendPage, 0, last);
            bool enabled = GUI.enabled;
            for (int i = _friendPage * 4; i < Math.Min(results.Length, _friendPage * 4 + 4); i++)
            {
                var friend = results[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(friend.Name, _labelStyle, GUILayout.Width(170f));
                GUILayout.Label(friend.Status, _labelStyle, GUILayout.Width(75f));
                bool sent = session.RecentlyInvited(friend.Id);
                GUI.enabled = enabled && !sent && session.CanInvite;
                if (GUILayout.Button(sent ? "Sent" : "Invite", _smallButtonStyle)) session.Invite(friend.Id);
                GUI.enabled = enabled;
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", _smallButtonStyle)) _friendPage = Math.Max(0, _friendPage - 1);
            GUILayout.Label((_friendPage + 1) + " / " + (last + 1), _labelStyle);
            if (GUILayout.Button(">", _smallButtonStyle)) _friendPage = Math.Min(last, _friendPage + 1);
            if (GUILayout.Button("Refresh", _smallButtonStyle)) session.RefreshFriends();
            GUILayout.EndHorizontal();
            GUILayout.Label(session.SocialMessage ?? (session.LoadingFriends ? "Refreshing…" :
                results.Length == 0 ? "No friends to show" : "Invite a friend to the lobby."), _labelStyle);
        }

        private void DrawModeButtons(Action<string> sessionWrite)
        {
            GUILayout.BeginHorizontal();
            DrawModeButton("Host", Mode.CoopHost, sessionWrite);
            DrawModeButton("Client", Mode.CoopClient, sessionWrite);
            DrawModeButton("Spectator", Mode.Spectator, sessionWrite);
            GUILayout.EndHorizontal();
        }

        private void DrawModeButton(string label, Mode mode, Action<string> sessionWrite)
        {
            var previous = GUI.backgroundColor;
            if (_settings.ModeSetting.Value == mode) GUI.backgroundColor = new Color(1f, 0.35f, 0.16f, 1f);
            if (GUILayout.Button(label, _smallButtonStyle, GUILayout.Height(26f)))
            {
                if (_settings.ModeSetting.Value != mode)
                {
                    _settings.ModeSetting.Value = mode;
                    sessionWrite?.Invoke("Co-op menu: Mode=" + mode);
                }
            }
            GUI.backgroundColor = previous;
        }

        private void DrawAvatarSourceButtons(Action<string> sessionWrite)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Avatar", _labelStyle, GUILayout.Width(86f));
            DrawAvatarSourceButton("Auto", RemotePlayerAvatarSource.Auto, sessionWrite);
            DrawAvatarSourceButton("Model", RemotePlayerAvatarSource.GameModel, sessionWrite);
            DrawAvatarSourceButton("Bundle", RemotePlayerAvatarSource.AssetBundle, sessionWrite);
            DrawAvatarSourceButton("Capsule", RemotePlayerAvatarSource.Capsule, sessionWrite);
            GUILayout.EndHorizontal();
        }

        private void DrawAvatarSourceButton(string label, RemotePlayerAvatarSource source, Action<string> sessionWrite)
        {
            var previous = GUI.backgroundColor;
            if (_settings.CoopRemotePlayerAvatarSource.Value == source) GUI.backgroundColor = new Color(1f, 0.35f, 0.16f, 1f);
            if (GUILayout.Button(label, _smallButtonStyle, GUILayout.Height(24f)))
            {
                if (_settings.CoopRemotePlayerAvatarSource.Value != source)
                {
                    _settings.CoopRemotePlayerAvatarSource.Value = source;
                    sessionWrite?.Invoke("Co-op menu: RemotePlayerAvatarSource=" + source);
                }
            }
            GUI.backgroundColor = previous;
        }

        private void DrawTransportRow(CoopServer server, CoopClient client)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && !(server?.IsRunning ?? false) && !(client?.IsRunning ?? false);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Network", _labelStyle, GUILayout.Width(86f));
            foreach (var transport in new[] { CoopTransport.Lan, CoopTransport.Spacewar })
            {
                string label = (transport == CoopTransport.Lan ? "LAN / IP" : "Spacewar") +
                    (_settings.Transport.Value == transport ? " *" : "");
                if (GUILayout.Button(label, _buttonStyle)) _settings.Transport.Value = transport;
            }
            GUILayout.EndHorizontal();
            GUI.enabled = previous;
        }

        private void DrawSteamworksAppIdRow(Action<string> sessionWrite)
        {
            if (_settings.SteamworksAppIdMode == null) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Steam", _labelStyle, GUILayout.Width(86f));
            DrawSteamworksAppIdButton("LAN/Local", SteamworksAppIdMode.Disabled, sessionWrite);
            DrawSteamworksAppIdButton("Spacewar", SteamworksAppIdMode.SteamworksTestApp, sessionWrite);
            DrawSteamworksAppIdButton("Custom", SteamworksAppIdMode.Custom, sessionWrite);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Space(90f);
            GUILayout.Label("direct/Steam default: Spacewar; local pair uses LAN/Local", _labelStyle, GUILayout.Width(270f));
            GUILayout.EndHorizontal();
        }

        private void DrawSteamworksAppIdButton(string label, SteamworksAppIdMode mode, Action<string> sessionWrite)
        {
            var previous = GUI.backgroundColor;
            if (_settings.SteamworksAppIdMode.Value == mode) GUI.backgroundColor = new Color(1f, 0.35f, 0.16f, 1f);
            if (GUILayout.Button(label, _smallButtonStyle, GUILayout.Height(24f)))
            {
                if (_settings.SteamworksAppIdMode.Value != mode)
                {
                    _settings.SteamworksAppIdMode.Value = mode;
                    sessionWrite?.Invoke("Co-op menu: Steamworks AppIdMode=" + mode + " (restart required)");
                }
            }
            GUI.backgroundColor = previous;
        }

        private void DrawActionButtons(CoopServer server, CoopClient client, Action<string> sessionWrite)
        {
            GUILayout.BeginHorizontal();
            var hostRunning = server != null && server.IsRunning;
            var clientConnected = client != null && client.IsRunning;
            if (GUILayout.Button(hostRunning ? "Stop Host" : "Start Host", _buttonStyle, GUILayout.Height(28f)))
            {
                ApplyTextSettings(sessionWrite);
                if (server != null)
                {
                    if (server.IsRunning) server.Stop();
                    else { client?.Disconnect(); _settings.ModeSetting.Value = Mode.CoopHost; server.Start(); }
                    sessionWrite?.Invoke("Co-op menu: host " + (server.IsRunning ? "started" : "stopped"));
                }
            }
            if (GUILayout.Button(clientConnected ? "Disconnect" : "Connect", _buttonStyle, GUILayout.Height(28f)))
            {
                ApplyTextSettings(sessionWrite);
                if (client != null)
                {
                    if (client.IsRunning) client.Disconnect();
                    else { server?.Stop(); _settings.ModeSetting.Value = Mode.CoopClient; client.Connect(); }
                    sessionWrite?.Invoke("Co-op menu: client " + (client.IsConnected ? "connected" : "connecting"));
                }
            }
            GUILayout.EndHorizontal();
        }

        private void DrawTextRow(string label, ref string value, float width)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle, GUILayout.Width(86f));
            value = GUILayout.TextField(value ?? string.Empty, _fieldStyle, GUILayout.Width(width));
            GUILayout.EndHorizontal();
        }

        private void DrawBoolRow(string label, BepInEx.Configuration.ConfigEntry<bool> entry, Action<string> sessionWrite)
        {
            if (entry == null) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle, GUILayout.Width(86f));
            var next = GUILayout.Toggle(entry.Value, entry.Value ? "on" : "off", _buttonStyle, GUILayout.Width(74f), GUILayout.Height(24f));
            if (next != entry.Value)
            {
                entry.Value = next;
                sessionWrite?.Invoke("Co-op menu: " + entry.Definition.Key + "=" + next);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawOverlayRow(Overlay overlay, Action<string> sessionWrite)
        {
            if (_settings.OverlayEnabled == null) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Overlay", _labelStyle, GUILayout.Width(86f));
            var current = overlay != null ? overlay.IsVisible : _settings.OverlayEnabled.Value;
            var next = GUILayout.Toggle(current, current ? "on" : "off", _buttonStyle, GUILayout.Width(74f), GUILayout.Height(24f));
            if (next != current)
            {
                _settings.OverlayEnabled.Value = next;
                overlay?.SetVisible(next);
                sessionWrite?.Invoke("Co-op menu: OverlayEnabled=" + next);
            }
            GUILayout.EndHorizontal();
        }

        private void ApplyTextSettings(Action<string> sessionWrite)
        {
            if (ulong.TryParse(_lobbyIdText, out var lobbyId)) _settings.SpacewarLobbyId.Value = lobbyId;
            _settings.SpectatorHostIP.Value = (_hostIpText ?? string.Empty).Trim();
            _settings.CoopDisplayName.Value = (_displayNameText ?? string.Empty).Trim();
            _settings.CoopRemotePlayerAvatarId.Value = (_avatarIdText ?? string.Empty).Trim();

            if (int.TryParse(_hostPortText, out var hostPort))
            {
                _settings.HostPort.Value = Mathf.Clamp(hostPort, 1, 65535);
            }

            if (int.TryParse(_udpPortText, out var udpPort))
            {
                _settings.UdpPort.Value = Mathf.Clamp(udpPort, 1, 65535);
            }

            if (float.TryParse(_avatarScaleText, out var avatarScale))
            {
                _settings.CoopRemotePlayerAvatarScale.Value = Mathf.Clamp(avatarScale, 0.05f, 5f);
            }

            if (float.TryParse(_avatarYOffsetText, out var avatarYOffset))
            {
                _settings.CoopRemotePlayerAvatarYOffset.Value = Mathf.Clamp(avatarYOffset, -3f, 3f);
            }

            if (_settings.SteamworksCustomAppId != null &&
                uint.TryParse(_steamworksAppIdText, out var steamworksAppId))
            {
                _settings.SteamworksCustomAppId.Value = steamworksAppId;
            }

            RefreshTextFromSettings();
            sessionWrite?.Invoke("Co-op menu: applied settings");
        }

        private void RefreshTextFromSettings()
        {
            if (_settings == null) return;
            _lobbyIdText = _settings.SpacewarLobbyId.Value.ToString();
            _hostIpText = _settings.SpectatorHostIP != null ? _settings.SpectatorHostIP.Value : "127.0.0.1";
            _hostPortText = _settings.HostPort != null ? _settings.HostPort.Value.ToString() : "27055";
            _udpPortText = _settings.UdpPort != null ? _settings.UdpPort.Value.ToString() : "27056";
            _displayNameText = _settings.CoopDisplayName != null ? _settings.CoopDisplayName.Value : string.Empty;
            _avatarIdText = _settings.CoopRemotePlayerAvatarId != null ? _settings.CoopRemotePlayerAvatarId.Value : "woodbury_scene_auto";
            _avatarScaleText = _settings.CoopRemotePlayerAvatarScale != null ? _settings.CoopRemotePlayerAvatarScale.Value.ToString("0.###") : "1";
            _avatarYOffsetText = _settings.CoopRemotePlayerAvatarYOffset != null ? _settings.CoopRemotePlayerAvatarYOffset.Value.ToString("0.###") : "0";
            _steamworksAppIdText = _settings.SteamworksCustomAppId != null ? _settings.SteamworksCustomAppId.Value.ToString() : "0";
        }

        private static bool IsMainMenu()
        {
            return string.Equals(SceneManager.GetActiveScene().name, "MainMenu", StringComparison.OrdinalIgnoreCase);
        }

        private static void UnlockCursorForMenu()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void EnsureStyles()
        {
            if (_windowStyle != null) return;

            _panelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _panelTexture.SetPixel(0, 0, new Color(0.024f, 0.03f, 0.037f, 0.96f));
            _panelTexture.Apply();

            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                normal = { background = _panelTexture, textColor = new Color(0.95f, 0.95f, 0.9f, 1f) },
                padding = new RectOffset(12, 12, 24, 12),
                border = new RectOffset(8, 8, 20, 8),
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = ModernMenuUI.Accent }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.88f, 0.88f, 0.82f, 1f) },
                richText = false,
                clipping = TextClipping.Clip
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white },
                hover = { textColor = Color.white },
                active = { textColor = Color.white }
            };

            _smallButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 11
            };

            _fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 12,
                normal = { textColor = Color.white },
                focused = { textColor = Color.white }
            };
        }
    }
}
