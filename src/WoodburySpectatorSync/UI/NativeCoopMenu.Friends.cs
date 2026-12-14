using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.UI
{
    internal sealed partial class NativeCoopMenu
    {
        private const int PageSize = 4;
        private sealed class FriendRow
        {
            internal GameObject Root;
            internal Text Name, Presence, Label;
            internal Button Invite;
            internal ulong Id;
        }

        private readonly FriendRow[] _rows = new FriendRow[PageSize];
        private GameObject _friendsPage, _offer;
        private Button _refresh, _previous, _next, _accept, _decline;
        private Text _info, _empty, _pages, _inviter, _rosterTitle;
        private InputField _search;
        private SpacewarStream _standby, _displayed;
        private SteamInvitation _pending;
        private SteamFriend[] _snapshot, _results = Array.Empty<SteamFriend>();
        private string _query, _startFailure;
        private int _page;
        private bool _initialRefresh;

        private void BuildFriends(Transform page)
        {
            var panel = ModernMenuUI.Panel(page,"Steam",.51f,0,.49f,1,ModernMenuUI.Card);
            _friendsPage = panel.gameObject;
            var list = ModernMenuUI.Rect(panel,"Friends",.055f,.06f,.89f,.88f);
            _rosterTitle = ModernMenuUI.Text(list,"STEAM FRIENDS",0,.89f,.66f,.098f,17,ModernMenuUI.Muted);
            _refresh = ModernMenuUI.Button(list,"Refresh",.735f,.89f,.265f,.102f,RefreshFriends);
            _search = ModernMenuUI.Field(list,"Search friends by name or Steam ID",0,.686f,1,"",64);
            var placeholder = ModernMenuUI.Text(_search.transform,"Type to filter…",.035f,.04f,.93f,.92f,18,ModernMenuUI.Muted);
            _search.placeholder = placeholder;
            for (int i = 0; i < PageSize; i++)
            {
                var rect = ModernMenuUI.Rect(list, "Friend row", 0,.556f-i*.12f,1,.117f);
                var row = _rows[i] = new FriendRow { Root = rect.gameObject };
                row.Name = ModernMenuUI.Text(rect,"",0,.08f,.50f,.85f,20);
                row.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
                row.Presence = ModernMenuUI.Text(rect,"",.51f,.08f,.225f,.85f,16);
                row.Presence.alignment = TextAnchor.MiddleRight;
                row.Invite = ModernMenuUI.Button(rect,"Invite",.77f,.1f,.23f,.8f,() => Invite(row.Id));
                row.Label = row.Invite.GetComponentInChildren<Text>();
                ModernMenuUI.Panel(rect,"Rule",0,0,1,.023f,ModernMenuUI.Divider);
            }
            _empty = ModernMenuUI.Text(list,"",0,.29f,1,.3f,20,ModernMenuUI.Muted);
            _empty.alignment = TextAnchor.MiddleCenter;
            _previous = ModernMenuUI.Button(list,"‹",.65f,.077f,.092f,.094f,() => _page--);
            _pages = ModernMenuUI.Text(list,"",.744f,.077f,.16f,.094f,16);
            _pages.alignment = TextAnchor.MiddleCenter;
            _next = ModernMenuUI.Button(list,"›",.908f,.077f,.092f,.094f,() => _page++);
            _info = ModernMenuUI.Text(list,"",0,-.035f,.63f,.21f,17,ModernMenuUI.Muted);

            var banner = ModernMenuUI.Panel(list,"Invitation",0,.662f,1,.215f,ModernMenuUI.ButtonFill);
            _offer = banner.gameObject;
            _inviter = ModernMenuUI.Text(banner,"",.035f,.45f,.93f,.52f,19);
            _accept = ModernMenuUI.Button(banner,"Accept invite",.023f,.057f,.535f,.434f,AcceptInvite,true);
            _decline = ModernMenuUI.Button(banner,"Decline",.58f,.057f,.395f,.434f,() => _standby?.Dismiss(_pending));
            _offer.SetActive(false); _friendsPage.SetActive(false);
        }

        private void AcceptInvite()
        {
            var invite = _pending;
            if (invite == null || _standby?.Invitation != invite || _server.IsRunning || _client.IsRunning) return;
            _lobby.Write(invite.Lobby.ToString());
            Connect(true,invite);
        }

        private void Invite(ulong id)
        {
            // A click must still belong to the stream used to populate this row.
            if (id != 0 && _server.IsRunning && _server.SteamSession == _displayed) _displayed?.Invite(id);
        }

        private void RefreshFriends()
        {
            if (_displayed == null || _displayed.SocialFailed)
            {
                CloseFriends();
                return;
            }
            _displayed.RefreshFriends();
        }

        private void CloseFriends()
        {
            var idle = _standby;
            _standby = _displayed = null; _pending = null; _startFailure = null;
            _snapshot = null; _results = Array.Empty<SteamFriend>(); _page = 0; _initialRefresh = false;
            if (_search != null) _search.text = "";
            if (_offer != null) _offer.SetActive(false);
            if (_tabCoop != null) Caption(_tabCoop, "Multiplayer");
            foreach (var row in _rows) if (row?.Root != null) { row.Name.text = ""; row.Root.SetActive(false); }
            idle?.Dispose();
        }

        private void UpdateFriends(bool steam, bool busy)
        {
            if (!steam)
            {
                if (_standby != null || _displayed != null) CloseFriends();
                return;
            }
            if (busy && _standby != null) CloseFriends();
            if (!busy && _standby == null && _startFailure == null)
            {
                try { _standby = new SpacewarStream(Path.Combine(BepInEx.Paths.PluginPath,"Spacewar"), line => _log?.Invoke(line)); }
                catch (Exception ex) { _startFailure = "Steam unavailable. Check the helper and refresh."; _log?.Invoke(ex.Message); }
            }
            var current = busy ? (_server.IsRunning ? _server.SteamSession : _client.SteamSession) : _standby;
            if (_displayed != current)
            {
                _displayed = current; _snapshot = null; _initialRefresh = false; _page = 0;
            }
            current?.PollSocial();
            bool ready = current != null && current.SocialReady;
            if (ready && !_initialRefresh) _initialRefresh = current.RefreshFriends();
            bool loading = current != null && current.LoadingFriends;
            bool failed = _startFailure != null || (current != null && current.SocialFailed);
            _refresh.interactable = (ready && !loading) || (failed && !busy);
            _pending = ready ? current.Invitation : null;
            _offer.SetActive(_pending != null); _search.transform.parent.gameObject.SetActive(_pending == null);
            if (_pending != null) _inviter.text = "Invitation from " + _pending.Host.Name;
            Caption(_tabCoop, _pending == null ? "Multiplayer" : "Invite received");
            var list = ready ? current.Friends : Array.Empty<SteamFriend>();
            var query = _pending == null ? _search.text : "";
            if (_snapshot != list || _query != query)
            {
                if (_query != query) _page = 0;
                _query = query; _snapshot = list;
                _results = SteamFriend.Filter(list, _query);
            }
            int pages = Math.Max(1, (_results.Length + PageSize - 1) / PageSize);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _previous.interactable = _page > 0;
            _next.interactable = _page < pages - 1;
            _pages.text = (_page+1) + " / " + pages;
            _rosterTitle.text = ready && current.HasList ? "STEAM FRIENDS   /   " + list.Length : "STEAM FRIENDS";
            _empty.text = _results.Length != 0 ? "" : failed ? "Steam unavailable" :
                !ready ? "Connecting to Steam…" : loading ? "Loading friends…" :
                list.Length == 0 ? "No friends to show" : "No matching friends";
            _info.text = _startFailure ?? current?.SocialMessage ?? (loading ? "Refreshing…" :
                !busy ? "Host to invite. Stay here to receive invites." :
                _client.IsRunning ? "Only the host can send invites." :
                _server.IsClientConnected ? "Your partner is connected." :
                current != null && current.CanInvite ? "Invite one friend to your lobby." : "Waiting for Steam…");
            for (int i = 0; i < PageSize; i++)
            {
                int index = _page * PageSize + i;
                var row = _rows[i];
                row.Root.SetActive(index < _results.Length);
                if (index >= _results.Length) { row.Id = 0; continue; }
                var friend = _results[index];
                row.Id = friend.Id; row.Name.text = friend.Name; row.Presence.text = friend.Status;
                row.Presence.color = friend.Presence == 0 ? ModernMenuUI.Muted : new Color(.55f,.81f,.72f);
                bool hosting = _server.IsRunning && current.LobbyId != 0 && !_server.IsClientConnected;
                if (hosting != row.Invite.gameObject.activeSelf)
                {
                    row.Invite.gameObject.SetActive(hosting);
                    Place(row.Name.rectTransform, 0,.08f,hosting ? .50f : .725f,.85f);
                    Place(row.Presence.rectTransform, hosting ? .51f : .74f,.08f,hosting ? .225f : .26f,.85f);
                }
                bool recent = current.RecentlyInvited(friend.Id);
                row.Invite.interactable = !recent && current.CanInvite;
                row.Label.color = recent ? ModernMenuUI.Accent : row.Invite.interactable ? ModernMenuUI.Paper : ModernMenuUI.Muted;
                row.Label.text = recent ? "Sent" : "Invite";
            }
        }
    }
}
