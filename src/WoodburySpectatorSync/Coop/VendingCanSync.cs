using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace WoodburySpectatorSync.Coop
{
    // Both native drop coroutines instantiate a SodaPickable. Only DropCanToSlot
    // retains currentSodaCan, and the next purchase replaces that reference.
    // The host discovers both kinds. The holdable stream owns every later pose.
    internal sealed class VendingCanSync
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo Open = typeof(SodaPickable).GetField("isOpen", Fields);
        private static readonly FieldInfo OpenMesh = typeof(SodaPickable).GetField("openMesh", Fields);
        private static readonly FieldInfo Filter = typeof(SodaPickable).GetField("meshFilter", Fields);
        private readonly HashSet<SodaPickable> _registered = new HashSet<SodaPickable>();
        private readonly Dictionary<int, (string Path, SodaPickable Item)> _replicas =
            new Dictionary<int, (string, SodaPickable)>();
        private VendingMachineManager[] _machines;
        private GameObject _staging;
        private float _nextScan;

        internal static bool IsPath(string path) =>
            !string.IsNullOrEmpty(path) && path.IndexOf(VendingCanKey.Marker, StringComparison.Ordinal) >= 0;

        internal static bool IsDispensed(Holdable item) =>
            item is SodaPickable && item != null && item.name.EndsWith("(Clone)", StringComparison.Ordinal) &&
            VendingCanKey.World(item.gameObject.scene.name) != null;

        internal static bool IsOpen(Holdable item) =>
            item is SodaPickable && item != null && Open?.GetValue(item) is bool opened && opened;

        internal static void ApplyOpen(Holdable item, bool opened)
        {
            // Opening is irreversible for this can. Skip the native OpenCan method,
            // which also mutates consumption state and plays local sound.
            if (!opened || !(item is SodaPickable) || item == null) return;
            var filter = Filter?.GetValue(item) as MeshFilter;
            var mesh = OpenMesh?.GetValue(item) as Mesh;
            if (filter != null && mesh != null && filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        }

        internal void Discover(Action<string, Holdable> register)
        {
            string world = VendingCanKey.World(SceneManager.GetActiveScene().name);
            if (world == null || Time.realtimeSinceStartup < _nextScan || _registered.Count >= VendingCanKey.MaxCans)
                return;
            _nextScan = Time.realtimeSinceStartup + 0.4f;
            if (_machines == null || _machines.Length == 0) _machines = VendingMachineSceneSync.MachinesInWorld(world);
            if (_machines.Length == 0) return;
            foreach (var can in SceneLookup.All<SodaPickable>())
            {
                if (_registered.Count >= VendingCanKey.MaxCans) break;
                if (!IsDispensed(can) || _registered.Contains(can) || can.gameObject.scene.name != world) continue;
                if (!TryMatchPrefab(can, out int machine, out int prefab)) continue;
                register(VendingCanKey.Create(world, machine, prefab, _registered.Count), can);
                _registered.Add(can);
            }
        }

        private bool TryMatchPrefab(SodaPickable can, out int machine, out int prefab)
        {
            // Both Pizzeria machines reference the same six prefabs in the same
            // order. The machine selects a catalogue, not a physical attachment.
            string name = can.name;
            for (machine = 0; machine < _machines.Length && machine < VendingCanKey.MaxMachines; machine++)
            {
                if (_machines[machine] == null) continue;
                var prefabs = VendingMachineSceneSync.CanPrefabs(_machines[machine]);
                if (prefabs == null) continue;
                for (prefab = 0; prefab < prefabs.Length && prefab < VendingCanKey.MaxPrefabs; prefab++)
                    if (prefabs[prefab] != null && name == prefabs[prefab].name + "(Clone)") return true;
            }
            prefab = -1;
            return false;
        }

        internal Holdable Resolve(string path, bool active)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (!VendingCanKey.TryParse(path, scene, out int machine, out int prefab, out int serial)) return null;
            if (_replicas.TryGetValue(serial, out var existing))
            {
                if (existing.Path != path) return null;
                if (existing.Item != null) return existing.Item;
            }
            if (!active) return null;
            if (_machines == null || _machines.Length == 0)
                _machines = VendingMachineSceneSync.MachinesInWorld(VendingCanKey.World(scene));
            if (machine >= _machines.Length || _machines[machine] == null) return null;
            var prefabs = VendingMachineSceneSync.CanPrefabs(_machines[machine]);
            if (prefabs == null || prefab >= prefabs.Length || prefabs[prefab] == null ||
                prefabs[prefab].GetComponent<SodaPickable>() == null) return null;

            // Instantiate only a local vending prefab under an inactive parent. Its
            // native controls, audio, animator and physics never drive the replica.
            if (_staging == null)
            {
                _staging = new GameObject("CoopVendingStaging");
                _staging.SetActive(false);
                SceneManager.MoveGameObjectToScene(_staging, _machines[machine].gameObject.scene);
            }
            var clone = Object.Instantiate(prefabs[prefab], _staging.transform, false);
            clone.SetActive(false);
            foreach (var behaviour in clone.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled = false;
            foreach (var body in clone.GetComponentsInChildren<Rigidbody>(true))
            {
                body.useGravity = false;
                body.isKinematic = true;
            }
            // Retain a raycast target for routed interaction without solid contacts.
            foreach (var collider in clone.GetComponentsInChildren<Collider>(true))
            {
                if (collider is MeshCollider mesh && !mesh.convex) collider.enabled = false;
                else collider.isTrigger = true;
            }
            clone.transform.SetParent(null, false);
            var item = clone.GetComponent<SodaPickable>();
            _replicas[serial] = (path, item);
            return item;
        }

        internal void Clear()
        {
            foreach (var replica in _replicas.Values)
            {
                if (replica.Item == null) continue;
                replica.Item.gameObject.SetActive(false);
                Object.Destroy(replica.Item.gameObject);
            }
            if (_staging != null) Object.Destroy(_staging);
            _staging = null;
            _replicas.Clear();
            _registered.Clear();
            _machines = null;
            _nextScan = 0f;
        }
    }
}
