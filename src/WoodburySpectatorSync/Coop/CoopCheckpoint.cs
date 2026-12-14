using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WoodburySpectatorSync.Coop
{
    // Scene entry preferences are one-shot inputs, not live story state. Keep the
    // requested values in this process until activation, even if native code or
    // another local game instance consumes the shared PlayerPrefs meanwhile.
    internal sealed class SceneEntryIntent
    {
        private string _scene;
        private int _sequence, _fromMenu;
        public void Stage(string scene, int sequence, int fromMenu)
        { _scene = scene; _sequence = sequence; _fromMenu = fromMenu; }
        public bool Consume(string scene, out int sequence, out int fromMenu)
        {
            sequence = _sequence; fromMenu = _fromMenu;
            if (string.IsNullOrEmpty(_scene) || _scene != scene) return false;
            _scene = null; return true;
        }
    }

    internal sealed class CoopCheckpoint
    {
        public string Scene, Label;
        public int Sequence;
        public long SavedUtcTicks;
        public static CoopCheckpoint Resolve(string scene, string sequence, string endingState = "")
        {
            int start = 0; string label;
            switch (scene)
            {
                case "OfficeLayout": label = "Office arrival"; break;
                case "ParkingLotScene": label = "Parking lot arrival"; break;
                case "RoadTripLoop": label = "Road trip start"; break;
                case "Pizzeria": label = "Moe's Pizzeria arrival"; break;
                case "CabinScene":
                    if (sequence == "PlayingHidenSeek") { start = 15; label = "Hide and seek"; }
                    else if (sequence == "PickingBoardGame" || sequence == "PlayingJenga" || sequence == "GoingToPlayOuija" || sequence == "PlayingOuija" || sequence == "Eating") { start = 10; label = "Board game / oven started"; }
                    else if (sequence == "StartAfterShower" || sequence == "Fishing" || sequence == "Cooking") { start = 6; label = "After shower / fishing"; }
                    else label = "Welcome to Woodbury";
                    break;
                case "CabinSceneDark":
                    if (endingState.IndexOf("Basement", StringComparison.OrdinalIgnoreCase) >= 0 || endingState.IndexOf("Bedroom", StringComparison.OrdinalIgnoreCase) >= 0 || endingState.IndexOf("Chas", StringComparison.OrdinalIgnoreCase) >= 0) { start = 5; label = "Host in basement"; }
                    else if (sequence == "HostAtDoor" || sequence == "HostHittingDoor") { start = 3; label = "Rick at the door"; }
                    else if (sequence == "HikerSequence") { start = 2; label = "Someone at the door"; }
                    else label = "Midnight";
                    break;
                default: return null;
            }
            return new CoopCheckpoint { Scene = scene, Sequence = start, Label = label, SavedUtcTicks = DateTime.UtcNow.Ticks };
        }
        public static bool Valid(string scene, int sequence) =>
            scene == "CabinScene" ? sequence == 0 || sequence == 6 || sequence == 10 || sequence == 15 :
            scene == "CabinSceneDark" ? sequence == 0 || sequence == 2 || sequence == 3 || sequence == 5 :
            sequence == 0 && (scene == "OfficeLayout" || scene == "ParkingLotScene" || scene == "RoadTripLoop" || scene == "Pizzeria");

        public static CoopCheckpoint FromTarget(string scene, int sequence)
        {
            if (!Valid(scene, sequence)) return null;
            return Resolve(scene, sequence == 15 ? "PlayingHidenSeek" : sequence == 10 ? "PickingBoardGame" : sequence == 6 ? "Fishing" : sequence == 2 ? "HikerSequence" : sequence == 3 ? "HostAtDoor" : "", sequence == 5 ? "Basement" : "");
        }

        public void Save(string path)
        {
            if (!Valid(Scene, Sequence)) throw new InvalidDataException("Unsupported checkpoint");
            string payload = "WOODBURY-COOP-1\n" + Scene + "\n" + Sequence + "\n" + SavedUtcTicks + "\n";
            string text = payload + Digest(payload);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temporary = path + ".tmp";
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            { byte[] bytes = Encoding.UTF8.GetBytes(text); file.Write(bytes, 0, bytes.Length); file.Flush(true); }
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
        }
        public static CoopCheckpoint Load(string path)
        {
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 1024) throw new InvalidDataException("Checkpoint too large");
            string text = File.ReadAllText(path, Encoding.UTF8); var lines = text.Split('\n');
            if (lines.Length != 5 || lines[0] != "WOODBURY-COOP-1" || !int.TryParse(lines[2], out int seq) ||
                !long.TryParse(lines[3], out long ticks) || ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks || !Valid(lines[1], seq))
                throw new InvalidDataException("Invalid checkpoint");
            string payload = string.Join("\n", lines, 0, 4) + "\n";
            if (lines[4] != Digest(payload)) throw new InvalidDataException("Checkpoint checksum mismatch");
            var result = FromTarget(lines[1], seq);
            result.SavedUtcTicks = ticks; return result;
        }
        private static string Digest(string value)
        { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", ""); }
    }
}
