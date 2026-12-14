using UnityEngine;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    internal static class NpcVehicleAttachment
    {
        internal static void Capture(Transform actor, ref NpcBrainState state)
        {
            state.AttachmentPath = actor.parent != null ? NetPath.GetPath(actor.parent) : string.Empty;
            state.AttachmentPosition = actor.localPosition;
            state.AttachmentRotation = actor.localRotation;
            for (var parent = actor.parent; parent != null; parent = parent.parent) {
                if (parent.GetComponent<MikeTruckInLoopScene>() == null && parent.GetComponent<MikeDrivingInPizzeriaScene>() == null && parent.GetComponent<TruckController>() == null) continue;
                state.VehicleAttached = true;
                return;
            }
        }
        internal static bool Apply(Transform actor, NpcBrainState state, out bool relative)
        {
            relative = false;
            var parent = string.IsNullOrEmpty(state.AttachmentPath) ? null : NetPath.FindByPath(state.AttachmentPath);
            if (!string.IsNullOrEmpty(state.AttachmentPath) && parent == null) return false;
            if (parent == actor || (parent != null && parent.IsChildOf(actor))) return false;
            if (actor.parent != parent) { actor.SetParent(parent, false); NetPath.InvalidateCache(); }
            if (!state.VehicleAttached) return true;
            relative = true;
            actor.localPosition = state.AttachmentPosition;
            actor.localRotation = state.AttachmentRotation;
            return true;
        }
    }
}
