using System;
using System.Linq;
using UnityEngine;
using WoodburySpectatorSync.Net;

internal static class InteractionRegression
{
    internal static void Run(Action<bool, string> expect)
    {
        const string key = "OfficeLayout/@item/Counter[0]/Lid[2]/Lid";
        var click = new InteractRequestMessage(1, key, 0, 7, 3);
        byte[] request = Protocol.BuildInteractRequest(click);
        expect(Protocol.TryParsePayload(request, out var decoded, out _) &&
            decoded is InteractRequestMessage msg && msg.Matches(7, 3) && msg.TargetPath == key, "routed click round trip");
        expect(!click.Matches(7, 4) && !click.Matches(8, 3), "reject previous scene/session click");
        expect(!Protocol.TryParsePayload(Protocol.BuildInteractRequest(new InteractRequestMessage(0, key, 0, 7, 3)), out _, out _),
            "ignore client spoofing host");
        expect(!Protocol.TryParsePayload(Protocol.BuildInteractRequest(new InteractRequestMessage(1, key, 4, 7, 3)), out _, out _),
            "unknown interaction type");
        var state = new HoldableState {
            Path = key, SessionId = 7, Generation = 3, Holder = 2,
            Position = new Vector3(3, 5, 9), Scale = new Vector3(.02f, .03f, .05f), Rotation = Quaternion.identity,
            GripRotation = new Quaternion(0, 0, .6f, .8f), Active = true, Layer = 9, CupVisuals = 0x46, Opened = true
        };
        var packet = Protocol.BuildHoldableState(state);
        expect(Protocol.TryParsePayload(packet, out var item, out _) && item is HoldableStateMessage received &&
            received.State.Equals(state), "holdable transform, grip, layer and visuals round trip");
        foreach (var bytes in new[] { request, packet })
        {
            for (int i = 0; i < bytes.Length; i++)
                expect(!Protocol.TryParsePayload(bytes.Take(i).ToArray(), out _, out _), "reject truncated interaction " + i);
            expect(!Protocol.TryParsePayload(bytes.Concat(new byte[] { 1 }).ToArray(), out _, out _), "extra interaction bytes");
        }
        bool Reject(HoldableState invalid) => !Protocol.TryParsePayload(Protocol.BuildHoldableState(invalid), out _, out _);
        state.Active = false;
        expect(Reject(state), "inactive item cannot be carried");
        state.Holder = 0;
        expect(!Reject(state), "consumed item tombstone");
        state.Active = true;
        state.Holder = 3;
        expect(Reject(state), "invalid hand");
        state.Holder = 1;
        state.Layer = 32;
        expect(Reject(state), "invalid Unity layer");
        state.Layer = 0;
        state.GripRotation = new Quaternion();
        expect(Reject(state), "invalid grip rotation");
        state.GripRotation = Quaternion.identity;
        state.Scale.y = float.NaN;
        expect(Reject(state), "non-finite prop scale");
    }
}
