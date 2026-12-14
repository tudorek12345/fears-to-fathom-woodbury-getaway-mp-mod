using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace WoodburySpectatorSync.Net
{
    public enum MessageType : ushort
    {
        CameraState = 1,
        SceneChange = 2,
        ProgressMarker = 3,
        Ping = 4,
        Pong = 5,
        PlayerTransform = 6,
        InteractRequest = 7,
        DoorState = 8,
        HoldableState = 9,
        StoryFlag = 10,
        AiTransform = 11,
        PlayerInput = 12,
        UdpInfo = 13,
        SceneReady = 14,
        DialogueLine = 15,
        DialogueStart = 16,
        DialogueAdvance = 17,
        DialogueChoice = 18,
        DialogueEnd = 19,
        Hello = 20,
        HelloAck = 21,
        SnapshotBegin = 22,
        SnapshotEnd = 23,
        SnapshotAck = 24,
        NpcBrainState = 25,
        SceneActionIntent = 26,
        UiMirrorState = 27,
        CameraRigState = 28,
        PathVehicleState = 29,
        SceneEventState = 30,
        VoiceFrame = 31,
        CharacterAppearance = 32
    }

    public enum ProtocolParseErrorCode
    {
        None = 0,
        BadMagic = 1,
        UnsupportedVersion = 2,
        UnknownMessageType = 3,
        MalformedPayload = 4,
        PayloadTooLarge = 5
    }

    public enum SceneReadyStatus : byte
    {
        Unknown = 0,
        ReadyFull = 1,
        ReadyPartial = 2
    }

    public abstract class Message
    {
        public MessageType Type;
    }

    public sealed class CameraStateMessage : Message
    {
        public CameraState State;

        public CameraStateMessage(CameraState state)
        {
            Type = MessageType.CameraState;
            State = state;
        }
    }

    public sealed class SceneChangeMessage : Message
    {
        public int SessionId;
        public int Generation;
        public string SceneName;
        public int BuildIndex;
        public int StartSequence;
        public int FromMenu;

        public SceneChangeMessage(string sceneName, int buildIndex = -1, int startSequence = -1, int fromMenu = -1, int sessionId = 0, int generation = 0)
        {
            Type = MessageType.SceneChange;
            SessionId = sessionId;
            Generation = generation;
            SceneName = sceneName ?? string.Empty;
            BuildIndex = buildIndex;
            StartSequence = startSequence;
            FromMenu = fromMenu;
        }
    }

    public sealed class SceneReadyMessage : Message
    {
        public int SessionId;
        public int Generation;
        public SceneReadyStatus ReadyStatus;
        public string Reason;
        public string SceneName;

        public SceneReadyMessage(string sceneName, int sessionId = 0, int generation = 0, SceneReadyStatus readyStatus = SceneReadyStatus.ReadyFull, string reason = "")
        {
            Type = MessageType.SceneReady;
            SessionId = sessionId;
            Generation = generation;
            ReadyStatus = readyStatus;
            Reason = reason ?? string.Empty;
            SceneName = sceneName ?? string.Empty;
        }
    }

    public sealed class ProgressMarkerMessage : Message
    {
        public string Marker;

        public ProgressMarkerMessage(string marker)
        {
            Type = MessageType.ProgressMarker;
            Marker = marker ?? string.Empty;
        }
    }

    public sealed class PingMessage : Message
    {
        public PingMessage()
        {
            Type = MessageType.Ping;
        }
    }

    public sealed class PongMessage : Message
    {
        public bool HasTransform;
        public PlayerTransformState Transform;

        public PongMessage()
        {
            Type = MessageType.Pong;
        }

        public PongMessage(PlayerTransformState transform)
        {
            Type = MessageType.Pong;
            HasTransform = true;
            Transform = transform;
        }
    }

    public sealed class PlayerTransformMessage : Message
    {
        public PlayerTransformState State;

        public PlayerTransformMessage(PlayerTransformState state)
        {
            Type = MessageType.PlayerTransform;
            State = state;
        }
    }

    public sealed class InteractRequestMessage : Message
    {
        public byte PlayerId;
        public string TargetPath;
        public byte ActionType;
        public readonly int SessionId, Generation;

        public InteractRequestMessage(byte playerId, string targetPath, byte actionType, int sessionId, int generation)
        {
            Type = MessageType.InteractRequest;
            PlayerId = playerId;
            TargetPath = targetPath ?? string.Empty;
            ActionType = actionType;
            SessionId = sessionId;
            Generation = generation;
        }

        public bool Matches(int sessionId, int generation) => PlayerId == 1 && ActionType == 0 &&
            sessionId > 0 && generation > 0 && SessionId == sessionId && Generation == generation &&
            TargetPath.Length > 0 && TargetPath.Length <= 2048;
    }

    public sealed class DoorStateMessage : Message
    {
        public DoorState State;

        public DoorStateMessage(DoorState state)
        {
            Type = MessageType.DoorState;
            State = state;
        }
    }

    public sealed class HoldableStateMessage : Message
    {
        public HoldableState State;

        public HoldableStateMessage(HoldableState state)
        {
            Type = MessageType.HoldableState;
            State = state;
        }
    }

    public sealed class StoryFlagMessage : Message
    {
        public string Key;
        public int Value;

        public StoryFlagMessage(string key, int value)
        {
            Type = MessageType.StoryFlag;
            Key = key ?? string.Empty;
            Value = value;
        }
    }

    public sealed class AiTransformMessage : Message
    {
        public AiTransformState State;

        public AiTransformMessage(AiTransformState state)
        {
            Type = MessageType.AiTransform;
            State = state;
        }
    }

    public sealed class PlayerInputMessage : Message
    {
        public PlayerInputState State;

        public PlayerInputMessage(PlayerInputState state)
        {
            Type = MessageType.PlayerInput;
            State = state;
        }
    }

    public sealed class UdpInfoMessage : Message
    {
        public int Port;

        public UdpInfoMessage(int port)
        {
            Type = MessageType.UdpInfo;
            Port = port;
        }
    }

    public sealed class DialogueLineMessage : Message
    {
        public string Speaker;
        public string Text;
        public float Duration;
        public byte Kind;

        public DialogueLineMessage(string speaker, string text, float duration, byte kind)
        {
            Type = MessageType.DialogueLine;
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
            Duration = duration;
            Kind = kind;
        }
    }

    public sealed class DialogueStartMessage : Message
    {
        public int ConversationId;
        public int EntryId;

        public DialogueStartMessage(int conversationId, int entryId)
        {
            Type = MessageType.DialogueStart;
            ConversationId = conversationId;
            EntryId = entryId;
        }
    }

    public sealed class DialogueAdvanceMessage : Message
    {
        public int ConversationId;
        public int EntryId;

        public DialogueAdvanceMessage(int conversationId, int entryId)
        {
            Type = MessageType.DialogueAdvance;
            ConversationId = conversationId;
            EntryId = entryId;
        }
    }

    public sealed class DialogueChoiceMessage : Message
    {
        public int ConversationId;
        public int EntryId;
        public int ChoiceIndex;

        public DialogueChoiceMessage(int conversationId, int entryId, int choiceIndex)
        {
            Type = MessageType.DialogueChoice;
            ConversationId = conversationId;
            EntryId = entryId;
            ChoiceIndex = choiceIndex;
        }
    }

    public sealed class DialogueEndMessage : Message
    {
        public int ConversationId;

        public DialogueEndMessage(int conversationId)
        {
            Type = MessageType.DialogueEnd;
            ConversationId = conversationId;
        }
    }

    public sealed class HelloMessage : Message
    {
        public ushort ProtocolVersion;
        public string PluginVersion;
        public long ClientNonce;
        public string DisplayName;

        public HelloMessage(ushort protocolVersion, string pluginVersion, long clientNonce, string displayName = "")
        {
            Type = MessageType.Hello;
            ProtocolVersion = protocolVersion;
            PluginVersion = pluginVersion ?? string.Empty;
            ClientNonce = clientNonce;
            DisplayName = displayName ?? string.Empty;
        }
    }

    public sealed class NpcBrainStateMessage : Message
    {
        public NpcBrainState State;

        public NpcBrainStateMessage(NpcBrainState state)
        {
            Type = MessageType.NpcBrainState;
            State = state;
        }
    }

    public sealed class SceneActionIntentMessage : Message
    {
        public SceneActionIntent State;

        public SceneActionIntentMessage(SceneActionIntent state)
        {
            Type = MessageType.SceneActionIntent;
            State = state;
        }
    }

    public sealed class UiMirrorStateMessage : Message
    {
        public UiMirrorState State;

        public UiMirrorStateMessage(UiMirrorState state)
        {
            Type = MessageType.UiMirrorState;
            State = state;
        }
    }

    public sealed class CameraRigStateMessage : Message
    {
        public CameraRigState State;

        public CameraRigStateMessage(CameraRigState state)
        {
            Type = MessageType.CameraRigState;
            State = state;
        }
    }

    public sealed class PathVehicleStateMessage : Message
    {
        public PathVehicleState State;

        public PathVehicleStateMessage(PathVehicleState state)
        {
            Type = MessageType.PathVehicleState;
            State = state;
        }
    }

    public sealed class SceneEventStateMessage : Message
    {
        public SceneEventState State;

        public SceneEventStateMessage(SceneEventState state)
        {
            Type = MessageType.SceneEventState;
            State = state;
        }
    }

    public sealed class VoiceFrameMessage : Message
    {
        public VoiceFrameState State;

        public VoiceFrameMessage(VoiceFrameState state)
        {
            Type = MessageType.VoiceFrame;
            State = state;
        }
    }

    public sealed class HelloAckMessage : Message
    {
        public ushort ProtocolVersion;
        public string PluginVersion;
        public int SessionId;
        public bool Accepted;
        public string Reason;
        public string DisplayName;

        public bool Accept { get { return Accepted; } }

        public HelloAckMessage(ushort protocolVersion, string pluginVersion, int sessionId, bool accepted, string reason, string displayName = "")
        {
            Type = MessageType.HelloAck;
            ProtocolVersion = protocolVersion;
            PluginVersion = pluginVersion ?? string.Empty;
            SessionId = sessionId;
            Accepted = accepted;
            Reason = reason ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
        }
    }

    public sealed class SnapshotBeginMessage : Message
    {
        public int SessionId;
        public int Generation;
        public string SceneName;
        public int StoryCount;
        public int DoorCount;
        public int HoldableCount;
        public int AiCount;
        public int DialogueCount;
        public int PlayerCount;
        public int CustomCount;
        public int ExpectedItemCount
        {
            get { return StoryCount + DoorCount + HoldableCount + AiCount + DialogueCount + PlayerCount + CustomCount; }
        }

        public SnapshotBeginMessage(int sessionId, int generation, string sceneName, int storyCount, int doorCount, int holdableCount, int aiCount, int dialogueCount, int playerCount, int customCount)
        {
            Type = MessageType.SnapshotBegin;
            SessionId = sessionId;
            Generation = generation;
            SceneName = sceneName ?? string.Empty;
            StoryCount = storyCount;
            DoorCount = doorCount;
            HoldableCount = holdableCount;
            AiCount = aiCount;
            DialogueCount = dialogueCount;
            PlayerCount = playerCount;
            CustomCount = customCount;
        }
    }

    public sealed class SnapshotEndMessage : Message
    {
        public int SessionId;
        public int Generation;
        public string SceneName;
        public int StoryCount;
        public int DoorCount;
        public int HoldableCount;
        public int AiCount;
        public int DialogueCount;
        public int PlayerCount;
        public int CustomCount;
        public int SentItemCount
        {
            get { return StoryCount + DoorCount + HoldableCount + AiCount + DialogueCount + PlayerCount + CustomCount; }
        }

        public SnapshotEndMessage(int sessionId, int generation, string sceneName, int storyCount, int doorCount, int holdableCount, int aiCount, int dialogueCount, int playerCount, int customCount)
        {
            Type = MessageType.SnapshotEnd;
            SessionId = sessionId;
            Generation = generation;
            SceneName = sceneName ?? string.Empty;
            StoryCount = storyCount;
            DoorCount = doorCount;
            HoldableCount = holdableCount;
            AiCount = aiCount;
            DialogueCount = dialogueCount;
            PlayerCount = playerCount;
            CustomCount = customCount;
        }
    }

    public sealed class SnapshotAckMessage : Message
    {
        public int SessionId;
        public int Generation;
        public string SceneName;
        public int AppliedStoryCount;
        public int AppliedDoorCount;
        public int AppliedHoldableCount;
        public int AppliedAiCount;
        public int AppliedDialogueCount;
        public int AppliedPlayerCount;
        public int AppliedCustomCount;
        public int PendingObjectCount;
        public int MissingObjectCount;
        public bool Ok;
        public string Reason;
        public int AppliedItemCount
        {
            get
            {
                return AppliedStoryCount + AppliedDoorCount + AppliedHoldableCount +
                       AppliedAiCount + AppliedDialogueCount + AppliedPlayerCount + AppliedCustomCount;
            }
        }

        public SnapshotAckMessage(int sessionId, int generation, string sceneName, int appliedStoryCount, int appliedDoorCount, int appliedHoldableCount, int appliedAiCount, int appliedDialogueCount, int appliedPlayerCount, int appliedCustomCount, int pendingObjectCount, int missingObjectCount, bool ok, string reason)
        {
            Type = MessageType.SnapshotAck;
            SessionId = sessionId;
            Generation = generation;
            SceneName = sceneName ?? string.Empty;
            AppliedStoryCount = appliedStoryCount;
            AppliedDoorCount = appliedDoorCount;
            AppliedHoldableCount = appliedHoldableCount;
            AppliedAiCount = appliedAiCount;
            AppliedDialogueCount = appliedDialogueCount;
            AppliedPlayerCount = appliedPlayerCount;
            AppliedCustomCount = appliedCustomCount;
            PendingObjectCount = pendingObjectCount;
            MissingObjectCount = missingObjectCount;
            Ok = ok;
            Reason = reason ?? string.Empty;
        }
    }

    public struct CameraState
    {
        public long UnixTimeMs;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Fov;
    }

    [Flags]
    public enum PlayerPoseFlags : ushort
    {
        None = 0, Valid = 1, Crouching = 2, Sprinting = 4, Airborne = 8,
        Seated = 16, LeftHand = 32, RightHand = 64,
        VehiclePassenger = 128, VehicleRight = 256, TwoHandCarry = 512, All = 1023
    }

    public struct PlayerTransformState
    {
        public byte PlayerId;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 CameraPosition;
        public Quaternion CameraRotation;
        public int SessionId;
        public int Generation;
        public uint Sequence;
        public PlayerPoseFlags PoseFlags;
        public Vector3 LocalVelocity;
        public Vector3 LeftHandPosition;
        public Quaternion LeftHandRotation;
        public Vector3 RightHandPosition;
        public Quaternion RightHandRotation;
    }

    public struct DoorState
    {
        public string Path;
        public byte DoorType;
        public bool IsOpen;
        public bool IsLocked;
    }

    public struct HoldableState
    {
        public string Path;
        public int SessionId, Generation;
        // The native story inventory is shared. 0 = world, 1 = host right, 2 = host left.
        public byte Holder;
        public Vector3 Position;
        public Quaternion Rotation;
        public Quaternion GripRotation;
        public Vector3 Scale;
        public byte Layer, CupVisuals;
        public bool Opened;
        public bool Active;

        public bool IsValid() => !string.IsNullOrEmpty(Path) && Path.Length <= 2048 &&
            SessionId > 0 && Generation > 0 && Holder <= 2 && (Active || Holder == 0) &&
            Layer < 32 && (CupVisuals & 15) <= 11 &&
            Coop.PlayerPoseRules.VectorValid(Position, 100000f) && Coop.PlayerPoseRules.VectorValid(Scale, 100000f) &&
            Coop.PlayerPoseRules.RotationValid(Rotation) && Coop.PlayerPoseRules.RotationValid(GripRotation);
    }

    public struct AiTransformState
    {
        public string Path;
        public Vector3 Position;
        public Quaternion Rotation;
        public bool Active;
    }

    public struct NpcBrainState
    {
        public int SessionId;
        public int Generation;
        public int NpcSeq;
        public long UnixTimeMs;
        public string SceneName;
        public string NpcId;
        public string NpcKind;
        public bool Active;
        public bool Visible;
        public bool Critical;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Velocity;
        public int StateHash;
        public string StateName;
        public string Phase;
        public string Sequence;
        public string TargetPath;
        public Vector3 TargetPosition;
        public bool HasNavAgent;
        public bool NavAgentEnabled;
        public Vector3 NavDestination;
        public float RemainingDistance;
        public bool IsMoving;
        public bool HasAnimator;
        public int AnimStateHash;
        public int AnimNextStateHash;
        public bool AnimTransition;
        public float AnimNormalizedTime;
        public float AnimSpeed;
        public int ScriptedFlags;
        public bool VehicleAttached;
        public string AttachmentPath;
        public Vector3 AttachmentPosition;
        public Quaternion AttachmentRotation;
        public int RendererLayout;
        public byte[] RendererEnabled;
    }

    public struct SceneActionIntent
    {
        public int SessionId;
        public int Generation;
        public int ActionSeq;
        public long UnixTimeMs;
        public string SceneName;
        public string ActionId;
        public string TargetPath;
        public string Payload;
        public int IntValue;
        public float FloatValue;
        public int Flags;
    }

    public struct UiMirrorState
    {
        public int SessionId;
        public int Generation;
        public int UiSeq;
        public long UnixTimeMs;
        public string SceneName;
        public string UiKind;
        public string Speaker;
        public string Text;
        public int ChoiceIndex;
        public bool Visible;
        public float Duration;
        public int Flags;
    }

    public struct CameraRigState
    {
        public int SessionId;
        public int Generation;
        public int CameraSeq;
        public long UnixTimeMs;
        public string SceneName;
        public string CameraId;
        public string TargetPath;
        public bool Active;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Fov;
        public int Flags;
    }

    public struct PathVehicleState
    {
        public int SessionId;
        public int Generation;
        public int VehicleSeq;
        public long UnixTimeMs;
        public string SceneName;
        public string VehicleId;
        public string Path;
        public bool Active;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Velocity;
        public float PathDistance;
        public float Speed;
        public int Flags;
    }

    public struct SceneEventState
    {
        public int SessionId;
        public int Generation;
        public int EventSeq;
        public long UnixTimeMs;
        public string SceneName;
        public string EventId;
        public string EventKind;
        public string TargetPath;
        public string Payload;
        public int IntValue;
        public float FloatValue;
        public int Flags;
    }

    public struct VoiceFrameState
    {
        public int SessionId;
        public int Generation;
        public int VoiceSeq;
        public long UnixTimeMs;
        public string SceneName;
        public byte SenderRole;
        public ushort SampleRate;
        public ushort SampleCount;
        public byte Level;
        public byte Flags;
        public byte[] Pcm8;
    }

    public struct PlayerInputState
    {
        public byte PlayerId;
        public float MoveX;
        public float MoveY;
        public float LookYaw;
        public float LookPitch;
        public bool Jump;
        public bool Crouch;
        public bool Sprint;
    }

    public static partial class Protocol
    {
        public const uint Magic = 0x57535331; // "WSS1"
        public const ushort Version = 9;
        public const string PluginVersion = "0.4.51";
        public const int MaxPayloadBytes = 1024 * 1024;

        public static byte[] BuildFrame(byte[] payload)
        {
            if (payload == null) payload = new byte[0];
            var frame = new byte[4 + payload.Length];
            var lengthBytes = BitConverter.GetBytes(payload.Length);
            Buffer.BlockCopy(lengthBytes, 0, frame, 0, 4);
            Buffer.BlockCopy(payload, 0, frame, 4, payload.Length);
            return frame;
        }

        public static byte[] BuildCameraState(CameraState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.CameraState);
                writer.Write(state.UnixTimeMs);
                writer.Write(state.Position.x);
                writer.Write(state.Position.y);
                writer.Write(state.Position.z);
                writer.Write(state.Rotation.x);
                writer.Write(state.Rotation.y);
                writer.Write(state.Rotation.z);
                writer.Write(state.Rotation.w);
                writer.Write(state.Fov);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSceneChange(string sceneName, int buildIndex = -1, int startSequence = -1, int fromMenu = -1, int sessionId = 0, int generation = 0)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SceneChange);
                writer.Write(sessionId);
                writer.Write(generation);
                WriteString(writer, sceneName);
                writer.Write(buildIndex);
                writer.Write(startSequence);
                writer.Write(fromMenu);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSceneReady(string sceneName, int sessionId = 0, int generation = 0, SceneReadyStatus readyStatus = SceneReadyStatus.ReadyFull, string reason = "")
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SceneReady);
                writer.Write(sessionId);
                writer.Write(generation);
                WriteString(writer, sceneName);
                writer.Write((byte)readyStatus);
                WriteString(writer, reason);
                return ms.ToArray();
            }
        }

        public static byte[] BuildHello(ushort protocolVersion, string pluginVersion, long clientNonce, string displayName = "")
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.Hello);
                writer.Write(protocolVersion);
                WriteString(writer, pluginVersion);
                writer.Write(clientNonce);
                WriteString(writer, displayName);
                return ms.ToArray();
            }
        }

        public static byte[] BuildHelloAck(ushort protocolVersion, string pluginVersion, int sessionId, bool accepted, string reason, string displayName = "")
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.HelloAck);
                writer.Write(protocolVersion);
                WriteString(writer, pluginVersion);
                writer.Write(sessionId);
                writer.Write(accepted);
                WriteString(writer, reason);
                WriteString(writer, displayName);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSnapshotBegin(int sessionId, int generation, string sceneName, int storyCount, int doorCount, int holdableCount, int aiCount, int dialogueCount, int playerCount, int customCount)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SnapshotBegin);
                writer.Write(sessionId);
                writer.Write(generation);
                WriteString(writer, sceneName);
                WriteSnapshotCounts(writer, storyCount, doorCount, holdableCount, aiCount, dialogueCount, playerCount, customCount);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSnapshotEnd(int sessionId, int generation, string sceneName, int storyCount, int doorCount, int holdableCount, int aiCount, int dialogueCount, int playerCount, int customCount)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SnapshotEnd);
                writer.Write(sessionId);
                writer.Write(generation);
                WriteString(writer, sceneName);
                WriteSnapshotCounts(writer, storyCount, doorCount, holdableCount, aiCount, dialogueCount, playerCount, customCount);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSnapshotAck(
            int sessionId,
            int generation,
            string sceneName,
            int appliedStoryCount,
            int appliedDoorCount,
            int appliedHoldableCount,
            int appliedAiCount,
            int appliedDialogueCount,
            int appliedPlayerCount,
            int appliedCustomCount,
            int pendingObjectCount,
            int missingObjectCount,
            bool ok,
            string reason)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SnapshotAck);
                writer.Write(sessionId);
                writer.Write(generation);
                WriteString(writer, sceneName);
                writer.Write(appliedStoryCount);
                writer.Write(appliedDoorCount);
                writer.Write(appliedHoldableCount);
                writer.Write(appliedAiCount);
                writer.Write(appliedDialogueCount);
                writer.Write(appliedPlayerCount);
                writer.Write(appliedCustomCount);
                writer.Write(pendingObjectCount);
                writer.Write(missingObjectCount);
                writer.Write(ok);
                WriteString(writer, reason);
                return ms.ToArray();
            }
        }

        public static byte[] BuildNpcBrainState(NpcBrainState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.NpcBrainState);
                WriteNpcBrainState(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSceneActionIntent(SceneActionIntent state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SceneActionIntent);
                WriteSceneActionIntent(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildUiMirrorState(UiMirrorState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.UiMirrorState);
                WriteUiMirrorState(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildCameraRigState(CameraRigState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.CameraRigState);
                WriteCameraRigState(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildPathVehicleState(PathVehicleState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.PathVehicleState);
                WritePathVehicleState(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildSceneEventState(SceneEventState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.SceneEventState);
                WriteSceneEventState(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildVoiceFrame(VoiceFrameState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.VoiceFrame);
                WriteVoiceFrameState(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildProgressMarker(string marker)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.ProgressMarker);
                WriteString(writer, marker);
                return ms.ToArray();
            }
        }

        public static byte[] BuildPing()
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.Ping);
                return ms.ToArray();
            }
        }

        public static byte[] BuildPong(PlayerTransformState? hostTransform = null)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.Pong);
                if (hostTransform.HasValue)
                {
                    writer.Write((byte)1);
                    WritePlayerTransform(writer, hostTransform.Value);
                }
                return ms.ToArray();
            }
        }

        public static byte[] BuildPlayerTransform(PlayerTransformState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.PlayerTransform);
                WritePlayerTransform(writer, state);
                return ms.ToArray();
            }
        }

        public static byte[] BuildInteractRequest(InteractRequestMessage request)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.InteractRequest);
                writer.Write(request.PlayerId);
                WriteString(writer, request.TargetPath);
                writer.Write(request.ActionType);
                writer.Write(request.SessionId);
                writer.Write(request.Generation);
                return ms.ToArray();
            }
        }

        public static byte[] BuildDoorState(DoorState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.DoorState);
                WriteString(writer, state.Path);
                writer.Write(state.DoorType);
                writer.Write(state.IsOpen);
                writer.Write(state.IsLocked);
                return ms.ToArray();
            }
        }

        public static byte[] BuildHoldableState(HoldableState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.HoldableState);
                WriteString(writer, state.Path);
                writer.Write(state.Holder);
                WriteVector3(writer, state.Position);
                WriteQuaternion(writer, state.Rotation);
                writer.Write(state.Active);
                writer.Write(state.SessionId);
                writer.Write(state.Generation);
                WriteVector3(writer, state.Scale);
                WriteQuaternion(writer, state.GripRotation);
                writer.Write(state.Layer);
                writer.Write(state.CupVisuals);
                writer.Write(state.Opened);
                return ms.ToArray();
            }
        }

        public static byte[] BuildStoryFlag(string key, int value)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.StoryFlag);
                WriteString(writer, key);
                writer.Write(value);
                return ms.ToArray();
            }
        }

        public static byte[] BuildAiTransform(AiTransformState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.AiTransform);
                WriteString(writer, state.Path);
                WriteVector3(writer, state.Position);
                WriteQuaternion(writer, state.Rotation);
                writer.Write(state.Active);
                return ms.ToArray();
            }
        }

        public static byte[] BuildPlayerInput(PlayerInputState state)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.PlayerInput);
                writer.Write(state.PlayerId);
                writer.Write(state.MoveX);
                writer.Write(state.MoveY);
                writer.Write(state.LookYaw);
                writer.Write(state.LookPitch);
                writer.Write(state.Jump);
                writer.Write(state.Crouch);
                writer.Write(state.Sprint);
                return ms.ToArray();
            }
        }

        public static byte[] BuildUdpInfo(int port)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.UdpInfo);
                writer.Write(port);
                return ms.ToArray();
            }
        }

        public static byte[] BuildDialogueLine(string speaker, string text, float duration, byte kind)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.DialogueLine);
                WriteString(writer, speaker);
                WriteString(writer, text);
                writer.Write(duration);
                writer.Write(kind);
                return ms.ToArray();
            }
        }

        public static byte[] BuildDialogueStart(int conversationId, int entryId)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.DialogueStart);
                writer.Write(conversationId);
                writer.Write(entryId);
                return ms.ToArray();
            }
        }

        public static byte[] BuildDialogueAdvance(int conversationId, int entryId)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.DialogueAdvance);
                writer.Write(conversationId);
                writer.Write(entryId);
                return ms.ToArray();
            }
        }

        public static byte[] BuildDialogueChoice(int conversationId, int entryId, int choiceIndex)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.DialogueChoice);
                writer.Write(conversationId);
                writer.Write(entryId);
                writer.Write(choiceIndex);
                return ms.ToArray();
            }
        }

        public static byte[] BuildDialogueEnd(int conversationId)
        {
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms, Encoding.UTF8))
            {
                WriteHeader(writer, MessageType.DialogueEnd);
                writer.Write(conversationId);
                return ms.ToArray();
            }
        }

        public static bool TryParsePayload(byte[] payload, out Message message, out string error)
        {
            ProtocolParseErrorCode errorCode;
            return TryParsePayload(payload, out message, out errorCode, out error);
        }

        public static bool TryParsePayload(byte[] payload, out Message message, out ProtocolParseErrorCode errorCode, out string error)
        {
            message = null;
            errorCode = ProtocolParseErrorCode.None;
            error = null;

            if (payload == null || payload.Length < 8)
            {
                errorCode = ProtocolParseErrorCode.MalformedPayload;
                error = "MalformedPayload: payload too short";
                return false;
            }

            if (payload.Length > MaxPayloadBytes)
            {
                errorCode = ProtocolParseErrorCode.PayloadTooLarge;
                error = "PayloadTooLarge: " + payload.Length + " > " + MaxPayloadBytes;
                return false;
            }

            try
            {
                using (var ms = new MemoryStream(payload))
                using (var reader = new BinaryReader(ms, Encoding.UTF8))
                {
                    var magic = reader.ReadUInt32();
                    if (magic != Magic)
                    {
                        errorCode = ProtocolParseErrorCode.BadMagic;
                        error = "BadMagic: 0x" + magic.ToString("X8");
                        return false;
                    }

                    var version = reader.ReadUInt16();
                    if (version != Version)
                    {
                        errorCode = ProtocolParseErrorCode.UnsupportedVersion;
                        error = "UnsupportedVersion: " + version + " expected " + Version;
                        return false;
                    }

                    var type = (MessageType)reader.ReadUInt16();
                    switch (type)
                    {
                        case MessageType.CharacterAppearance:
                            message = ReadCharacterAppearance(reader);
                            return true;
                        case MessageType.CameraState:
                            var state = new CameraState
                            {
                                UnixTimeMs = reader.ReadInt64(),
                                Position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                                Rotation = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                                Fov = reader.ReadSingle()
                            };
                            message = new CameraStateMessage(state);
                            return true;
                        case MessageType.SceneChange:
                        {
                            var sessionId = reader.ReadInt32();
                            var generation = reader.ReadInt32();
                            var sceneName = ReadString(reader);
                            var buildIndex = -1;
                            var startSequence = -1;
                            var fromMenu = -1;
                            if (ms.Position <= ms.Length - 4)
                            {
                                buildIndex = reader.ReadInt32();
                            }
                            if (ms.Position <= ms.Length - 4)
                            {
                                startSequence = reader.ReadInt32();
                            }
                            if (ms.Position <= ms.Length - 4)
                            {
                                fromMenu = reader.ReadInt32();
                            }
                            message = new SceneChangeMessage(sceneName, buildIndex, startSequence, fromMenu, sessionId, generation);
                            return true;
                        }
                        case MessageType.SceneReady:
                        {
                            var sessionId = reader.ReadInt32();
                            var generation = reader.ReadInt32();
                            var sceneName = ReadString(reader);
                            var readyStatus = SceneReadyStatus.ReadyFull;
                            var reason = string.Empty;
                            if (ms.Position < ms.Length)
                            {
                                readyStatus = (SceneReadyStatus)reader.ReadByte();
                            }
                            if (ms.Position < ms.Length)
                            {
                                reason = ReadString(reader);
                            }
                            message = new SceneReadyMessage(sceneName, sessionId, generation, readyStatus, reason);
                            return true;
                        }
                        case MessageType.ProgressMarker:
                            message = new ProgressMarkerMessage(ReadString(reader));
                            return true;
                        case MessageType.Ping:
                            message = new PingMessage();
                            return true;
                        case MessageType.Pong:
                        {
                            var pong = new PongMessage();
                            if (ms.Position < ms.Length)
                            {
                                var hasTransform = reader.ReadByte();
                                if (hasTransform != 0)
                                {
                                    pong.HasTransform = true;
                                    pong.Transform = ReadPlayerTransform(reader);
                                }
                            }
                            if (ms.Position != ms.Length) throw new InvalidDataException("Trailing pong data");
                            message = pong;
                            return true;
                        }
                        case MessageType.PlayerTransform:
                            message = new PlayerTransformMessage(ReadPlayerTransform(reader));
                            if (ms.Position != ms.Length) throw new InvalidDataException("Trailing player pose data");
                            return true;
                        case MessageType.InteractRequest:
                            var request = new InteractRequestMessage(reader.ReadByte(), ReadString(reader), reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32());
                            if (!request.Matches(request.SessionId, request.Generation) || ms.Position != ms.Length)
                                throw new InvalidDataException("Invalid interaction request");
                            message = request;
                            return true;
                        case MessageType.DoorState:
                            message = new DoorStateMessage(new DoorState
                            {
                                Path = ReadString(reader),
                                DoorType = reader.ReadByte(),
                                IsOpen = reader.ReadBoolean(),
                                IsLocked = reader.ReadBoolean()
                            });
                            return true;
                        case MessageType.HoldableState:
                            var item = new HoldableState
                            {
                                Path = ReadString(reader),
                                Holder = reader.ReadByte(),
                                Position = ReadVector3(reader),
                                Rotation = ReadQuaternion(reader),
                                Active = reader.ReadBoolean(),
                                SessionId = reader.ReadInt32(),
                                Generation = reader.ReadInt32(),
                                Scale = ReadVector3(reader),
                                GripRotation = ReadQuaternion(reader),
                                Layer = reader.ReadByte(),
                                CupVisuals = reader.ReadByte(),
                                Opened = reader.ReadBoolean()
                            };
                            if (!item.IsValid() || ms.Position != ms.Length) throw new InvalidDataException("Invalid holdable state");
                            message = new HoldableStateMessage(item);
                            return true;
                        case MessageType.StoryFlag:
                            message = new StoryFlagMessage(ReadString(reader), reader.ReadInt32());
                            return true;
                        case MessageType.AiTransform:
                            message = new AiTransformMessage(new AiTransformState
                            {
                                Path = ReadString(reader),
                                Position = ReadVector3(reader),
                                Rotation = ReadQuaternion(reader),
                                Active = reader.ReadBoolean()
                            });
                            return true;
                        case MessageType.NpcBrainState:
                            message = new NpcBrainStateMessage(ReadNpcBrainState(reader));
                            return true;
                        case MessageType.SceneActionIntent:
                            message = new SceneActionIntentMessage(ReadSceneActionIntent(reader));
                            return true;
                        case MessageType.UiMirrorState:
                            message = new UiMirrorStateMessage(ReadUiMirrorState(reader));
                            return true;
                        case MessageType.CameraRigState:
                            message = new CameraRigStateMessage(ReadCameraRigState(reader));
                            return true;
                        case MessageType.PathVehicleState:
                            message = new PathVehicleStateMessage(ReadPathVehicleState(reader));
                            return true;
                        case MessageType.SceneEventState:
                            message = new SceneEventStateMessage(ReadSceneEventState(reader));
                            return true;
                        case MessageType.VoiceFrame:
                            message = new VoiceFrameMessage(ReadVoiceFrameState(reader));
                            return true;
                        case MessageType.PlayerInput:
                            message = new PlayerInputMessage(new PlayerInputState
                            {
                                PlayerId = reader.ReadByte(),
                                MoveX = reader.ReadSingle(),
                                MoveY = reader.ReadSingle(),
                                LookYaw = reader.ReadSingle(),
                                LookPitch = reader.ReadSingle(),
                                Jump = reader.ReadBoolean(),
                                Crouch = reader.ReadBoolean(),
                                Sprint = reader.ReadBoolean()
                            });
                            return true;
                        case MessageType.UdpInfo:
                            message = new UdpInfoMessage(reader.ReadInt32());
                            return true;
                        case MessageType.DialogueLine:
                        {
                            var speaker = ReadString(reader);
                            var text = ReadString(reader);
                            var duration = reader.ReadSingle();
                            var kind = reader.ReadByte();
                            message = new DialogueLineMessage(speaker, text, duration, kind);
                            return true;
                        }
                        case MessageType.DialogueStart:
                            message = new DialogueStartMessage(reader.ReadInt32(), reader.ReadInt32());
                            return true;
                        case MessageType.DialogueAdvance:
                            message = new DialogueAdvanceMessage(reader.ReadInt32(), reader.ReadInt32());
                            return true;
                        case MessageType.DialogueChoice:
                            message = new DialogueChoiceMessage(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
                            return true;
                        case MessageType.DialogueEnd:
                            message = new DialogueEndMessage(reader.ReadInt32());
                            return true;
                        case MessageType.Hello:
                        {
                            var protocolVersion = reader.ReadUInt16();
                            var pluginVersion = ReadString(reader);
                            var clientNonce = reader.ReadInt64();
                            var displayName = ms.Position < ms.Length ? ReadString(reader) : string.Empty;
                            message = new HelloMessage(protocolVersion, pluginVersion, clientNonce, displayName);
                            return true;
                        }
                        case MessageType.HelloAck:
                        {
                            var protocolVersion = reader.ReadUInt16();
                            var pluginVersion = ReadString(reader);
                            var sessionId = reader.ReadInt32();
                            var accept = reader.ReadBoolean();
                            var reason = ReadString(reader);
                            var displayName = ms.Position < ms.Length ? ReadString(reader) : string.Empty;
                            message = new HelloAckMessage(protocolVersion, pluginVersion, sessionId, accept, reason, displayName);
                            return true;
                        }
                        case MessageType.SnapshotBegin:
                        {
                            var sessionId = reader.ReadInt32();
                            var generation = reader.ReadInt32();
                            var sceneName = ReadString(reader);
                            ReadSnapshotCounts(reader, out var storyCount, out var doorCount, out var holdableCount, out var aiCount, out var dialogueCount, out var playerCount, out var customCount);
                            message = new SnapshotBeginMessage(sessionId, generation, sceneName, storyCount, doorCount, holdableCount, aiCount, dialogueCount, playerCount, customCount);
                            return true;
                        }
                        case MessageType.SnapshotEnd:
                        {
                            var sessionId = reader.ReadInt32();
                            var generation = reader.ReadInt32();
                            var sceneName = ReadString(reader);
                            ReadSnapshotCounts(reader, out var storyCount, out var doorCount, out var holdableCount, out var aiCount, out var dialogueCount, out var playerCount, out var customCount);
                            message = new SnapshotEndMessage(sessionId, generation, sceneName, storyCount, doorCount, holdableCount, aiCount, dialogueCount, playerCount, customCount);
                            return true;
                        }
                        case MessageType.SnapshotAck:
                        {
                            var sessionId = reader.ReadInt32();
                            var generation = reader.ReadInt32();
                            var sceneName = ReadString(reader);
                            var appliedStoryCount = reader.ReadInt32();
                            var appliedDoorCount = reader.ReadInt32();
                            var appliedHoldableCount = reader.ReadInt32();
                            var appliedAiCount = reader.ReadInt32();
                            var appliedDialogueCount = reader.ReadInt32();
                            var appliedPlayerCount = reader.ReadInt32();
                            var appliedCustomCount = reader.ReadInt32();
                            var pendingObjectCount = reader.ReadInt32();
                            var missingObjectCount = reader.ReadInt32();
                            var ok = reader.ReadBoolean();
                            var reason = ReadString(reader);
                            message = new SnapshotAckMessage(
                                sessionId,
                                generation,
                                sceneName,
                                appliedStoryCount,
                                appliedDoorCount,
                                appliedHoldableCount,
                                appliedAiCount,
                                appliedDialogueCount,
                                appliedPlayerCount,
                                appliedCustomCount,
                                pendingObjectCount,
                                missingObjectCount,
                                ok,
                                reason);
                            return true;
                        }
                        default:
                            errorCode = ProtocolParseErrorCode.UnknownMessageType;
                            error = "UnknownMessageType: " + ((ushort)type);
                            return false;
                    }
                }
            }
            catch (EndOfStreamException ex)
            {
                errorCode = ProtocolParseErrorCode.MalformedPayload;
                error = "MalformedPayload: " + ex.Message;
                return false;
            }
            catch (InvalidDataException ex)
            {
                errorCode = ProtocolParseErrorCode.MalformedPayload;
                error = "MalformedPayload: " + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                errorCode = ProtocolParseErrorCode.MalformedPayload;
                error = "MalformedPayload: " + ex.Message;
                return false;
            }
        }

        private static void WriteHeader(BinaryWriter writer, MessageType type)
        {
            writer.Write(Magic);
            writer.Write(Version);
            writer.Write((ushort)type);
        }

        private static void WriteString(BinaryWriter writer, string value)
        {
            if (value == null) value = string.Empty;
            var bytes = Encoding.UTF8.GetBytes(value);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        private static void WriteSnapshotCounts(BinaryWriter writer, int storyCount, int doorCount, int holdableCount, int aiCount, int dialogueCount, int playerCount, int customCount)
        {
            writer.Write(storyCount);
            writer.Write(doorCount);
            writer.Write(holdableCount);
            writer.Write(aiCount);
            writer.Write(dialogueCount);
            writer.Write(playerCount);
            writer.Write(customCount);
        }

        private static void ReadSnapshotCounts(
            BinaryReader reader,
            out int storyCount,
            out int doorCount,
            out int holdableCount,
            out int aiCount,
            out int dialogueCount,
            out int playerCount,
            out int customCount)
        {
            storyCount = reader.ReadInt32();
            doorCount = reader.ReadInt32();
            holdableCount = reader.ReadInt32();
            aiCount = reader.ReadInt32();
            dialogueCount = reader.ReadInt32();
            playerCount = reader.ReadInt32();
            customCount = reader.ReadInt32();
        }

        private static string ReadString(BinaryReader reader)
        {
            var length = reader.ReadInt32();
            if (length < 0 || length > MaxPayloadBytes)
            {
                throw new InvalidDataException("Invalid string length");
            }

            var bytes = reader.ReadBytes(length);
            return Encoding.UTF8.GetString(bytes);
        }

        private static void WriteVector3(BinaryWriter writer, Vector3 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
        }

        private static Vector3 ReadVector3(BinaryReader reader)
        {
            return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        private static void WriteQuaternion(BinaryWriter writer, Quaternion value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
            writer.Write(value.w);
        }

        private static void WritePlayerTransform(BinaryWriter writer, PlayerTransformState state)
        {
            writer.Write(state.PlayerId);
            WriteVector3(writer, state.Position);
            WriteQuaternion(writer, state.Rotation);
            WriteVector3(writer, state.CameraPosition);
            WriteQuaternion(writer, state.CameraRotation);
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.Sequence);
            writer.Write((ushort)state.PoseFlags);
            WriteVector3(writer, state.LocalVelocity);
            WriteVector3(writer, state.LeftHandPosition);
            WriteQuaternion(writer, state.LeftHandRotation);
            WriteVector3(writer, state.RightHandPosition);
            WriteQuaternion(writer, state.RightHandRotation);
        }

        private static PlayerTransformState ReadPlayerTransform(BinaryReader reader)
        {
            var state = new PlayerTransformState
            {
                PlayerId = reader.ReadByte(), Position = ReadVector3(reader), Rotation = ReadQuaternion(reader),
                CameraPosition = ReadVector3(reader), CameraRotation = ReadQuaternion(reader),
                SessionId = reader.ReadInt32(), Generation = reader.ReadInt32(), Sequence = reader.ReadUInt32(),
                PoseFlags = (PlayerPoseFlags)reader.ReadUInt16(), LocalVelocity = ReadVector3(reader),
                LeftHandPosition = ReadVector3(reader), LeftHandRotation = ReadQuaternion(reader),
                RightHandPosition = ReadVector3(reader), RightHandRotation = ReadQuaternion(reader)
            };
            if (!Coop.PlayerPoseRules.IsValid(state)) throw new InvalidDataException("Invalid player pose");
            return state;
        }

        private static Quaternion ReadQuaternion(BinaryReader reader)
        {
            return new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        private static void WriteNpcBrainState(BinaryWriter writer, NpcBrainState state)
        {
            ValidateNpcAttachment(state);
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.NpcSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            WriteString(writer, state.NpcId);
            WriteString(writer, state.NpcKind);
            writer.Write(state.Active);
            writer.Write(state.Visible);
            writer.Write(state.Critical);
            WriteVector3(writer, state.Position);
            WriteQuaternion(writer, state.Rotation);
            WriteVector3(writer, state.Velocity);
            writer.Write(state.StateHash);
            WriteString(writer, state.StateName);
            WriteString(writer, state.Phase);
            WriteString(writer, state.Sequence);
            WriteString(writer, state.TargetPath);
            WriteVector3(writer, state.TargetPosition);
            writer.Write(state.HasNavAgent);
            writer.Write(state.NavAgentEnabled);
            WriteVector3(writer, state.NavDestination);
            writer.Write(state.RemainingDistance);
            writer.Write(state.IsMoving);
            writer.Write(state.HasAnimator);
            writer.Write(state.AnimStateHash);
            writer.Write(state.AnimNextStateHash);
            writer.Write(state.AnimTransition);
            writer.Write(state.AnimNormalizedTime);
            writer.Write(state.AnimSpeed);
            writer.Write(state.ScriptedFlags);
            writer.Write(state.VehicleAttached);
            WriteString(writer, state.AttachmentPath);
            WriteVector3(writer, state.AttachmentPosition);
            WriteQuaternion(writer, state.AttachmentRotation);
            writer.Write(state.RendererLayout);
            var renderers = state.RendererEnabled ?? new byte[0];
            if (renderers.Length > 512) throw new InvalidDataException("Too many NPC renderers");
            writer.Write((ushort)renderers.Length);
            foreach (byte enabled in renderers) { if (enabled > 1) throw new InvalidDataException("Invalid renderer state"); writer.Write(enabled); }
        }

        private static void ValidateNpcAttachment(NpcBrainState state)
        {
            if (string.IsNullOrEmpty(state.AttachmentPath)) { if (state.VehicleAttached) throw new InvalidDataException("Missing vehicle parent"); return; }
            // The additive typing scene keeps its Office workers under OfficeLayout.
            // Keep the handshake scene as the active scene and scope this exception to Office NPCs.
            bool office = state.SceneName == "Typing Shooter Final scene" && !state.VehicleAttached &&
                (state.NpcId ?? "").StartsWith("Office/", StringComparison.Ordinal) &&
                state.AttachmentPath.StartsWith("OfficeLayout/", StringComparison.Ordinal);
            if (state.AttachmentPath.Length > 2048 || (!office && !state.AttachmentPath.StartsWith((state.SceneName ?? "") + "/", StringComparison.Ordinal)))
                throw new InvalidDataException("Invalid NPC parent path");
            var p = state.AttachmentPosition; var q = state.AttachmentRotation;
            if (!Coop.PlayerPoseRules.Finite(p.x) || !Coop.PlayerPoseRules.Finite(p.y) || !Coop.PlayerPoseRules.Finite(p.z) ||
                Math.Abs(p.x) > 100000 || Math.Abs(p.y) > 100000 || Math.Abs(p.z) > 100000) throw new InvalidDataException("Invalid NPC attachment position");
            float length = q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w;
            if (!Coop.PlayerPoseRules.Finite(length) || length < .9f || length > 1.1f) throw new InvalidDataException("Invalid NPC attachment rotation");
        }

        private static byte[] ReadRendererStates(BinaryReader reader)
        {
            int count = reader.ReadUInt16();
            if (count > 512) throw new InvalidDataException("Too many NPC renderers");
            var states = reader.ReadBytes(count);
            if (states.Length != count) throw new EndOfStreamException();
            foreach (byte state in states) if (state > 1) throw new InvalidDataException("Invalid renderer state");
            return states;
        }

        private static NpcBrainState ReadNpcBrainState(BinaryReader reader)
        {
            var state = new NpcBrainState
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                NpcSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                NpcId = ReadString(reader),
                NpcKind = ReadString(reader),
                Active = reader.ReadBoolean(),
                Visible = reader.ReadBoolean(),
                Critical = reader.ReadBoolean(),
                Position = ReadVector3(reader),
                Rotation = ReadQuaternion(reader),
                Velocity = ReadVector3(reader),
                StateHash = reader.ReadInt32(),
                StateName = ReadString(reader),
                Phase = ReadString(reader),
                Sequence = ReadString(reader),
                TargetPath = ReadString(reader),
                TargetPosition = ReadVector3(reader),
                HasNavAgent = reader.ReadBoolean(),
                NavAgentEnabled = reader.ReadBoolean(),
                NavDestination = ReadVector3(reader),
                RemainingDistance = reader.ReadSingle(),
                IsMoving = reader.ReadBoolean(),
                HasAnimator = reader.ReadBoolean(),
                AnimStateHash = reader.ReadInt32(),
                AnimNextStateHash = reader.ReadInt32(),
                AnimTransition = reader.ReadBoolean(),
                AnimNormalizedTime = reader.ReadSingle(),
                AnimSpeed = reader.ReadSingle(),
                ScriptedFlags = reader.ReadInt32(),
                VehicleAttached = reader.ReadBoolean(),
                AttachmentPath = ReadString(reader),
                AttachmentPosition = ReadVector3(reader),
                AttachmentRotation = ReadQuaternion(reader),
                RendererLayout = reader.ReadInt32(),
                RendererEnabled = ReadRendererStates(reader)
            };
            ValidateNpcAttachment(state);
            return state;
        }

        private static void WriteSceneActionIntent(BinaryWriter writer, SceneActionIntent state)
        {
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.ActionSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            WriteString(writer, state.ActionId);
            WriteString(writer, state.TargetPath);
            WriteString(writer, state.Payload);
            writer.Write(state.IntValue);
            writer.Write(state.FloatValue);
            writer.Write(state.Flags);
        }

        private static SceneActionIntent ReadSceneActionIntent(BinaryReader reader)
        {
            return new SceneActionIntent
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                ActionSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                ActionId = ReadString(reader),
                TargetPath = ReadString(reader),
                Payload = ReadString(reader),
                IntValue = reader.ReadInt32(),
                FloatValue = reader.ReadSingle(),
                Flags = reader.ReadInt32()
            };
        }

        private static void WriteUiMirrorState(BinaryWriter writer, UiMirrorState state)
        {
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.UiSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            WriteString(writer, state.UiKind);
            WriteString(writer, state.Speaker);
            WriteString(writer, state.Text);
            writer.Write(state.ChoiceIndex);
            writer.Write(state.Visible);
            writer.Write(state.Duration);
            writer.Write(state.Flags);
        }

        private static UiMirrorState ReadUiMirrorState(BinaryReader reader)
        {
            return new UiMirrorState
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                UiSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                UiKind = ReadString(reader),
                Speaker = ReadString(reader),
                Text = ReadString(reader),
                ChoiceIndex = reader.ReadInt32(),
                Visible = reader.ReadBoolean(),
                Duration = reader.ReadSingle(),
                Flags = reader.ReadInt32()
            };
        }

        private static void WriteCameraRigState(BinaryWriter writer, CameraRigState state)
        {
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.CameraSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            WriteString(writer, state.CameraId);
            WriteString(writer, state.TargetPath);
            writer.Write(state.Active);
            WriteVector3(writer, state.Position);
            WriteQuaternion(writer, state.Rotation);
            writer.Write(state.Fov);
            writer.Write(state.Flags);
        }

        private static CameraRigState ReadCameraRigState(BinaryReader reader)
        {
            return new CameraRigState
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                CameraSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                CameraId = ReadString(reader),
                TargetPath = ReadString(reader),
                Active = reader.ReadBoolean(),
                Position = ReadVector3(reader),
                Rotation = ReadQuaternion(reader),
                Fov = reader.ReadSingle(),
                Flags = reader.ReadInt32()
            };
        }

        private static void WritePathVehicleState(BinaryWriter writer, PathVehicleState state)
        {
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.VehicleSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            WriteString(writer, state.VehicleId);
            WriteString(writer, state.Path);
            writer.Write(state.Active);
            WriteVector3(writer, state.Position);
            WriteQuaternion(writer, state.Rotation);
            WriteVector3(writer, state.Velocity);
            writer.Write(state.PathDistance);
            writer.Write(state.Speed);
            writer.Write(state.Flags);
        }

        private static PathVehicleState ReadPathVehicleState(BinaryReader reader)
        {
            return new PathVehicleState
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                VehicleSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                VehicleId = ReadString(reader),
                Path = ReadString(reader),
                Active = reader.ReadBoolean(),
                Position = ReadVector3(reader),
                Rotation = ReadQuaternion(reader),
                Velocity = ReadVector3(reader),
                PathDistance = reader.ReadSingle(),
                Speed = reader.ReadSingle(),
                Flags = reader.ReadInt32()
            };
        }

        private static void WriteSceneEventState(BinaryWriter writer, SceneEventState state)
        {
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.EventSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            WriteString(writer, state.EventId);
            WriteString(writer, state.EventKind);
            WriteString(writer, state.TargetPath);
            WriteString(writer, state.Payload);
            writer.Write(state.IntValue);
            writer.Write(state.FloatValue);
            writer.Write(state.Flags);
        }

        private static SceneEventState ReadSceneEventState(BinaryReader reader)
        {
            return new SceneEventState
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                EventSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                EventId = ReadString(reader),
                EventKind = ReadString(reader),
                TargetPath = ReadString(reader),
                Payload = ReadString(reader),
                IntValue = reader.ReadInt32(),
                FloatValue = reader.ReadSingle(),
                Flags = reader.ReadInt32()
            };
        }

        private static void WriteVoiceFrameState(BinaryWriter writer, VoiceFrameState state)
        {
            var data = state.Pcm8 ?? new byte[0];
            writer.Write(state.SessionId);
            writer.Write(state.Generation);
            writer.Write(state.VoiceSeq);
            writer.Write(state.UnixTimeMs);
            WriteString(writer, state.SceneName);
            writer.Write(state.SenderRole);
            writer.Write(state.SampleRate);
            writer.Write(state.SampleCount);
            writer.Write(state.Level);
            writer.Write(state.Flags);
            writer.Write(data.Length);
            writer.Write(data);
        }

        private static VoiceFrameState ReadVoiceFrameState(BinaryReader reader)
        {
            var state = new VoiceFrameState
            {
                SessionId = reader.ReadInt32(),
                Generation = reader.ReadInt32(),
                VoiceSeq = reader.ReadInt32(),
                UnixTimeMs = reader.ReadInt64(),
                SceneName = ReadString(reader),
                SenderRole = reader.ReadByte(),
                SampleRate = reader.ReadUInt16(),
                SampleCount = reader.ReadUInt16(),
                Level = reader.ReadByte(),
                Flags = reader.ReadByte()
            };

            var length = reader.ReadInt32();
            if (length < 0 || length > MaxPayloadBytes)
            {
                throw new InvalidDataException("Invalid voice frame length");
            }

            state.Pcm8 = reader.ReadBytes(length);
            return state;
        }
    }
}
