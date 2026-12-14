using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using BepInEx.Logging;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    public sealed class CoopServer
    {
        private readonly ManualLogSource _logger;
        private readonly Settings _settings;
        private readonly ConcurrentQueue<OutboundFrame> _outgoing = new ConcurrentQueue<OutboundFrame>();
        private readonly ConcurrentQueue<Message> _incoming = new ConcurrentQueue<Message>();
        private readonly object _clientLock = new object();

        private TcpListener _listener;
        private TcpClient _client;
        private Stream _stream;
        private bool _useSpacewar;
        private SpacewarStream _spacewar;
        internal SpacewarStream SteamSession => Volatile.Read(ref _spacewar);
        public string ConnectionStatus { get; private set; } = string.Empty;
        public string LastDisconnectReason { get; private set; } = string.Empty;
        public ulong SpacewarLobbyId => SteamSession?.LobbyId ?? 0;
        private Thread _acceptThread;
        private Thread _sendThread;
        private Thread _receiveThread;
        private volatile bool _running;
        private volatile bool _clientConnected;
        private UdpChannel _udpChannel;
        private long _lastTcpReceiveMs;
        private readonly object _hostTransformLock = new object();
        private PlayerTransformState _lastHostTransform;
        private bool _hasHostTransform;
        private long _lastTransformSentTcpMs;
        private long _lastTransformSentUdpMs;
        private int _transformSendCount;
        private long _hostStateEnqueued;
        private long _hostStateSent;
        private long _lastHostStateSentMs;
        private int _lastHostStateType;
        private int _nextSessionId;
        private volatile ClientSessionInfo _activeClientSession;

        private struct OutboundFrame
        {
            public byte[] Frame;
            public bool IsHostState;
            public MessageType Type;
        }

        private sealed class ClientSessionInfo
        {
            public int SessionId;
            public string RemoteEndpoint = string.Empty;
            public long ConnectedAtMs;
        }

        public CoopServer(ManualLogSource logger, Settings settings)
        {
            _logger = logger;
            _settings = settings;
        }

        public bool IsRunning => _running;
        public bool IsClientConnected => _clientConnected;
        public bool HasUdp => _udpChannel != null && _udpChannel.HasRemoteEndpoint;
        public long LastTcpReceiveMs => Interlocked.Read(ref _lastTcpReceiveMs);
        public long UdpLastReceiveMs => _udpChannel != null ? _udpChannel.LastReceiveUnixMs : 0;
        public long LastTransformSentTcpMs => Interlocked.Read(ref _lastTransformSentTcpMs);
        public long LastTransformSentUdpMs => Interlocked.Read(ref _lastTransformSentUdpMs);
        public int TransformSendCount => Interlocked.CompareExchange(ref _transformSendCount, 0, 0);
        public long HostStateEnqueued => Interlocked.Read(ref _hostStateEnqueued);
        public long HostStateSent => Interlocked.Read(ref _hostStateSent);
        public long LastHostStateSentMs => Interlocked.Read(ref _lastHostStateSentMs);
        public MessageType LastHostStateType => (MessageType)Interlocked.CompareExchange(ref _lastHostStateType, 0, 0);
        public int ActiveSessionId => _activeClientSession?.SessionId ?? 0;

        public void UpdateHostTransform(PlayerTransformState state)
        {
            lock (_hostTransformLock)
            {
                _lastHostTransform = state;
                _hasHostTransform = true;
            }
        }

        public void PublishHostTransform(PlayerTransformState state)
        {
            UpdateHostTransform(state);
        }

        private void ReportSteam(string text) { ConnectionStatus = text; _logger.LogInfo(text); }

        public void Start() => Start(null);

        internal void Start(SpacewarStream standby)
        {
            if (_running) return;
            JoinWorker(_acceptThread); JoinWorker(_sendThread); JoinWorker(_receiveThread);
            LastDisconnectReason = string.Empty;
            ConnectionStatus = string.Empty;

            if (standby != null)
            {
                if (_settings.Transport.Value != CoopTransport.Spacewar) throw new InvalidOperationException("Select Spacewar first.");
                standby.StartSession(true, 0, ReportSteam);
                _spacewar = standby;
            }
            _running = true;
            _clientConnected = false;
            var bindIp = ParseBindIp(_settings.HostBindIP.Value);
            _useSpacewar = _settings.Transport.Value == CoopTransport.Spacewar;
            if (!_useSpacewar)
            {
                _listener = new TcpListener(bindIp, _settings.HostPort.Value);
                try { _listener.Start(); } catch { _running = false; throw; }
            }

            if (!_useSpacewar && _settings.UdpEnabled.Value)
            {
                try
                {
                    _udpChannel = new UdpChannel(_logger, _settings.UdpPort.Value, bindIp);
                }
                catch (Exception ex)
                {
                    _udpChannel = null;
                    _logger.LogWarning("Co-op UDP disabled: " + ex.Message);
                }
            }

            _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "WSS-CoopAccept" };
            _sendThread = new Thread(SendLoop) { IsBackground = true, Name = "WSS-CoopSend" };
            _acceptThread.Start();
            _sendThread.Start();

            _logger.LogInfo("Co-op host server started bind=" + bindIp +
                " tcpPort=" + _settings.HostPort.Value +
                " udp=" + (_udpChannel != null ? _settings.UdpPort.Value.ToString() : "disabled"));
        }

        public void Stop()
        {
            if (!_running) return;

            _running = false;
            try { _listener?.Stop(); } catch { }
            try { _spacewar?.Dispose(); } catch { }
            _udpChannel?.Stop();
            _udpChannel = null;
            DisconnectClient();
            JoinWorker(_acceptThread); JoinWorker(_sendThread); JoinWorker(_receiveThread);
            ConnectionStatus = "Stopped";
            _logger.LogInfo("Co-op host server stopped");
        }

        public void Enqueue(Message message)
        {
            if (message == null) return;
            if (message.Type == MessageType.PlayerTransform)
            {
                PublishHostTransform(((PlayerTransformMessage)message).State);
                return;
            }
            var payload = BuildPayload(message);
            if (payload == null) return;
            var isHostState = IsHostStateType(message.Type);
            if (isHostState)
            {
                Interlocked.Increment(ref _hostStateEnqueued);
            }
            _outgoing.Enqueue(new OutboundFrame
            {
                Frame = Protocol.BuildFrame(payload),
                IsHostState = isHostState,
                Type = message.Type
            });
        }

        public bool TryDequeueIncoming(int sessionId, out Message message)
        {
            // Never consume the next session's Hello on a frame still processing the old peer.
            lock (_clientLock)
            {
                if (_clientConnected && sessionId != 0 && sessionId == ActiveSessionId)
                    return TryDequeueIncoming(out message);
                message = null;
                return false;
            }
        }

        public bool TryDequeueIncoming(out Message message)
        {
            if (_incoming.TryDequeue(out message))
            {
                return true;
            }

            return TryDequeueUdp(out message);
        }

        public void SendUdp(Message message)
        {
            if (_udpChannel == null || !_udpChannel.HasRemoteEndpoint) return;
            if (message == null) return;
            var payload = BuildPayload(message);
            if (payload == null) return;
            _udpChannel.Send(payload);
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    if (_clientConnected)
                    {
                        Thread.Sleep(100);
                        continue;
                    }

                    TcpClient client = null;
                    Stream connection;
                    if (_useSpacewar)
                    {
                        var steam = _spacewar ?? new SpacewarStream(Path.Combine(BepInEx.Paths.PluginPath, "Spacewar"), true, 0,
                            ReportSteam, line => _logger.LogInfo(line));
                        Volatile.Write(ref _spacewar, steam);
                        try { steam.WaitForPeer(() => _running); }
                        catch
                        {
                            Interlocked.CompareExchange(ref _spacewar, null, steam);
                            steam.Dispose();
                            throw;
                        }
                        connection = steam;
                    }
                    else
                    {
                        client = _listener.AcceptTcpClient();
                        client.NoDelay = true;
                        connection = client.GetStream();
                    }
                    if (!_running) { connection.Dispose(); client?.Close(); return; }

                    lock (_clientLock)
                    {
                        _client = client;
                        _stream = connection;
                        _activeClientSession = new ClientSessionInfo
                        {
                            SessionId = Interlocked.Increment(ref _nextSessionId),
                            RemoteEndpoint = client != null && client.Client != null && client.Client.RemoteEndPoint != null
                                ? client.Client.RemoteEndPoint.ToString()
                                : "Spacewar lobby " + SpacewarLobbyId,
                            ConnectedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                        };
                        _clientConnected = true;
                    }

                    if (_udpChannel != null)
                    {
                        _udpChannel.ClearRemote();
                        _outgoing.Enqueue(new OutboundFrame
                        {
                            Frame = Protocol.BuildFrame(Protocol.BuildUdpInfo(_settings.UdpPort.Value)),
                            IsHostState = false,
                            Type = MessageType.UdpInfo
                        });
                    }

                    _receiveThread = new Thread(() => ReceiveLoop(connection)) { IsBackground = true, Name = "WSS-CoopReceive" };
                    _receiveThread.Start();

                    _logger.LogInfo("Co-op client connected session=" +
                        (_activeClientSession?.SessionId ?? 0) +
                        " remote=" + (_activeClientSession?.RemoteEndpoint ?? string.Empty));
                }
                catch (SocketException)
                {
                    if (_running) Thread.Sleep(100);
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (!_running) return;
                    LastDisconnectReason = "Connection failed: " + ex.Message;
                    ConnectionStatus = LastDisconnectReason;
                    _logger.LogWarning("Co-op accept loop error: " + ex.Message);
                    if (_useSpacewar) { _running = false; return; }
                    Thread.Sleep(200);
                }
            }
        }

        private static void JoinWorker(Thread thread)
        {
            if (thread != null && thread != Thread.CurrentThread && thread.IsAlive) thread.Join(1000);
        }

        private void SendLoop()
        {
            while (_running)
            {
                Stream connection;
                lock (_clientLock) connection = _stream;
                try
                {
                    if (!_clientConnected || connection == null)
                    {
                        Thread.Sleep(50);
                        continue;
                    }

                    var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    MaybeSendHostTransform(nowMs, connection);

                    while (_outgoing.TryDequeue(out var outbound))
                    {
                        SendFrame(outbound.Frame, connection);
                        if (outbound.IsHostState)
                        {
                            Interlocked.Increment(ref _hostStateSent);
                            Interlocked.Exchange(ref _lastHostStateSentMs, nowMs);
                            Interlocked.Exchange(ref _lastHostStateType, (int)outbound.Type);
                        }
                    }

                    Thread.Sleep(1);
                }
                catch (Exception ex)
                {
                    if (_running && !IsExpectedDisconnectException(ex))
                    {
                        _logger.LogWarning("Co-op send loop error: " + ex.Message);
                    }
                    if (connection != null) DisconnectClient(connection, "Send failed: " + ex.Message);
                    Thread.Sleep(200);
                }
            }
        }

        private void MaybeSendHostTransform(long nowMs, Stream connection)
        {
            if (!_hasHostTransform) return;

            var intervalMs = (int)Math.Max(1, 1000.0 / Math.Max(1, _settings.SendHz.Value));
            if (nowMs - Interlocked.Read(ref _lastTransformSentTcpMs) < intervalMs) return;

            PlayerTransformState state;
            lock (_hostTransformLock)
            {
                if (!_hasHostTransform) return;
                state = _lastHostTransform;
            }

            var payload = Protocol.BuildPlayerTransform(state);
            if (payload == null) return;

            if (_settings.UdpEnabled.Value && _udpChannel != null && _udpChannel.HasRemoteEndpoint)
            {
                _udpChannel.Send(payload);
                Interlocked.Exchange(ref _lastTransformSentUdpMs, nowMs);
            }

            var frame = Protocol.BuildFrame(payload);
            SendFrame(frame, connection);
            Interlocked.Exchange(ref _lastTransformSentTcpMs, nowMs);
            Interlocked.Increment(ref _transformSendCount);
        }

        private void ReceiveLoop(Stream stream)
        {
            string reason = "Peer closed the connection.";
            try
            {
                var lengthBuffer = new byte[4];
                while (_running && _clientConnected)
                {
                    lock (_clientLock) { if (!ReferenceEquals(stream, _stream)) return; }

                    var readResult = TcpFraming.TryReadFrame(stream, lengthBuffer, out var payload);
                    if (readResult == FrameReadResult.Disconnected) break;
                    if (readResult == FrameReadResult.PayloadTooLarge)
                    {
                        _logger.LogWarning("Co-op protocol error code=PayloadTooLarge detail=tcp-frame");
                        reason = "Peer sent a frame larger than the protocol limit.";
                        break;
                    }
                    if (readResult == FrameReadResult.BadFrame)
                    {
                        _logger.LogWarning("Co-op receive bad frame length");
                        reason = "Peer sent an invalid frame length. Install the same complete mod package on both PCs.";
                        break;
                    }

                    if (Protocol.TryParsePayload(payload, out var message, out var errorCode, out var error))
                    {
                        Interlocked.Exchange(ref _lastTcpReceiveMs, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                        lock (_clientLock) { if (ReferenceEquals(stream, _stream)) _incoming.Enqueue(message); }
                    }
                    else
                    {
                        _logger.LogWarning("Co-op protocol error code=" + errorCode + " detail=" + error);
                        if (IsFatalProtocolError(errorCode))
                        {
                            _logger.LogWarning("Co-op host disconnecting client on fatal protocol error code=" + errorCode);
                            reason = "Protocol error " + errorCode + ": " + error;
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reason = "Receive failed: " + ex.Message;
                if (_running && !IsExpectedDisconnectException(ex))
                {
                    _logger.LogWarning("Co-op receive loop error: " + ex.Message);
                }
            }
            finally
            {
                DisconnectClient(stream, reason);
            }
        }

        private void SendFrame(byte[] frame, Stream connection)
        {
            if (frame == null || frame.Length == 0) return;

            lock (_clientLock)
            {
                if (connection == null || !ReferenceEquals(connection, _stream)) throw new IOException("Co-op session changed before send.");
                connection.Write(frame, 0, frame.Length);
            }
        }

        private void DisconnectClient(Stream expected = null, string reason = null)
        {
            ClientSessionInfo disconnectedSession;
            lock (_clientLock)
            {
                // A late receiver/send failure belongs to its original stream. It must
                // never close a replacement session accepted by the other worker.
                if (expected != null && !ReferenceEquals(expected, _stream)) return;
                disconnectedSession = _activeClientSession;
                try { _stream?.Close(); } catch { }
                try { _client?.Close(); } catch { }
                _stream = null;
                _spacewar = null;
                _client = null;
                _clientConnected = false;
                _activeClientSession = null;
                while (_outgoing.TryDequeue(out _)) { }
                while (_incoming.TryDequeue(out _)) { }
                lock (_hostTransformLock) _hasHostTransform = false;
                if (_running && reason != null)
                {
                    LastDisconnectReason = reason;
                    ConnectionStatus = reason;
                    if (_useSpacewar) _running = false;
                }
            }

            if (disconnectedSession != null)
            {
                _logger.LogInfo("Co-op client disconnected session=" +
                    disconnectedSession.SessionId + " remote=" + disconnectedSession.RemoteEndpoint + " reason=" + (reason ?? "host-stopped"));
            }

            Interlocked.Exchange(ref _lastTcpReceiveMs, 0);
            Interlocked.Exchange(ref _lastTransformSentTcpMs, 0);
            Interlocked.Exchange(ref _lastTransformSentUdpMs, 0);
            Interlocked.Exchange(ref _transformSendCount, 0);
            Interlocked.Exchange(ref _hostStateEnqueued, 0);
            Interlocked.Exchange(ref _hostStateSent, 0);
            Interlocked.Exchange(ref _lastHostStateSentMs, 0);
            Interlocked.Exchange(ref _lastHostStateType, 0);
        }

        private bool TryDequeueUdp(out Message message)
        {
            message = null;
            if (_udpChannel == null) return false;

            while (_udpChannel.TryDequeue(out message))
            {
                if (message is PingMessage || message is PongMessage || message is UdpInfoMessage)
                {
                    continue;
                }

                return true;
            }

            message = null;
            return false;
        }

        public bool TryGetHostTransform(out PlayerTransformState state)
        {
            lock (_hostTransformLock)
            {
                state = _lastHostTransform;
                return _hasHostTransform;
            }
        }

        private static IPAddress ParseBindIp(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return IPAddress.Any;
            if (IPAddress.TryParse(ip, out var address)) return address;
            return IPAddress.Any;
        }

        private static bool IsHostStateType(MessageType type)
        {
            switch (type)
            {
                case MessageType.SceneChange:
                case MessageType.SceneReady:
                case MessageType.DoorState:
                case MessageType.HoldableState:
                case MessageType.StoryFlag:
                case MessageType.AiTransform:
                case MessageType.NpcBrainState:
                case MessageType.DialogueLine:
                case MessageType.DialogueStart:
                case MessageType.DialogueAdvance:
                case MessageType.DialogueChoice:
                case MessageType.DialogueEnd:
                case MessageType.UiMirrorState:
                case MessageType.CameraRigState:
                case MessageType.PathVehicleState:
                case MessageType.SceneEventState:
                case MessageType.PlayerInput:
                case MessageType.HelloAck:
                case MessageType.SnapshotBegin:
                case MessageType.SnapshotEnd:
                    return true;
                default:
                    return false;
            }
        }

        private static byte[] BuildPayload(Message message)
        {
            switch (message.Type)
            {
                case MessageType.CharacterAppearance: return Protocol.BuildCharacterAppearance((CharacterAppearanceMessage)message);
                case MessageType.SceneChange:
                {
                    var msg = (SceneChangeMessage)message;
                    return Protocol.BuildSceneChange(msg.SceneName, msg.BuildIndex, msg.StartSequence, msg.FromMenu, msg.SessionId, msg.Generation);
                }
                case MessageType.PlayerTransform:
                    return Protocol.BuildPlayerTransform(((PlayerTransformMessage)message).State);
                case MessageType.InteractRequest:
                {
                    var msg = (InteractRequestMessage)message;
                    return Protocol.BuildInteractRequest(msg);
                }
                case MessageType.DoorState:
                    return Protocol.BuildDoorState(((DoorStateMessage)message).State);
                case MessageType.HoldableState:
                    return Protocol.BuildHoldableState(((HoldableStateMessage)message).State);
                case MessageType.StoryFlag:
                {
                    var msg = (StoryFlagMessage)message;
                    return Protocol.BuildStoryFlag(msg.Key, msg.Value);
                }
                case MessageType.AiTransform:
                    return Protocol.BuildAiTransform(((AiTransformMessage)message).State);
                case MessageType.NpcBrainState:
                    return Protocol.BuildNpcBrainState(((NpcBrainStateMessage)message).State);
                case MessageType.SceneActionIntent:
                    return Protocol.BuildSceneActionIntent(((SceneActionIntentMessage)message).State);
                case MessageType.UiMirrorState:
                    return Protocol.BuildUiMirrorState(((UiMirrorStateMessage)message).State);
                case MessageType.CameraRigState:
                    return Protocol.BuildCameraRigState(((CameraRigStateMessage)message).State);
                case MessageType.PathVehicleState:
                    return Protocol.BuildPathVehicleState(((PathVehicleStateMessage)message).State);
                case MessageType.SceneEventState:
                    return Protocol.BuildSceneEventState(((SceneEventStateMessage)message).State);
                case MessageType.VoiceFrame:
                    return Protocol.BuildVoiceFrame(((VoiceFrameMessage)message).State);
                case MessageType.UdpInfo:
                    return Protocol.BuildUdpInfo(((UdpInfoMessage)message).Port);
                case MessageType.SceneReady:
                {
                    var msg = (SceneReadyMessage)message;
                    return Protocol.BuildSceneReady(msg.SceneName, msg.SessionId, msg.Generation, msg.ReadyStatus, msg.Reason);
                }
                case MessageType.HelloAck:
                {
                    var msg = (HelloAckMessage)message;
                    return Protocol.BuildHelloAck(msg.ProtocolVersion, msg.PluginVersion, msg.SessionId, msg.Accepted, msg.Reason, msg.DisplayName);
                }
                case MessageType.SnapshotBegin:
                {
                    var msg = (SnapshotBeginMessage)message;
                    return Protocol.BuildSnapshotBegin(
                        msg.SessionId,
                        msg.Generation,
                        msg.SceneName,
                        msg.StoryCount,
                        msg.DoorCount,
                        msg.HoldableCount,
                        msg.AiCount,
                        msg.DialogueCount,
                        msg.PlayerCount,
                        msg.CustomCount);
                }
                case MessageType.SnapshotEnd:
                {
                    var msg = (SnapshotEndMessage)message;
                    return Protocol.BuildSnapshotEnd(
                        msg.SessionId,
                        msg.Generation,
                        msg.SceneName,
                        msg.StoryCount,
                        msg.DoorCount,
                        msg.HoldableCount,
                        msg.AiCount,
                        msg.DialogueCount,
                        msg.PlayerCount,
                        msg.CustomCount);
                }
                case MessageType.DialogueLine:
                {
                    var msg = (DialogueLineMessage)message;
                    return Protocol.BuildDialogueLine(msg.Speaker, msg.Text, msg.Duration, msg.Kind);
                }
                case MessageType.DialogueStart:
                {
                    var msg = (DialogueStartMessage)message;
                    return Protocol.BuildDialogueStart(msg.ConversationId, msg.EntryId);
                }
                case MessageType.DialogueAdvance:
                {
                    var msg = (DialogueAdvanceMessage)message;
                    return Protocol.BuildDialogueAdvance(msg.ConversationId, msg.EntryId);
                }
                case MessageType.DialogueChoice:
                {
                    var msg = (DialogueChoiceMessage)message;
                    return Protocol.BuildDialogueChoice(msg.ConversationId, msg.EntryId, msg.ChoiceIndex);
                }
                case MessageType.DialogueEnd:
                {
                    var msg = (DialogueEndMessage)message;
                    return Protocol.BuildDialogueEnd(msg.ConversationId);
                }
                case MessageType.PlayerInput:
                    return Protocol.BuildPlayerInput(((PlayerInputMessage)message).State);
                case MessageType.Ping:
                    return Protocol.BuildPing();
                case MessageType.Pong:
                {
                    var pong = (PongMessage)message;
                    return pong.HasTransform ? Protocol.BuildPong(pong.Transform) : Protocol.BuildPong();
                }
                default:
                    return null;
            }
        }

        private static bool IsExpectedDisconnectException(Exception ex)
        {
            if (ex == null) return false;
            if (ex is ObjectDisposedException) return true;
            if (ex is IOException ioEx)
            {
                return IsExpectedDisconnectException(ioEx.InnerException);
            }
            if (ex is SocketException socketEx)
            {
                switch (socketEx.SocketErrorCode)
                {
                    case SocketError.OperationAborted:
                    case SocketError.ConnectionReset:
                    case SocketError.ConnectionAborted:
                    case SocketError.Shutdown:
                    case SocketError.NotConnected:
                    case SocketError.Interrupted:
                    case SocketError.TimedOut:
                    case SocketError.NetworkDown:
                    case SocketError.NetworkReset:
                    case SocketError.NetworkUnreachable:
                        return true;
                }
            }

            var message = ex.Message ?? string.Empty;
            return message.IndexOf("WSACancelBlockingCall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("forcibly closed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("transport connection", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsFatalProtocolError(ProtocolParseErrorCode errorCode)
        {
            return errorCode == ProtocolParseErrorCode.BadMagic ||
                   errorCode == ProtocolParseErrorCode.UnsupportedVersion ||
                   errorCode == ProtocolParseErrorCode.UnknownMessageType ||
                   errorCode == ProtocolParseErrorCode.PayloadTooLarge;
        }
    }
}
