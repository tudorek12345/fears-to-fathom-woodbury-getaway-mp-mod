using System;
using UnityEngine;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    // Visible is an aggregate presence hint, not permission to enable every
    // renderer beneath a vehicle/NPC (including disabled masks and helper quads).
    internal sealed class NpcRendererVisibility : MonoBehaviour
    {
        private Renderer[] _renderers;
        private int _hierarchyCount, _layout;
        private float _nextLog;
        private static NpcRendererVisibility Resolve(Transform root)
        {
            var set = root.GetComponent<NpcRendererVisibility>() ?? root.gameObject.AddComponent<NpcRendererVisibility>();
            if (set._renderers == null || set._hierarchyCount != root.hierarchyCount) {
                set._hierarchyCount = root.hierarchyCount;
                set._renderers = root.GetComponentsInChildren<Renderer>(true);
                Array.Sort(set._renderers, (a,b) => string.CompareOrdinal(NetPath.GetPath(a.transform), NetPath.GetPath(b.transform)));
                int hash = 17;
                string rootPath = NetPath.GetPath(root);
                // Mike is reparented between the truck and the restaurant. The
                // inventory identity is relative to that actor, not its parent.
                foreach (var renderer in set._renderers) foreach (char c in NetPath.GetPath(renderer.transform).Substring(rootPath.Length) + ":" + renderer.GetType().FullName) unchecked { hash = hash * 31 + c; }
                set._layout = hash;
            }
            return set;
        }
        internal static void Capture(Transform root, ref NpcBrainState state)
        {
            var set = Resolve(root);
            if (set._renderers.Length > 512) throw new InvalidOperationException("NPC renderer inventory exceeds protocol limit: " + root.name);
            state.RendererLayout = set._layout;
            state.RendererEnabled = new byte[set._renderers.Length];
            for (int i=0;i<set._renderers.Length;i++) {
                state.RendererEnabled[i] = (byte)(set._renderers[i] != null && set._renderers[i].enabled ? 1 : 0);
                unchecked { state.StateHash = state.StateHash * 31 + state.RendererEnabled[i]; }
            }
        }
        internal static bool Apply(Transform root, NpcBrainState state)
        {
            var set = Resolve(root);
            if (state.RendererEnabled == null || state.RendererEnabled.Length != set._renderers.Length || state.RendererLayout != set._layout) {
                if (Time.realtimeSinceStartup >= set._nextLog) { set._nextLog = Time.realtimeSinceStartup + 10; Debug.LogWarning("NpcRendererParity FAIL id=" + state.NpcId + " count=" + set._renderers.Length + "/" + (state.RendererEnabled == null ? -1 : state.RendererEnabled.Length) + " layout=" + set._layout + "/" + state.RendererLayout); }
                return false;
            }
            for (int i=0;i<set._renderers.Length;i++) if (set._renderers[i] != null) set._renderers[i].enabled = state.RendererEnabled[i] != 0;
            if ((Environment.GetEnvironmentVariable("WSS_DEV_VEHICLES") == "1" || Environment.GetEnvironmentVariable("WSS_PARITY_PROBE") == "1") && Time.realtimeSinceStartup >= set._nextLog) {
                set._nextLog = Time.realtimeSinceStartup + 10;
                Debug.Log("NpcRendererParity PASS id=" + state.NpcId + " count=" + set._renderers.Length + " layout=" + set._layout);
            }
            return true;
        }
    }
}
