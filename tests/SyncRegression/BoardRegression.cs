using System;
using UnityEngine;
using WoodburySpectatorSync.Coop;
using WoodburySpectatorSync.Net;

static class BoardRegression
{
    public static void Run(Action<bool, string> expect)
    {
        var input = new OuijaInput();
        var sample = OuijaInput.Sample(12, 3, 5, 1, 23, -42);
        expect(Protocol.TryParsePayload(Protocol.BuildSceneActionIntent(sample), out var message, out _) &&
               input.Accept(((SceneActionIntentMessage)message).State, 12, 3, 6, 1, 1f), "Ouija accepts an echoed live host frame");
        var axes = input.Read(1, 1.1f);
        expect(axes.x == 3 && axes.y == -3, "Ouija axes are bounded");
        expect(input.Read(2, 1.1f).sqrMagnitude == 0, "Ouija movement expires at a round change");
        expect(input.Read(1, 1.2f).sqrMagnitude == 0, "Ouija movement expires on silence");
        expect(!input.Accept(sample, 12, 3, 6, 1, 1f), "Ouija ignores duplicate input");
        input.Reset();
        expect(!input.Accept(sample, 13, 3, 6, 1, 1f), "Ouija ignores a different session");
        expect(!input.Accept(sample, 12, 4, 6, 1, 1f), "Ouija ignores an earlier scene generation");
        expect(!input.Accept(sample, 12, 3, 6, 0, 1f), "Ouija cannot move during a scripted segment");
        expect(!input.Accept(sample, 12, 3, 6, 2, 1f), "Ouija cannot replay the first question during a continuation");
        expect(!input.Accept(sample, 12, 3, 18, 1, 1f), "Ouija ignores a delayed input burst");
        expect(!input.Accept(sample, 12, 3, 4, 1, 1f), "Ouija ignores input ahead of the host");
        sample.IntValue = int.MinValue;
        expect(!input.Accept(sample, 12, 3, 6, 1, 1f), "Ouija rejects invalid X");
        sample.IntValue = 0; sample.FloatValue = float.NaN;
        expect(!input.Accept(sample, 12, 3, 6, 1, 1f), "Ouija rejects invalid Y");
        sample.FloatValue = 0; sample.SceneName = "OfficeLayout";
        expect(!input.Accept(sample, 12, 3, 6, 1, 1f), "Ouija rejects other scenes");

        var pose = new OuijaFrame
        {
            Flags = OuijaFrame.Bits.Seated | OuijaFrame.Bits.Contact | OuijaFrame.Bits.Drag | OuijaFrame.Bits.Lamp,
            Table = Vector3.up, TableRotation = Quaternion.identity, LampIntensity = 3.2f, LampRange = 1.5f,
            Turn = 2, Volume = .3f, Seat = Vector3.right, Eye = Vector3.up,
            BodyRotation = Quaternion.identity, EyeRotation = Quaternion.identity, Fov = 46,
            Parent = new Vector3(15, 2, 21), Offset = new Vector3(.012f, -.05f, 0)
        };
        var frame = pose.Encode(12, 3, 7);
        expect(Protocol.TryParsePayload(Protocol.BuildSceneEventState(frame), out message, out _) &&
               OuijaFrame.TryDecode(((SceneEventStateMessage)message).State, 12, 3, 6, out var decoded) &&
               decoded.Table.y == 1 && decoded.TableRotation.w == 1 && decoded.Has(OuijaFrame.Bits.Lamp) &&
               decoded.LampIntensity == pose.LampIntensity && decoded.LampRange == pose.LampRange && decoded.Fov == 46 && decoded.Offset.x == pose.Offset.x && decoded.Parent.z == pose.Parent.z &&
               decoded.Eye.y == 1 && decoded.BodyRotation.w == 1 && decoded.Volume == pose.Volume && decoded.Turn == 2,
               "Ouija table, lamp, camera, audio, moving parent and child offset converge in one frame");
        expect(!OuijaFrame.TryDecode(frame, 12, 3, 7, out _), "Ouija discards stale presentation");
        expect(!OuijaFrame.TryDecode(frame, 12, 4, 0, out _), "Ouija discards pre-reload presentation");
        frame.Payload = frame.Payload.Substring(1);
        expect(!OuijaFrame.TryDecode(frame, 12, 3, 0, out _), "Ouija rejects a truncated frame");
        frame.Payload = new string('*', frame.Payload.Length + 1);
        expect(!OuijaFrame.TryDecode(frame, 12, 3, 0, out _), "Ouija rejects malformed frame data");
        pose.LampIntensity = float.NaN;
        expect(!OuijaFrame.TryDecode(pose.Encode(12, 3, 8), 12, 3, 7, out _), "Ouija rejects a nonfinite lamp");
        pose.LampIntensity = 2;
        pose.TableRotation = default;
        expect(!OuijaFrame.TryDecode(pose.Encode(12, 3, 8), 12, 3, 7, out _), "Ouija rejects an invalid table rotation");
        pose.TableRotation = Quaternion.identity;
        pose.EyeRotation = default;
        expect(!OuijaFrame.TryDecode(pose.Encode(12, 3, 8), 12, 3, 7, out _), "Ouija rejects an invalid camera rotation");
        pose.EyeRotation = Quaternion.identity;
        pose.Offset = new Vector3(float.NaN, 0, 0);
        expect(!OuijaFrame.TryDecode(pose.Encode(12, 3, 8), 12, 3, 7, out _), "Ouija rejects a nonfinite planchette");
        var release = new OuijaFrame().Encode(12, 3, 9);
        expect(OuijaFrame.TryDecode(release, 12, 3, 8, out var stop) && !stop.Has(OuijaFrame.Bits.Seated),
               "Ouija explicitly releases the camera");
        release.Flags = (int)OuijaFrame.Bits.Contact;
        expect(!OuijaFrame.TryDecode(release, 12, 3, 8, out _), "Ouija rejects contact on release");
    }
}
