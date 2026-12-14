using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace WoodburySpectatorSync.Net
{
    internal sealed class SteamFriend
    {
        internal readonly ulong Id;
        internal readonly string Name;
        internal readonly byte Presence;
        internal string Status => Presence == 0 ? "Offline" : Presence == 2 ? "Busy" :
            Presence == 3 || Presence == 4 ? "Away" : Presence == 6 ? "Looking to play" : "Online";
        internal SteamFriend(ulong id, string name, byte presence)
        {
            Id = id; Presence = presence;
            // Keep each persona on one line. The UI also renders it as plain text.
            var clean = new string(name.Where(c => !char.IsControl(c) && c != '\u2028' && c != '\u2029').ToArray()).Trim();
            Name = clean.Length == 0 ? "Steam friend" : clean;
        }

        internal static SteamFriend[] Filter(SteamFriend[] source, string search)
        {
            var term = (search ?? "").Trim();
            if (term.Length == 0) return source;
            return source.Where(f => f.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                f.Id.ToString().Contains(term)).ToArray();
        }
    }

    internal sealed class SteamInvitation
    {
        internal readonly ulong Lobby;
        internal readonly SteamFriend Host;
        internal SteamInvitation(ulong lobby, SteamFriend host) { Lobby = lobby; Host = host; }
    }

    internal sealed partial class SpacewarStream
    {
        // Only publish complete immutable snapshots. No Steam name or list goes into logs or game frames.
        private SteamFriend[] _friends = Array.Empty<SteamFriend>();
        private readonly Dictionary<ulong, SteamFriend> _refresh = new Dictionary<ulong, SteamFriend>();
        private SteamInvitation _invitation;
        private uint _friendsRequest, _inviteRequest;
        private long _friendsDeadline, _inviteDeadline, _expires, _cooldown;
        private ulong _invitee;
        private string _socialMessage;
        private bool _hasList;
        private static long Now => Stopwatch.GetTimestamp();
        private static long After(int seconds) => Now + seconds * Stopwatch.Frequency;
        internal SteamFriend[] Friends { get { lock (_gate) return _friends; } }
        internal bool HasList { get { lock (_gate) return _hasList; } }
        internal bool LoadingFriends { get { lock (_gate) return _friendsRequest != 0; } }
        internal bool SocialReady { get { lock (_gate) return _ready && !_closed && _failure == null; } }
        internal bool SocialFailed { get { lock (_gate) return _closed || _failure != null; } }
        internal string SocialMessage { get { lock (_gate) return _failure == null ? _socialMessage : "Steam unavailable. Sign in, then refresh."; } }
        internal SteamInvitation Invitation { get { lock (_gate) return Now < _expires ? _invitation : null; } }
        internal bool CanInvite { get { lock (_gate) return SocialReady && _host && _lobbyId != 0 && _peer == 0 && _inviteRequest == 0; } }
        internal bool RecentlyInvited(ulong id) { lock (_gate) return _invitee == id && Now < _cooldown; }

        internal void Dismiss(SteamInvitation seen)
        {
            lock (_gate) if (_invitation == seen) _invitation = null;
        }

        internal void PollSocial()
        {
            lock (_gate)
            {
                if (!_ready && !_joining && !_closed && _failure == null && Now - _started > 45 * Stopwatch.Frequency)
                    Fail(new IOException("Steam did not initialize."));
                if (_friendsRequest != 0 && Now > _friendsDeadline) SocialFailure(_friendsRequest, "Friends timed out. Refresh to retry.");
                if (_inviteRequest != 0 && Now > _inviteDeadline) SocialFailure(_inviteRequest, "Invite unconfirmed. Retry or share your lobby ID.");
                if (Now >= _expires) _invitation = null;
            }
        }

        internal bool RefreshFriends()
        {
            lock (_gate)
            {
                if (!SocialReady || _friendsRequest != 0) return false;
                _refresh.Clear();
                _friendsDeadline = After(12);
                _friendsRequest = unchecked((uint)Interlocked.Increment(ref _request));
                _socialMessage = null;
                try { Queue(SpacewarOp.Friends, _friendsRequest, Array.Empty<byte>()); return true; }
                catch (IOException ex) { SocialFailure(_friendsRequest, ex.Message); return false; }
            }
        }

        internal bool Invite(ulong id)
        {
            lock (_gate)
            {
                if (!CanInvite || RecentlyInvited(id) || !_friends.Any(f => f.Id == id)) return false;
                _invitee = id; _cooldown = 0; _inviteDeadline = After(10);
                _inviteRequest = unchecked((uint)Interlocked.Increment(ref _request));
                _socialMessage = "Sending invite…";
                try { Queue(SpacewarOp.Invite, _inviteRequest, SpacewarWire.Data(w => w.Write(id))); return true; }
                catch (IOException ex) { SocialFailure(_inviteRequest, ex.Message); return false; }
            }
        }

        // Only optional requests may fail without terminating game traffic.
        private bool SocialFailure(uint request, string reason)
        {
            if (request <= 2) return false;
            if (request == _friendsRequest) { _friendsRequest = 0; _refresh.Clear(); }
            else if (request == _inviteRequest) _inviteRequest = 0;
            else return false;
            _socialMessage = reason;
            return true;
        }

        private bool ReadSocial(SpacewarFrame frame, BinaryReader reader)
        {
            if (!_ready || !frame.Reliable) return false;
            switch (frame.Op)
            {
                case SpacewarOp.Friend:
                    if (_friendsRequest == 0 || frame.Request != _friendsRequest) break;
                    ulong id = reader.ReadUInt64();
                    string name = SpacewarWire.Text(reader);
                    byte presence = reader.ReadByte();
                    if (id != 0 && id != _self && _refresh.Count < 4096 && reader.BaseStream.Position == frame.Data.Length)
                        _refresh[id] = new SteamFriend(id, name, presence);
                    break;
                case SpacewarOp.FriendsEnd:
                    if (_friendsRequest == 0 || frame.Request != _friendsRequest || frame.Data.Length != 0) break;
                    _friends = _refresh.Values.OrderBy(f => f.Presence == 0).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(f => f.Id).ToArray();
                    _refresh.Clear(); _friendsRequest = 0; _hasList = true;
                    break;
                case SpacewarOp.Ack:
                    if (_inviteRequest != 0 && frame.Request == _inviteRequest && frame.Data.Length == 0)
                    {
                        _inviteRequest = 0; _cooldown = After(10);
                        _socialMessage = "Invite sent through Steam.";
                    }
                    break;
                case SpacewarOp.Invitation:
                    if (_joining || frame.Request != 0) break;
                    ulong room = reader.ReadUInt64(), host = reader.ReadUInt64();
                    string sender = SpacewarWire.Text(reader);
                    if (room != 0 && host != 0 && host != _self && reader.BaseStream.Position == frame.Data.Length &&
                        (_invitation == null || _invitation.Lobby != room || Now >= _expires))
                    {
                        _invitation = new SteamInvitation(room, new SteamFriend(host, sender, 1));
                        _expires = After(120);
                    }
                    break;
                default: return false;
            }
            return true;
        }
    }
}
