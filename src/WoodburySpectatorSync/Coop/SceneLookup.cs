using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodburySpectatorSync.Coop
{
    internal static class SceneLookup
    {
        private static readonly BatchLookupCache Cache = new BatchLookupCache();
        private static float _nextReport;
        public static IDisposable Begin() => Cache.Begin();
        public static void Invalidate() => Cache.Invalidate();
        public static T First<T>() where T : UnityEngine.Object => Cache.Get(() => UnityEngine.Object.FindObjectOfType<T>());
        public static T[] All<T>() where T : UnityEngine.Object => Cache.Get(() => UnityEngine.Object.FindObjectsOfType<T>());
        private sealed class OrderedSceneComponents<T> where T : Component { internal List<T> Items; }
        // Include inactive props, but never prefab assets. Sort once per transaction,
        // not once for every scalar field in a prop snapshot.
        public static List<T> OrderedScene<T>() where T : Component => Cache.Get(() => {
            var scene = SceneManager.GetActiveScene();
            var keyed = new List<KeyValuePair<string,T>>();
            foreach (var item in Resources.FindObjectsOfTypeAll<T>())
                if (item != null && item.gameObject.scene == scene)
                    keyed.Add(new KeyValuePair<string,T>(NetPath.GetPath(item.transform), item));
            keyed.Sort((a,b) => string.CompareOrdinal(a.Key,b.Key));
            var items = new List<T>(keyed.Count);
            foreach (var pair in keyed) items.Add(pair.Value);
            return new OrderedSceneComponents<T> { Items = items };
        }).Items;
        public static void Report(Action<string> log)
        {
            if (Environment.GetEnvironmentVariable("WSS_PARITY_PROBE") != "1" || Time.unscaledTime < _nextReport) return;
            _nextReport = Time.unscaledTime + 10f;
            log?.Invoke("SceneLookup requests=" + Cache.Requests + " searches=" + Cache.Searches + " reused=" + (Cache.Requests - Cache.Searches));
        }
    }
}
