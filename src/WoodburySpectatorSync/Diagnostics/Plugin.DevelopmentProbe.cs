using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Coop;

namespace WoodburySpectatorSync
{
    public sealed partial class Plugin
    {
        private bool ProbeLive => _settings.ModeSetting.Value == Mode.CoopHost ?
            _coopHost.SessionStateLabel == "Live" && _coopHost.LastSnapshotAckGeneration == _coopHost.SessionGeneration : _coopClientCoordinator.SessionStateLabel == "Live";
        private bool _developmentFailed;
        private string _creditState = "";
        private void ObserveEndingProbe()
        {
            if (Environment.GetEnvironmentVariable("WSS_DEV_PROBE") != "1") return;
            var credits = UnityEngine.Object.FindObjectOfType<EndCreditsManager>();
            if (credits == null) { _creditState = ""; return; }
            string state = ""; foreach(var panel in credits.creditPanels) state += panel != null && panel.activeSelf ? "1" : "0";
            if (state != _creditState) { _creditState = state; _sessionLog?.Write("EndingParity role=" + (_settings.ModeSetting.Value == Mode.CoopHost ? "host" : "client") + " panels=" + state); }
        }
        private void ProbeCheck(bool ok, string name)
        {
            if (!ok) _developmentFailed = true;
            var line = "DevelopmentProbe " + (ok ? "PASS " : "FAIL ") + name;
            Logger.LogInfo(line); _sessionLog?.Write(line);
        }
        private static bool NativeCheckpointReady(string scene, int sequence)
        {
            if (!scene.StartsWith("CabinScene", StringComparison.Ordinal)) return true;
            var cabin = UnityEngine.Object.FindObjectOfType<CabinGameManager>();
            if (cabin == null) return false;
            if (scene == "CabinScene") return sequence == 0 || (cabin.carIsInParkingLot && cabin.currentPlayerState != CabinGameManager.PlayerState.Driving && cabin.currentPlayerState != CabinGameManager.PlayerState.TalkingDriving);
            string current = cabin.CurrentSequence.ToString();
            return sequence == 0 || (sequence == 2 && current == "HikerSequence") || (sequence == 3 && current == "HostAtDoor") || (sequence == 5 && current == "HostHittingDoor");
        }
        private IEnumerator WaitForProbeLive(string scene)
        {
            float end = Time.realtimeSinceStartup + 300;
            while (Time.realtimeSinceStartup < end && (SceneManager.GetActiveScene().name != scene || !ProbeLive)) yield return null;
            ProbeCheck(SceneManager.GetActiveScene().name == scene && ProbeLive, "live scene=" + scene);
            yield return new WaitForSecondsRealtime(5);
        }
        private IEnumerator RunDevelopmentProbe()
        {
            // Keep two rendered test instances from competing at uncapped FPS;
            // allow Unity's async loader a larger per-frame integration budget.
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30;
            Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.High;
            if (Environment.GetEnvironmentVariable("WSS_DEV_OUIJA") == "1") { yield return RunOuijaProbe(); yield break; }
            if (Environment.GetEnvironmentVariable("WSS_DEV_CARRY") == "1") { yield return RunCarryProbe(); yield break; }
            _vehicleProbe = Environment.GetEnvironmentVariable("WSS_DEV_VEHICLES") == "1";
            if (_vehicleProbe) { yield return RunVehicleProbe(); yield break; }
            if (_settings.ModeSetting.Value != Mode.CoopHost)
            {
                int lastGeneration = -1, nativeGeneration = -1; string lastScene = ""; float lastSeat = 0;
                while (true)
                {
                    if (ProbeLive && (lastGeneration != _coopClientCoordinator.SessionGeneration || lastScene != SceneManager.GetActiveScene().name))
                    {
                        lastGeneration = _coopClientCoordinator.SessionGeneration; lastScene = SceneManager.GetActiveScene().name;
                        ProbeCheck(true, "client-live scene=" + lastScene + " gen=" + lastGeneration + " entrySequence=" + CheckpointRuntime.EntrySequence + " fromMenu=" + CheckpointRuntime.EntryFromMenu);
                    }
                    if (LocalPassengerSeat.Active && Time.realtimeSinceStartup > lastSeat + 8)
                    { lastSeat = Time.realtimeSinceStartup; ProbeCheck(true, "client-seat scene=" + SceneManager.GetActiveScene().name + " seat=" + LocalPassengerSeat.Pose.SeatName); }
                    if (Environment.GetEnvironmentVariable("WSS_DEV_CHECKPOINTS") == "1" && ProbeLive && nativeGeneration != lastGeneration &&
                        CoopCheckpoint.Valid(lastScene, CheckpointRuntime.EntrySequence) && NativeCheckpointReady(lastScene, CheckpointRuntime.EntrySequence))
                    { nativeGeneration = lastGeneration; ProbeCheck(true, "client-native-checkpoint scene=" + lastScene + " sequence=" + CheckpointRuntime.EntrySequence); }
                    yield return null;
                }
            }
            yield return WaitForProbeLive("MainMenu");
            if (Environment.GetEnvironmentVariable("WSS_DEV_CHECKPOINTS") == "1")
            {
                foreach (var scene in new[] { "OfficeLayout", "ParkingLotScene", "RoadTripLoop", "Pizzeria", "CabinScene", "CabinSceneDark" })
                foreach (int sequence in scene == "CabinScene" ? new[] { 0, 6, 10, 15 } : scene == "CabinSceneDark" ? new[] { 0, 2, 3, 5 } : new[] { 0 })
                {
                    new CoopCheckpoint { Scene = scene, Sequence = sequence, SavedUtcTicks = DateTime.UtcNow.Ticks }.Save(_checkpoints.SavePath);
                    int before = _coopHost.SessionGeneration;
                    ProbeCheck(_checkpoints.Resume(), "checkpoint request scene=" + scene + " sequence=" + sequence);
                    float until = Time.realtimeSinceStartup + 300;
                    while (Time.realtimeSinceStartup < until && (_coopHost.SessionGeneration <= before || !ProbeLive)) yield return null;
                    ProbeCheck(_coopHost.SessionGeneration > before && ProbeLive && SceneManager.GetActiveScene().name == scene &&
                        CheckpointRuntime.EntrySequence == sequence && CheckpointRuntime.EntryFromMenu == 1,
                        "checkpoint loaded scene=" + scene + " sequence=" + sequence);
                    if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
                    until = Time.realtimeSinceStartup + 45;
                    while (Time.realtimeSinceStartup < until && !NativeCheckpointReady(scene, sequence)) yield return null;
                    ProbeCheck(NativeCheckpointReady(scene, sequence), "native checkpoint setup scene=" + scene + " sequence=" + sequence);
                    yield return new WaitForSecondsRealtime(10);
                }
                ProbeCheck(!_developmentFailed, "complete"); yield break;
            }
            PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, 1); SceneManager.LoadSceneAsync("OfficeLayout");
            yield return WaitForProbeLive("OfficeLayout");
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
            var camera = Camera.main;
            _developerMenu.SetOpen(true);
            ProbeCheck(_developerMenu.IsOpen && UI.DeveloperMenu.InputCaptured, "F5 menu captures input");
            string capture = Environment.GetEnvironmentVariable("WSS_CAPTURE_MENU");
            if (!string.IsNullOrEmpty(capture))
            {
                System.IO.Directory.CreateDirectory(capture);
                var screen = Type.GetType("UnityEngine.ScreenCapture, UnityEngine.ScreenCaptureModule");
                screen?.GetMethod("CaptureScreenshot", new[]{typeof(string),typeof(int)})?.Invoke(null,new object[]{System.IO.Path.Combine(capture,"developer-menu.png"),1});
                yield return new WaitForSecondsRealtime(1);
            }
            bool freecam = _developerMenu.SetFreecam(true);
            ProbeCheck(freecam && _developerMenu.Freecam && (camera == null || !camera.enabled), "freecam detaches");
            if (freecam && Camera.main != null) Camera.main.transform.position += new Vector3(2, 2, 2);
            ProbeCheck(CabinPlayerBodyPose.ResolveCamera(null) == camera, "freecam keeps network gameplay camera");
            yield return new WaitForSecondsRealtime(.5f);
            _developerMenu.SetFreecam(false); _developerMenu.SetOpen(false);
            ProbeCheck(!UI.DeveloperMenu.InputCaptured && !_developerMenu.Freecam && (camera == null || camera.enabled), "freecam restores");
            ProbeCheck(_checkpoints.Save() && _checkpoints.Saved.Scene == "OfficeLayout", "checkpoint saved Office");
            int generation = _coopHost.SessionGeneration;
            ProbeCheck(_checkpoints.Resume(), "checkpoint resume requested");
            float deadline = Time.realtimeSinceStartup + 300;
            while (Time.realtimeSinceStartup < deadline && (_coopHost.SessionGeneration <= generation || !ProbeLive)) yield return null;
            ProbeCheck(_coopHost.SessionGeneration > generation && ProbeLive, "same-scene checkpoint resumed with peer");
            if (Environment.GetEnvironmentVariable("WSS_DEV_FOCUS") == "1") { ProbeCheck(!_developmentFailed, "complete"); yield break; }
            foreach (var scene in new[] { "RoadTripLoop", "Pizzeria", "CabinScene" })
            {
                PlayerPrefs.SetInt(PlayerPrefKeys.START_SEQ, 0); PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, 1); SceneManager.LoadSceneAsync(scene);
                yield return WaitForProbeLive(scene);
                CoopVehiclePassengerSeat.SeatPose left, right;
                bool seats = CoopVehiclePassengerSeat.TryResolve("HOST", CoopVehiclePassengerSeat.SeatSide.Auto, out left) &&
                    CoopVehiclePassengerSeat.TryResolve("CLIENT", CoopVehiclePassengerSeat.SeatSide.Auto, out right) && Vector3.Distance(left.Position, right.Position) > .3f;
                ProbeCheck(seats, "distinct passenger seats scene=" + scene);
                ProbeCheck(_checkpoints.Save() && _checkpoints.Saved.Scene == scene, "checkpoint saved scene=" + scene);
            }
            foreach(int variant in new[]{1,2,3})
            {
                PlayerPrefs.SetInt(PlayerPrefKeys.START_SEQ, 5); PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, 1); SceneManager.LoadSceneAsync("CabinSceneDark");
                yield return WaitForProbeLive("CabinSceneDark");
                yield return new WaitForSecondsRealtime(8);
                bool caught = false;
                try { caught = _developerMenu.TriggerCatch(variant); } catch (Exception ex) { Logger.LogError("DevelopmentProbe native-catch exception " + ex); }
                ProbeCheck(caught, "native catch requested variant=" + variant);
                deadline = Time.realtimeSinceStartup + 40;
                bool dead = false;
                while (Time.realtimeSinceStartup < deadline && SceneManager.GetActiveScene().name != "MainMenu")
                { dead |= DeathManager.instance != null && DeathManager.instance.isDead; yield return null; }
                ProbeCheck(dead && SceneManager.GetActiveScene().name == "MainMenu", "native death returns to menu variant=" + variant);
                yield return WaitForProbeLive("MainMenu");
            }
            SceneManager.LoadSceneAsync("CreditsScene");
            yield return WaitForProbeLive("CreditsScene");
            var credits = UnityEngine.Object.FindObjectOfType<EndCreditsManager>();
            if (credits != null) { credits.waitTimeBetweenCredits = .8f; credits.waitTimeBeforeGameByRayllText = .8f; credits.pauseTimeBeforeThankYouText = .8f; credits.waitTimeAfterThankYouText = .8f; }
            deadline = Time.realtimeSinceStartup + 65;
            while(Time.realtimeSinceStartup < deadline && SceneManager.GetActiveScene().name != "MainMenu") yield return null;
            ProbeCheck(SceneManager.GetActiveScene().name == "MainMenu", "native credits complete and return to menu");
            yield return WaitForProbeLive("MainMenu");
            ProbeCheck(!_developmentFailed, "complete");
        }
    }
}
