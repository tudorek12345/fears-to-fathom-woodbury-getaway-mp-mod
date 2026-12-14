using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Coop;

namespace WoodburySpectatorSync
{
    public sealed partial class Plugin
    {
        private bool _vehicleProbe, _vehicleMeasure;
        private double _vehicleCoordinatorMs;
        private readonly List<double> _vehicleFrames = new List<double>(), _vehiclePluginTimes = new List<double>(), _vehicleCoordinatorTimes = new List<double>();
        private long VehicleProfileTick() => _vehicleProbe ? Stopwatch.GetTimestamp() : 0;
        private static double VehicleElapsed(long start) => start == 0 ? 0 : (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        private void VehicleCoordinatorTime(long start) { if (start != 0) _vehicleCoordinatorMs = VehicleElapsed(start); }
        private void VehicleProfileFrame(long start)
        {
            if (!_vehicleMeasure || _vehicleFrames.Count >= 3000) return;
            _vehicleFrames.Add(Time.unscaledDeltaTime * 1000.0); _vehiclePluginTimes.Add(VehicleElapsed(start)); _vehicleCoordinatorTimes.Add(_vehicleCoordinatorMs);
        }
        private void VehicleLog(string text) { _sessionLog?.Write("VehicleProbe " + text); }
        private IEnumerator RunVehicleProbe()
        {
            bool host = _settings.ModeSetting.Value == Mode.CoopHost;
            if (!host)
            {
                int generation = -1;
                while (true)
                {
                    string scene = SceneManager.GetActiveScene().name;
                    if (ProbeLive && generation != _coopClientCoordinator.SessionGeneration && (scene == "RoadTripLoop" || scene == "Pizzeria" || scene == "CabinScene"))
                    { generation = _coopClientCoordinator.SessionGeneration; yield return new WaitForSecondsRealtime(5); yield return CaptureVehicleViews(); }
                    yield return null;
                }
            }
            yield return WaitForProbeLive("MainMenu");
            foreach (string scene in new[] { "RoadTripLoop", "Pizzeria", "CabinScene" })
            {
                PlayerPrefs.SetInt(PlayerPrefKeys.START_SEQ, 0); PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, 1);
                CheckpointRuntime.PrepareEntry(scene, 0, 1);
                SceneManager.LoadSceneAsync(scene); yield return WaitForProbeLive(scene);
                if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
                yield return CaptureVehicleViews();
                yield return new WaitForSecondsRealtime(10);
            }
            ProbeCheck(!_developmentFailed, "complete");
        }
        private IEnumerator CaptureVehicleViews()
        {
            string role = _settings.ModeSetting.Value == Mode.CoopHost ? "host" : "client";
            string scene = SceneManager.GetActiveScene().name;
            foreach (var car in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().Where(x => x is MikeTruckInLoopScene || x is MikeDrivingInPizzeriaScene || x is TruckController))
            {
                VehicleLog("root role=" + role + " scene=" + scene + " " + car.GetType().Name + " " + Describe(car.transform));
                foreach (var renderer in car.GetComponentsInChildren<Renderer>(true))
                    VehicleLog("renderer role=" + role + " path=" + NetPath.GetPath(renderer.transform) + " enabled=" + renderer.enabled + " material=" + string.Join(",", renderer.sharedMaterials.Select(x => x != null ? x.name : "null").ToArray()));
                foreach (var child in car.GetComponentsInChildren<Transform>(true).Where(x => x.name.IndexOf("seat", StringComparison.OrdinalIgnoreCase) >= 0 || x.GetComponent<Camera>() != null).Take(20))
                    VehicleLog("anchor " + Describe(child));
            }
            foreach (var camera in UnityEngine.Object.FindObjectsOfType<Camera>()) VehicleLog("camera enabled=" + camera.enabled + " " + Describe(camera.transform));
            foreach (var light in UnityEngine.Object.FindObjectsOfType<Light>().Where(x => x.enabled).OrderByDescending(x => x.intensity).Take(8))
                VehicleLog("light name=" + light.name + " type=" + light.type + " intensity=" + light.intensity + " mask=" + light.cullingMask);
            foreach (var skin in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>().Where(x => x.enabled).Take(12))
                foreach (var material in skin.sharedMaterials.Where(x => x != null).Take(2))
                    VehicleLog("material skin=" + skin.name + " shader=" + material.shader.name + " probes=" + skin.lightProbeUsage + " color=" + (material.HasProperty("_Color") ? material.color.ToString() : "-") + " emission=" + (material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor").ToString() : "-"));
            var lookStates = UnityEngine.Object.FindObjectsOfType<DrivingCam>().Select(x => new { Camera=x, Frozen=x.FreezeCam, X=x.xRotation, Y=x.yRotation }).ToArray();
            foreach (var look in lookStates) { look.Camera.FreezeCam = true; look.Camera.xRotation = 0; look.Camera.yRotation = 0; }
            _passengerSeat.ProbeSeat(false, CoopVehiclePassengerSeat.SeatSide.Auto);
            yield return new WaitForSecondsRealtime(3); CaptureVehicleScreen(scene + "-" + role + "-native");
            foreach (var side in role == "host" ? new[] { CoopVehiclePassengerSeat.SeatSide.BackLeft, CoopVehiclePassengerSeat.SeatSide.BackRight } : new[] { CoopVehiclePassengerSeat.SeatSide.BackRight, CoopVehiclePassengerSeat.SeatSide.BackLeft })
            {
                _passengerSeat.ProbeSeat(true, side); yield return new WaitForSecondsRealtime(3);
                var camera = Camera.main;
                VehicleLog("view role=" + role + " scene=" + scene + " seat=" + side + " root=" + LocalPassengerSeat.Pose.Position + " eye=" + (camera != null ? camera.transform.position.ToString() : "-") + " rotation=" + (camera != null ? camera.transform.eulerAngles.ToString() : "-"));
                CaptureVehicleScreen(scene + "-" + role + "-" + side);
            }
            _passengerSeat.ProbeSeat(true, CoopVehiclePassengerSeat.SeatSide.Auto);
            yield return new WaitForSecondsRealtime(1);
            float maxEyeError = 0, maxPeerError = 0;
            var peer = UnityEngine.Object.FindObjectOfType<CoopSecondPlayerController>();
            for (int frame=0;frame<30;frame++) {
                yield return new WaitForEndOfFrame();
                if (LocalPassengerSeat.Active && Camera.main != null) maxEyeError = Mathf.Max(maxEyeError, Vector3.Distance(Camera.main.transform.position, LocalPassengerSeat.Pose.EyePosition));
                if (peer != null) maxPeerError = Mathf.Max(maxPeerError, peer.VehicleAttachmentError());
            }
            ProbeCheck(LocalPassengerSeat.Active && peer != null && maxEyeError < .05f && maxPeerError < .05f, "vehicle attachment role=" + role + " scene=" + scene + " eyeError=" + maxEyeError.ToString("F4") + " peerError=" + maxPeerError.ToString("F4"));
            CaptureVehicleScreen(scene + "-" + role + "-dialogue");
            _vehicleFrames.Clear(); _vehiclePluginTimes.Clear(); _vehicleCoordinatorTimes.Clear(); _vehicleMeasure = true; SyncStageProfile.Reset(); SyncStageProfile.Enabled = true;
            yield return new WaitForSecondsRealtime(15); _vehicleMeasure = false; SyncStageProfile.Enabled = false; SyncStageProfile.Report(VehicleLog);
            if (_vehicleFrames.Count > 0)
            {
                _vehicleFrames.Sort(); _vehiclePluginTimes.Sort(); _vehicleCoordinatorTimes.Sort();
                int p95 = Math.Min(_vehicleFrames.Count - 1, (int)(_vehicleFrames.Count * .95));
                VehicleLog("performance role=" + role + " scene=" + scene + " frames=" + _vehicleFrames.Count + " fps=" + (1000 / _vehicleFrames.Average()).ToString("F1") + " frameP95Ms=" + _vehicleFrames[p95].ToString("F1") + " pluginMeanMs=" + _vehiclePluginTimes.Average().ToString("F2") + " pluginP95Ms=" + _vehiclePluginTimes[p95].ToString("F2") + " syncMeanMs=" + _vehicleCoordinatorTimes.Average().ToString("F2") + " syncP95Ms=" + _vehicleCoordinatorTimes[p95].ToString("F2"));
            }
            foreach (var look in lookStates) if (look.Camera != null) { look.Camera.FreezeCam = look.Frozen; look.Camera.xRotation = look.X; look.Camera.yRotation = look.Y; }
            yield return new WaitForSecondsRealtime(2);
            VehicleLog("conversation role=" + role + " scene=" + scene + " shot=" + CoopVehiclePassengerSeat.IsDialogueShot);
            CaptureVehicleScreen(scene + "-" + role + "-conversation");
            if (role == "client") ProbeCheck(_coopClientCoordinator.NativeDialoguePromptVisible(), "native dialogue prompt remains visible scene=" + scene);
            ProbeCheck(true, "vehicle capture role=" + role + " scene=" + scene);
        }
        private static string Describe(Transform transform) => transform.name + " parent=" + (transform.parent != null ? transform.parent.name : "-") + " world=" + transform.position + " local=" + transform.localPosition + " rotation=" + transform.eulerAngles + " scale=" + transform.lossyScale;
        private static void CaptureVehicleScreen(string name)
        {
            string directory = Environment.GetEnvironmentVariable("WSS_CAPTURE_MENU"); if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            Type.GetType("UnityEngine.ScreenCapture, UnityEngine.ScreenCaptureModule")?.GetMethod("CaptureScreenshot", new[] { typeof(string), typeof(int) })?.Invoke(null, new object[] { Path.Combine(directory, name + ".png"), 1 });
        }
    }
}
