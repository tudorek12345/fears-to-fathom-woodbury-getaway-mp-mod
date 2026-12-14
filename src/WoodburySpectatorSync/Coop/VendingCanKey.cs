using System;
using System.Globalization;

namespace WoodburySpectatorSync.Coop
{
    // Machine and prefab select a local vending asset. The host serial distinguishes
    // repeated purchases of the same drink after the can leaves the slot.
    internal static class VendingCanKey
    {
        internal const string Marker = "/@vending/";
        internal const int MaxCans = 128;
        internal const int MaxMachines = 16;
        internal const int MaxPrefabs = 64;

        internal static string World(string activeScene) =>
            SceneCatalog.HasOfficeWorld(activeScene) ? "OfficeLayout" : activeScene == "Pizzeria" ? "Pizzeria" : null;

        internal static string Create(string scene, int machine, int prefab, int serial) =>
            FormattableString.Invariant($"{scene}{Marker}{machine}/{prefab}/{serial}");

        internal static bool TryParse(string path, string activeScene, out int machine, out int prefab, out int serial)
        {
            machine = prefab = serial = -1;
            string world = World(activeScene);
            if (world == null || string.IsNullOrEmpty(path) || path.Length > 64 ||
                !path.StartsWith(world + Marker, StringComparison.Ordinal)) return false;
            string[] parts = path.Substring(world.Length + Marker.Length).Split('/');
            return parts.Length == 3 && Read(parts[0], MaxMachines, out machine) &&
                Read(parts[1], MaxPrefabs, out prefab) && Read(parts[2], MaxCans, out serial);
        }

        private static bool Read(string part, int limit, out int value)
        {
            value = -1;
            return int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 0 &&
                value < limit && part == value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
