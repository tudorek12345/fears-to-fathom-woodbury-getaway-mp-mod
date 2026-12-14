using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace WoodburySpectatorSync.Coop
{
    // Opt-in measurements only; no timestamp, allocation or scene lookup in normal play.
    internal static class SyncStageProfile
    {
        internal static bool Enabled;
        private static long _last;
        private static readonly Dictionary<string, List<double>> Samples = new Dictionary<string, List<double>>();
        internal static void Reset() { Samples.Clear(); }
        internal static void Begin() { if (Enabled) _last = Stopwatch.GetTimestamp(); }
        internal static void Mark(string stage)
        {
            if (!Enabled) return;
            long now = Stopwatch.GetTimestamp();
            if (!Samples.TryGetValue(stage, out var values)) Samples[stage] = values = new List<double>();
            if (values.Count < 3000) values.Add((now - _last) * 1000.0 / Stopwatch.Frequency);
            _last = now;
        }
        internal static void Report(Action<string> log)
        {
            foreach (var pair in Samples.OrderByDescending(x => x.Value.Average())) {
                pair.Value.Sort();
                log("stage=" + pair.Key + " meanMs=" + pair.Value.Average().ToString("F2") + " p95Ms=" + pair.Value[Math.Min(pair.Value.Count - 1, (int)(pair.Value.Count * .95))].ToString("F2"));
            }
        }
    }
}
