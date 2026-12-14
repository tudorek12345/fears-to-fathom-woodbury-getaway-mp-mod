using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodburySpectatorSync.Coop
{
    internal sealed class CheckpointRuntime : IDisposable
    {
        private readonly Func<bool> _authority;
        private readonly Action<string> _log;
        public readonly string SavePath;
        public string Status { get; private set; } = "No co-op checkpoint saved.";
        public CoopCheckpoint Saved { get; private set; }
        public static string EntryScene { get; private set; }
        public static int EntrySequence { get; private set; } = -1;
        public static int EntryFromMenu { get; private set; } = -1;
        private static readonly SceneEntryIntent PendingEntry = new SceneEntryIntent();
        public static void PrepareEntry(string scene, int sequence, int fromMenu)
            => PendingEntry.Stage(scene, sequence, fromMenu);
        public CheckpointRuntime(Func<bool> authority, Action<string> log)
        {
            _authority = authority; _log = log;
            SavePath = Environment.GetEnvironmentVariable("WSS_CHECKPOINT_PATH") ?? Path.Combine(BepInEx.Paths.ConfigPath, "WoodburyCoop", "checkpoint.dat");
            try { Saved = CoopCheckpoint.Load(SavePath); if (Saved != null) Status = "Resume: " + Saved.Label; }
            catch (Exception ex) { Status = "Checkpoint unavailable: " + ex.Message; }
            SceneManager.activeSceneChanged += SceneChanged;
        }
        private void SceneChanged(Scene before, Scene after)
        {
            SceneRuntimeRepairs.DeathVariant = 1;
            EntryScene = after.name;
            if (PendingEntry.Consume(after.name, out int sequence, out int fromMenu))
            {
                if (sequence >= 0) PlayerPrefs.SetInt(PlayerPrefKeys.START_SEQ, sequence);
                if (fromMenu >= 0) PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, fromMenu);
            }
            EntrySequence = PlayerPrefs.GetInt(PlayerPrefKeys.START_SEQ, -1);
            EntryFromMenu = PlayerPrefs.GetInt(PlayerPrefKeys.FROM_MENU, -1);
            _log?.Invoke("SceneEntry scene=" + after.name + " sequence=" + EntrySequence + " fromMenu=" + EntryFromMenu);
        }
        public CoopCheckpoint Current()
        {
            var scene = SceneManager.GetActiveScene().name;
            var cabin = UnityEngine.Object.FindObjectOfType<CabinGameManager>();
            var death = DeathManager.instance;
            if (death != null && (death.isDead || death.playerCaught || death.hostIsChasing || death.hostIsHaunting)) return null;
            var ending = UnityEngine.Object.FindObjectOfType<HostEndGame>();
            var current = CoopCheckpoint.Resolve(scene, cabin != null ? cabin.CurrentSequence.ToString() : "", ending != null ? ending.state.ToString() : "");
            // Native hide-and-seek setup briefly retains its arrival sequence enum.
            // Never offer an earlier checkpoint than the one this scene resumed.
            if (current != null && EntryScene == scene && EntryFromMenu == 1 && current.Sequence < EntrySequence && CoopCheckpoint.Valid(scene, EntrySequence))
                current = CoopCheckpoint.FromTarget(scene, EntrySequence);
            return current;
        }
        public bool Save()
        {
            if (!_authority()) return Fail("Only the active host can save the shared checkpoint.");
            var checkpoint = Current();
            if (checkpoint == null) return Fail("Save unavailable during menus, minigames or a chase/death.");
            try { checkpoint.Save(SavePath); Saved = checkpoint; Status = "Saved. Resumes at: " + checkpoint.Label; _log?.Invoke("Checkpoint saved scene=" + checkpoint.Scene + " sequence=" + checkpoint.Sequence + " label=" + checkpoint.Label); return true; }
            catch (Exception ex) { return Fail("Save failed: " + ex.Message); }
        }
        public bool Resume()
        {
            if (!_authority()) return Fail("Host a co-op session before resuming.");
            try
            {
                var checkpoint = CoopCheckpoint.Load(SavePath);
                if (checkpoint == null) return Fail("No co-op checkpoint saved.");
                PlayerPrefs.SetInt(PlayerPrefKeys.START_SEQ, checkpoint.Sequence);
                PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, 1);
                PrepareEntry(checkpoint.Scene, checkpoint.Sequence, 1);
                Time.timeScale = 1;
                SceneManager.LoadSceneAsync(checkpoint.Scene);
                Status = "Resuming: " + checkpoint.Label;
                _log?.Invoke("Checkpoint resume scene=" + checkpoint.Scene + " sequence=" + checkpoint.Sequence);
                return true;
            }
            catch (Exception ex) { return Fail("Resume failed: " + ex.Message); }
        }
        private bool Fail(string message) { Status = message; _log?.Invoke(message); return false; }
        public void Dispose() { SceneManager.activeSceneChanged -= SceneChanged; }
    }
}
