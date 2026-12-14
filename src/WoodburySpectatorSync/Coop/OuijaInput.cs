using System;
using System.IO;
using UnityEngine;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    // Both peers use the host's frame counter. A stale queued drag cannot
    // become input for a later round, even when their system clocks disagree.
    internal sealed class OuijaInput
    {
        public const string Action = "Ouija.Move";
        public const string Scene = "CabinScene";
        private const int MaxAgeFrames = 10;
        private const int Precision = 1000;
        private const float AxisLimit = 3f;
        private int _accepted, _turn;
        private float _expires;
        private Vector3 _axes;

        public static SceneActionIntent Sample(int session, int generation, int frame, int turn, float x, float y)
        {
            return new SceneActionIntent
            {
                SessionId = session, Generation = generation, SceneName = Scene, ActionId = Action,
                ActionSeq = frame, Flags = turn, UnixTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                IntValue = (int)Math.Round(Mathf.Clamp(x, -AxisLimit, AxisLimit) * Precision),
                FloatValue = Mathf.Clamp(y, -AxisLimit, AxisLimit)
            };
        }

        public bool Accept(SceneActionIntent input, int session, int generation, int frame, int turn, float now)
        {
            if (session <= 0 || generation <= 0 || input.SessionId != session || input.Generation != generation ||
                input.ActionId != Action || input.SceneName != Scene || turn <= 0 || input.Flags != turn ||
                input.ActionSeq <= _accepted || input.ActionSeq > frame || frame - input.ActionSeq > MaxAgeFrames ||
                input.IntValue < -AxisLimit * Precision || input.IntValue > AxisLimit * Precision ||
                !PlayerPoseRules.Finite(input.FloatValue) || Math.Abs(input.FloatValue) > AxisLimit) return false;
            _accepted = input.ActionSeq;
            _turn = turn;
            _axes = new Vector3(input.IntValue / (float)Precision, input.FloatValue, 0f);
            _expires = now + .18f;
            return true;
        }

        public Vector3 Read(int turn, float now) => turn == _turn && now < _expires ? _axes : Vector3.zero;
        public void Reset() { _accepted = _turn = 0; _expires = 0; _axes = Vector3.zero; }
    }

    // A single reliable SceneEventState owns the seat, shot, moving parent and
    // child offset. Applying those as independent world transforms caused the
    // child to move twice and left the guest camera at its prefab position.
    internal struct OuijaFrame
    {
        public const string Kind = "Ouija.Frame";
        private const int ByteCount = 30 * sizeof(float);
        [Flags]
        internal enum Bits
        {
            Seated = 1, Contact = 2, Drag = 4, Muted = 8, Piano = 16, Rumble = 32,
            Bell = 64, Thud = 128, Metal = 256, CreepyPiano = 512,
            BoardVisible = 1024, Lamp = 2048, All = 4095
        }

        public Bits Flags;
        public int Turn;
        public Vector3 Seat, Eye, Table, Parent, Offset;
        public Quaternion BodyRotation, EyeRotation, TableRotation;
        public float Fov, Volume, LampIntensity, LampRange;
        public bool Has(Bits flag) => (Flags & flag) != 0;

        public SceneEventState Encode(int session, int generation, int sequence)
        {
            var message = new SceneEventState
            {
                SessionId = session, Generation = generation, SceneName = OuijaInput.Scene, EventKind = Kind,
                EventSeq = sequence, Flags = (int)Flags, UnixTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                IntValue = Turn, FloatValue = Volume, Payload = string.Empty
            };
            if (Has(Bits.Seated))
            {
                using (var buffer = new MemoryStream(ByteCount))
                using (var writer = new BinaryWriter(buffer))
                {
                    Write(writer, Seat); Write(writer, BodyRotation);
                    Write(writer, Eye); Write(writer, EyeRotation);
                    Write(writer, Table); Write(writer, TableRotation);
                    writer.Write(LampIntensity); writer.Write(LampRange);
                    Write(writer, Parent); Write(writer, Offset); writer.Write(Fov);
                    message.Payload = Convert.ToBase64String(buffer.GetBuffer(), 0, (int)buffer.Length);
                }
            }
            return message;
        }

        public static bool TryDecode(SceneEventState message, int session, int generation, int previous, out OuijaFrame frame)
        {
            frame = default;
            if (session <= 0 || generation <= 0 || message.SessionId != session || message.Generation != generation ||
                message.EventKind != Kind || message.SceneName != OuijaInput.Scene || message.EventSeq <= previous ||
                (message.Flags & ~(int)Bits.All) != 0) return false;
            frame.Flags = (Bits)message.Flags;
            if (!frame.Has(Bits.Seated))
                return message.Flags == 0 && message.IntValue == 0 && string.IsNullOrEmpty(message.Payload);
            if (message.Payload == null || message.Payload.Length != (ByteCount + 2) / 3 * 4 ||
                message.IntValue < 0 || message.IntValue > 4 || (message.IntValue != 0 && !frame.Has(Bits.Contact)) ||
                !PlayerPoseRules.Finite(message.FloatValue) || message.FloatValue < 0 || message.FloatValue > 1) return false;
            byte[] data;
            try { data = Convert.FromBase64String(message.Payload); }
            catch (FormatException) { return false; }
            if (data.Length != ByteCount) return false;
            using (var reader = new BinaryReader(new MemoryStream(data)))
            {
                frame.Seat = Vector(reader); frame.BodyRotation = Rotation(reader);
                frame.Eye = Vector(reader); frame.EyeRotation = Rotation(reader);
                frame.Table = Vector(reader); frame.TableRotation = Rotation(reader);
                frame.LampIntensity = reader.ReadSingle(); frame.LampRange = reader.ReadSingle();
                frame.Parent = Vector(reader); frame.Offset = Vector(reader); frame.Fov = reader.ReadSingle();
            }
            frame.Turn = message.IntValue;
            frame.Volume = message.FloatValue;
            return frame.Fov > 0 && frame.Fov < 180 && frame.Parent.sqrMagnitude < 1e10f &&
                   PlayerPoseRules.VectorValid(frame.Table, 100000f) && PlayerPoseRules.RotationValid(frame.TableRotation) &&
                   frame.LampIntensity >= 0 && frame.LampIntensity <= 10000 && frame.LampRange >= 0 && frame.LampRange <= 1000 &&
                   frame.Offset.sqrMagnitude < 1e6f && (frame.Seat - frame.Eye).sqrMagnitude < 100f &&
                   PlayerPoseRules.IsValid(new PlayerTransformState
                   {
                       PoseFlags = PlayerPoseFlags.Valid | PlayerPoseFlags.Seated, Position = frame.Seat,
                       Rotation = frame.BodyRotation, CameraPosition = frame.Eye, CameraRotation = frame.EyeRotation
                   });
        }

        private static void Write(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        private static void Write(BinaryWriter w, Quaternion q) { w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }
        private static Vector3 Vector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        private static Quaternion Rotation(BinaryReader r) => new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
}
