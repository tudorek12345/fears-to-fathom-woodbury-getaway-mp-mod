using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    // One instance per coordinator. Resolve authored items at scene activation, before
    // Start can put them in a hand, under a vehicle or in an inactive container.
    internal sealed class HoldableSync
    {
        internal static readonly int IgnoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
        private readonly Dictionary<string, Holdable> _items = new Dictionary<string, Holdable>(StringComparer.Ordinal);
        private readonly Dictionary<Holdable, string> _keys = new Dictionary<Holdable, string>();
        private readonly Dictionary<string, HoldableState> _carried = new Dictionary<string, HoldableState>();
        private readonly VendingCanSync _vending = new VendingCanSync();
        private readonly Dictionary<string, (Holdable[] Pool, int Index, Holdable Prefab)> _slots =
            new Dictionary<string, (Holdable[], int, Holdable)>(StringComparer.Ordinal);
        private int _sceneHandle = -1;

        internal void Reset(Scene scene)
        {
            if (scene.name == "Typing Shooter Final scene")
            {
                var office = SceneManager.GetSceneByName("OfficeLayout");
                if (office.IsValid() && office.isLoaded) scene = office;
            }
            if (scene.handle == _sceneHandle && scene.isLoaded) return;
            _sceneHandle = scene.handle;
            _items.Clear();
            _keys.Clear();
            _carried.Clear();
            _slots.Clear();
            _vending.Clear();
            if (!scene.IsValid() || !scene.isLoaded) return;
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                foreach (var item in root.GetComponentsInChildren<Holdable>(true))
                {
                    if (item == null || VendingCanSync.IsDispensed(item)) continue;
                    // Count only siblings of the same name. Role-specific cameras and
                    // helpers can otherwise shift every subsequent sibling index.
                    string key = "";
                    for (var t = item.transform; t != null; t = t.parent)
                    {
                        int ordinal = 0;
                        if (t.parent == null)
                        {
                            foreach (var other in roots)
                            {
                                if (other == root) break;
                                if (other.name == t.name) ordinal++;
                            }
                        }
                        else for (int i = 0; i < t.GetSiblingIndex(); i++)
                            if (t.parent.GetChild(i).name == t.name) ordinal++;
                        key = "/" + Uri.EscapeDataString(t.name) + "[" + ordinal + "]" + key;
                    }
                    Register(scene.name + "/@item" + key + "/" + item.GetType().Name, item);
                }
            }
            if (scene.name != "OfficeLayout") return;
            IndexDispenser<CupDispenser>("coffeeCup", "coffeeInstances");
            IndexDispenser<LidDispenser>("lid", "lidInstances");
            IndexDispenser<CreamerDispenser>("creamer", "creamerInstances");
            IndexDispenser<CoffeePodDispenser>("pod", "podInstances");
            IndexDispenser<StickDispenser>("stick", "stickInstances");
            IndexDispenser<StickDespenser>("stick", "stickInstances");
            IndexDispenser<TeaDispenser>("tea", "teaInstances");
        }

        // The native dispensers reuse five prefab slots. Track the slot, never
        // the transient clone name or the hand that it happens to be under.
        private void IndexDispenser<T>(string source, string slots) where T : Component
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var dispensers = UnityEngine.Object.FindObjectsOfType<T>(true);
            Array.Sort(dispensers, (a, b) => string.CompareOrdinal(NetPath.GetPath(a.transform), NetPath.GetPath(b.transform)));
            for (int d = 0; d < dispensers.Length; d++)
            {
                var prefab = typeof(T).GetField(source, flags)?.GetValue(dispensers[d]) as Holdable;
                var pool = typeof(T).GetField(slots, flags)?.GetValue(dispensers[d]) as Holdable[];
                if (prefab == null || pool == null) continue;
                for (int i = 0; i < Math.Min(5, pool.Length); i++)
                    _slots[$"OfficeLayout/@item/{typeof(T).Name}/{d}/{i}"] = (pool, i, prefab);
            }
        }

        private void Register(string key, Holdable item)
        {
            if (_keys.ContainsKey(item)) return;
            _items[key] = item;
            _keys[item] = key;
        }

        internal string Path(Transform target)
        {
            var item = target.GetComponent<Holdable>();
            return item != null && _keys.TryGetValue(item, out var key) ? key : NetPath.GetPath(target);
        }

        internal Transform ResolveInteraction(string path)
        {
            if (_items.TryGetValue(path, out var item)) return item != null ? item.transform : null;
            if (path.Contains("/@item/") || VendingCanSync.IsPath(path)) return null;
            var target = NetPath.FindByPath(path);
            // Never route a click through a guessed duplicate or a stale cached path.
            return target != null && NetPath.GetPath(target) == path ? target : null;
        }

        internal bool Owns(Transform target)
        {
            var item = target.GetComponentInParent<Holdable>(true);
            return item != null && _keys.ContainsKey(item);
        }

        internal void Emit(int session, int generation, Dictionary<string, HoldableState> sent, CoopServer server)
        {
            _vending.Discover(Register);
            foreach (var slot in _slots)
            {
                var spawned = slot.Value.Pool[slot.Value.Index];
                if (spawned != null && !_keys.ContainsKey(spawned)) Register(slot.Key, spawned);
            }
            var player = PlayerController.GetInstance();
            var right = player != null ? player.GetHoldingObject() : null;
            var left = player != null ? player.GetHoldingObjectLeft() : null;
            foreach (var entry in _items)
            {
                var item = entry.Value;
                var state = new HoldableState {
                    SessionId = session, Generation = generation, Path = entry.Key,
                    Rotation = Quaternion.identity, GripRotation = Quaternion.identity, Scale = Vector3.one
                };
                if (item != null && item.gameObject.activeInHierarchy)
                {
                    var t = item.transform;
                    state.Active = true;
                    state.Position = t.position;
                    state.Rotation = t.rotation;
                    state.Scale = t.lossyScale;
                    state.Layer = (byte)item.gameObject.layer;
                    state.Holder = item == right ? (byte)1 : item == left ? (byte)2 : (byte)0;
                    if (state.Holder != 0) state.GripRotation = t.localRotation;
                    if (item is CoffeeCup cup) state.CupVisuals = CupPresentation.Capture(cup);
                    if (item is SodaPickable) state.Opened = VendingCanSync.IsOpen(item);
                }
                // A destroyed/consumed item retains its ID as an inactive snapshot entry.
                if (sent.TryGetValue(entry.Key, out var last) && !Changed(last, state)) continue;
                sent[entry.Key] = state;
                server.Enqueue(new HoldableStateMessage(state));
            }
        }

        private static bool Changed(HoldableState a, HoldableState b) =>
            a.SessionId != b.SessionId || a.Generation != b.Generation || a.Active != b.Active ||
            a.Holder != b.Holder || a.Layer != b.Layer || a.CupVisuals != b.CupVisuals || a.Opened != b.Opened ||
            (a.Scale - b.Scale).sqrMagnitude > 0.00000001f || (a.Position - b.Position).sqrMagnitude > 0.0001f ||
            Quaternion.Angle(a.Rotation, b.Rotation) > 0.5f || Quaternion.Angle(a.GripRotation, b.GripRotation) > 0.5f;

        internal bool Apply(HoldableState state)
        {
            _items.TryGetValue(state.Path, out var item);
            if (item == null && state.Active && _slots.TryGetValue(state.Path, out var slot) && slot.Prefab != null)
            {
                item = slot.Pool[slot.Index];
                if (item == null)
                {
                    item = UnityEngine.Object.Instantiate(slot.Prefab);
                    slot.Pool[slot.Index] = item;
                    item.enabled = false;
                }
                Register(state.Path, item);
            }
            if (item == null && VendingCanSync.IsPath(state.Path))
            {
                item = _vending.Resolve(state.Path, state.Active);
                if (item != null) Register(state.Path, item);
            }
            if (state.Holder == 0) _carried.Remove(state.Path);
            if (item == null) return !state.Active;
            var go = item.gameObject;
            if (!state.Active)
            {
                if (go.activeSelf) go.SetActive(false);
                return true;
            }
            var t = item.transform;
            // Do not parent game props beneath a proxy that is destroyed on disconnect.
            if (t.parent != null && (state.Holder != 0 || !t.parent.gameObject.activeInHierarchy))
                t.SetParent(null, true);
            if (!go.activeSelf) go.SetActive(true);
            var body = item.GetComponent<Rigidbody>();
            if (body != null) body.isKinematic = true;
            go.layer = state.Holder == 0 ? state.Layer : IgnoreRaycast;
            var parent = t.parent == null ? Vector3.one : t.parent.lossyScale;
            t.localScale = new Vector3(Relative(state.Scale.x, parent.x), Relative(state.Scale.y, parent.y), Relative(state.Scale.z, parent.z));
            t.SetPositionAndRotation(state.Position, state.Rotation);
            if (item is CoffeeCup cup) CupPresentation.Apply(cup, state.CupVisuals);
            if (item is SodaPickable) VendingCanSync.ApplyOpen(item, state.Opened);
            if (state.Holder != 0) _carried[state.Path] = state;
            return true;
        }

        private static float Relative(float value, float parent) => Mathf.Abs(parent) < 0.00001f ? value : value / parent;

        internal void FollowHands(RemotePlayerProxy proxy)
        {
            if (proxy == null) return;
            foreach (var pair in _carried)
            {
                if (!_items.TryGetValue(pair.Key, out var item) || item == null) continue;
                var state = pair.Value;
                if (proxy.TryGetGrip(state.Holder == 2, out var center, out var rotation))
                    item.transform.SetPositionAndRotation(center, rotation * state.GripRotation);
            }
        }

        internal bool IsCarried(Holdable item) => item != null && _keys.TryGetValue(item, out var path) && _carried.ContainsKey(path);

        // These are visual state only. Calling Clicked or SetForUse on the guest
        // would consume an ingredient a second time and trigger story callbacks.
        private static class CupPresentation
        {
            private static readonly FieldInfo Water = Field("waterMesh"), Fill = Field("coffeeFillObject"),
                Lid = Field("lid"), Smoke = Field("smoke");
            private static FieldInfo Field(string name) => typeof(CoffeeCup).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            private static GameObject Get(FieldInfo field, CoffeeCup cup) => field?.GetValue(cup) as GameObject;
            internal static byte Capture(CoffeeCup cup)
            {
                int bits = (int)cup.coffeeItem;
                if (Water?.GetValue(cup) is MeshRenderer water && water.enabled) bits |= 16;
                if (Get(Fill, cup)?.activeSelf == true) bits |= 32;
                if (Get(Lid, cup)?.activeSelf == true) bits |= 64;
                if (Get(Smoke, cup)?.activeSelf == true) bits |= 128;
                return (byte)bits;
            }

            internal static void Apply(CoffeeCup cup, byte bits)
            {
                cup.coffeeItem = (ICoffeeSequenceItem.CoffeeItem)(bits & 15);
                if (Water?.GetValue(cup) is MeshRenderer water) water.enabled = (bits & 16) != 0;
                Get(Fill, cup)?.SetActive((bits & 32) != 0);
                Get(Lid, cup)?.SetActive((bits & 64) != 0);
                Get(Smoke, cup)?.SetActive((bits & 128) != 0);
            }
        }
    }
}
