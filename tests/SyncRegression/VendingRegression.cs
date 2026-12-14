using System;
using UnityEngine;
using WoodburySpectatorSync.Coop;
using WoodburySpectatorSync.Net;

static class VendingRegression
{
    public static void Run(Action<bool, string> expect)
    {
        string first = VendingCanKey.Create("OfficeLayout", 0, 3, 0);
        string second = VendingCanKey.Create("OfficeLayout", 0, 3, 1);
        expect(first != second && VendingCanKey.TryParse(second, "OfficeLayout", out int m, out int p, out int serial) &&
            m == 0 && p == 3 && serial == 1, "same drink retains separate identity after a second purchase");
        expect(VendingCanKey.TryParse(first, "Typing Shooter Final scene", out _, out _, out _),
            "additive typing scene keeps Office vending identities");
        expect(!VendingCanKey.TryParse(first, "Pizzeria", out _, out _, out _), "reject vending state from a previous world");
        expect(VendingCanKey.World("CabinScene") == null, "skip vending scans outside supported worlds");
        var can = new HoldableState
        {
            Path = second, SessionId = 7, Generation = 3, Active = true,
            Rotation = Quaternion.identity, GripRotation = Quaternion.identity, Scale = new Vector3(1, 1, 1)
        };
        RoundTrip(can, expect, "dispensed can on the floor");
        can.Holder = 1;
        can.Opened = true;
        RoundTrip(can, expect, "opened can in the shared hand");
        can.Holder = 0;
        RoundTrip(can, expect, "throw preserves open mesh and identity");
        can.Active = false;
        RoundTrip(can, expect, "retired can releases its replica");
        string last = VendingCanKey.Create("Pizzeria", VendingCanKey.MaxMachines - 1, VendingCanKey.MaxPrefabs - 1,
            VendingCanKey.MaxCans - 1);
        expect(VendingCanKey.TryParse(last, "Pizzeria", out _, out _, out _), "last valid vending identity");
        foreach (string invalid in new[] { "-1/0/0", "16/0/0", "0/64/0", "0/0/128", "0/0/01", "0/0", "0/0/0/0",
            "0/0/1\0", "0/0/+1", "0//1", "0/0/99999999999" })
            expect(!VendingCanKey.TryParse("Pizzeria/@vending/" + invalid, "Pizzeria", out _, out _, out _),
                "noncanonical or unbounded vending identity rejected");
    }

    private static void RoundTrip(HoldableState state, Action<bool, string> expect, string label)
    {
        expect(Protocol.TryParsePayload(Protocol.BuildHoldableState(state), out var message, out _) &&
            message is HoldableStateMessage can && can.State.Path == state.Path && can.State.Holder == state.Holder &&
            can.State.Opened == state.Opened && can.State.Active == state.Active, "vending packet round-trip for " + label);
    }
}
