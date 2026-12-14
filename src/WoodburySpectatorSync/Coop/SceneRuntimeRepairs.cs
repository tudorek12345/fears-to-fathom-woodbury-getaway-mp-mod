using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodburySpectatorSync.Coop
{
    internal static class SceneRuntimeRepairs
    {
        private static readonly FieldInfo CrouchPlayer = typeof(BlindCrouchHeight).GetField("firstPersonController", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo WeatherVisibility = AccessTools.Field(typeof(NOT_Lonely.Weatherade.SRS_ParticleSystem), "visibilityCheck");
        private static readonly FieldInfo TrafficSensorCar = AccessTools.Field(typeof(MultipleObjectsInFrontOfVehicle), "movingCarScript");
        private static readonly FieldInfo TrafficCarPath = AccessTools.Field(typeof(CarInALoop), "pathCreator");
        private static Harmony _patches;
        internal static int DeathVariant { get; set; } = 1;

        public static void Install()
        {
            if (_patches != null) return;
            _patches = new Harmony("com.woodbury.spectatorsync.lifecycle");
            _patches.Patch(AccessTools.Method(typeof(CabinSittablePlace), "Clicked"),
                prefix: new HarmonyMethod(typeof(CabinBoardGameSync), nameof(CabinBoardGameSync.CanSitAtOuijaTable)));
            _patches.Patch(AccessTools.Method(typeof(OuijaController), "HandleMouseMovement"),
                prefix: new HarmonyMethod(typeof(CabinBoardGameSync), nameof(CabinBoardGameSync.CombineGuestMouseMovement)));
            _patches.Patch(AccessTools.Method(typeof(BlindCrouchHeight), "OnTriggerEnter"),
                prefix: new HarmonyMethod(typeof(SceneRuntimeRepairs), nameof(CanEnterCrouchTrigger)));
            _patches.Patch(AccessTools.Method(typeof(DeathManager), "PerformJumpscareAtRun"), prefix: new HarmonyMethod(typeof(SceneRuntimeRepairs), nameof(CaptureRunDeath)));
            _patches.Patch(AccessTools.Method(typeof(DeathManager), "PerformJumpscareCloseFixed"), prefix: new HarmonyMethod(typeof(SceneRuntimeRepairs), nameof(CaptureCloseDeath)));
            _patches.Patch(AccessTools.Method(typeof(NOT_Lonely.Weatherade.SRS_ParticleSystem), "OnDestroy"),
                prefix: new HarmonyMethod(typeof(SceneRuntimeRepairs), nameof(CanUnsubscribeWeatherVisibility)));
            foreach (string name in new[] { "OnTriggerEnter", "OnTriggerExit", "Update" })
                _patches.Patch(AccessTools.Method(typeof(MultipleObjectsInFrontOfVehicle), name),
                    prefix: new HarmonyMethod(typeof(SceneRuntimeRepairs), nameof(CanRunTrafficSensor)));
            foreach (string name in new[] { "StartFade", "FadeToZeroAndReset" })
                _patches.Patch(AccessTools.Method(typeof(FadeAudioSource), name),
                    postfix: new HarmonyMethod(typeof(SceneRuntimeRepairs), nameof(GuardAudioFade)));
        }

        public static void Uninstall()
        {
            if (_patches == null) return;
            _patches.UnpatchSelf(); _patches = null;
        }

        private static void CaptureRunDeath(bool kill1) { DeathVariant = kill1 ? 1 : 2; }
        private static void CaptureCloseDeath() { DeathVariant = 3; }

        // Native cleanup only unsubscribes this callback. An inactive weather system
        // can be destroyed before InitRoutine has created its VisibilityCheck.
        private static bool CanUnsubscribeWeatherVisibility(NOT_Lonely.Weatherade.SRS_ParticleSystem __instance)
            => WeatherVisibility == null || WeatherVisibility.GetValue(__instance) as UnityEngine.Object != null;

        private static bool CanRunTrafficSensor(MultipleObjectsInFrontOfVehicle __instance)
        {
            // Unity still calls sensor triggers when the host-owned car brain is
            // disabled on the client. It has no local spline and must not drive.
            if (TrafficSensorCar == null || TrafficCarPath == null) return true;
            var car = TrafficSensorCar.GetValue(__instance) as CarInALoop;
            return car != null && car.isActiveAndEnabled && TrafficCarPath.GetValue(car) as UnityEngine.Object != null;
        }

        private static bool CanEnterCrouchTrigger(BlindCrouchHeight __instance)
            => CrouchPlayer == null || CrouchPlayer.GetValue(__instance) as FirstPersonController != null;

        private static void GuardAudioFade(AudioSource audioSource, ref IEnumerator __result)
            => __result = FadeWhileAlive(audioSource, __result);

        private static IEnumerator FadeWhileAlive(AudioSource source, IEnumerator fade)
        {
            // Native fades can outlive scene-owned audio, including their initial delay.
            // Preserve all native timing/callbacks while the target exists.
            while (source != null && fade != null && fade.MoveNext()) yield return fade.Current;
        }

        public static void OnLoaded(Scene scene, Action<string> log)
        {
            if (!scene.IsValid() || !scene.isLoaded || CrouchPlayer == null) return;
            FirstPersonController player = null;
            foreach (var root in scene.GetRootGameObjects())
                if (player == null) player = root.GetComponentInChildren<FirstPersonController>(true);
            int repaired = 0, removed = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var trigger in root.GetComponentsInChildren<BlindCrouchHeight>(true))
                {
                    if (CrouchPlayer.GetValue(trigger) as FirstPersonController != null) continue;
                    if (player != null) { CrouchPlayer.SetValue(trigger, player); repaired++; }
                    // Unity delivers trigger callbacks even to disabled MonoBehaviours.
                    // A decorative set with no player cannot use this orphan component.
                    else { UnityEngine.Object.Destroy(trigger); removed++; }
                }
            if (repaired + removed > 0) log?.Invoke("SceneRepair scene=" + scene.name + " crouchReferences=" + repaired + " orphanCrouchTriggers=" + removed);
        }
    }
}
