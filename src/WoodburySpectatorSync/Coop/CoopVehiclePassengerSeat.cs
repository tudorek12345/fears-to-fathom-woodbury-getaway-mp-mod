using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodburySpectatorSync.Coop
{
    internal static class CoopVehiclePassengerSeat
    {
        public enum SeatSide
        {
            Auto = 0,
            BackLeft = 1,
            BackRight = 2
        }

        public struct SeatPose
        {
            public bool Active;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Velocity;
            public float Speed;
            public string VehicleName;
            public string SeatName;
            public bool FallbackPose;
            public Transform Vehicle;
            public Camera Camera;
            public Vector3 LocalEye;
            public SeatSide Side;
            public Vector3 EyePosition => Vehicle != null ? Vehicle.TransformPoint(LocalEye) : Position + Rotation * Vector3.up * 1.67f;
            public void Refresh()
            {
                if (Vehicle == null) return;
                Rotation = Vehicle.rotation;
                // The traveler head is 1.67m above its root, including while seated.
                Position = EyePosition - Rotation * Vector3.up * 1.67f;
            }
        }

        private static int _sceneHandle = -1;
        private static readonly Dictionary<Type, UnityEngine.Object> Components = new Dictionary<Type, UnityEngine.Object>();
        private static readonly Dictionary<int, Vector3> Eyes = new Dictionary<int, Vector3>();
        private static readonly Dictionary<int, Camera> Cameras = new Dictionary<int, Camera>();
        private static T Find<T>() where T : UnityEngine.Object
        {
            if (Components.TryGetValue(typeof(T), out var value) && value != null) return value as T;
            var found = UnityEngine.Object.FindObjectOfType<T>(); Components[typeof(T)] = found; return found;
        }
        private static readonly Dictionary<string, FieldInfo> FieldCache = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);

        public static bool TryResolve(string role, SeatSide requestedSide, out SeatPose pose)
        {
            pose = default;
            var scene = SceneManager.GetActiveScene();
            if (_sceneHandle != scene.handle) { _sceneHandle = scene.handle; Components.Clear(); Eyes.Clear(); Cameras.Clear(); }
            var sceneName = scene.name;
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            if (sceneName.IndexOf("RoadTrip", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return TryResolveRoadTripSeat(role, requestedSide, out pose);
            }

            if (sceneName.IndexOf("Pizzeria", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return TryResolvePizzeriaSeat(role, requestedSide, out pose);
            }

            if (sceneName == "CabinScene") return TryResolveCabinSeat(role, requestedSide, out pose);
            return false;
        }

        private static bool TryResolveCabinSeat(string role, SeatSide side, out SeatPose pose)
        {
            pose = default;
            var truck = Find<TruckController>();
            var manager = Find<CabinGameManager>();
            if (truck == null || manager == null || !truck.gameObject.activeInHierarchy ||
                (manager.currentPlayerState != CabinGameManager.PlayerState.Driving && manager.currentPlayerState != CabinGameManager.PlayerState.TalkingDriving)) return false;
            float speed; TryReadFloat(truck, "speed", out speed);
            var player = Find<CabinPlayerController>();
            return BuildSeatPose(role, side, truck.transform, speed, out pose, player != null ? player.carCamera : null);
        }

        internal static bool IsDialogueShot
        {
            get {
                string scene = SceneManager.GetActiveScene().name;
                if (scene == "RoadTripLoop") return GetFieldValue<bool>(Find<RoadTripPlayerController>(), "zoomIntoTransform");
                if (scene == "Pizzeria") return GetFieldValue<bool>(Find<PizzeriaPlayerController>(), "zoomIntoTransform");
                if (scene == "CabinScene") {
                    var manager = Find<CabinGameManager>();
                    return (manager != null && manager.currentPlayerState == CabinGameManager.PlayerState.TalkingDriving) ||
                        GetFieldValue<bool>(Find<CabinPlayerController>(), "zoomIntoTransform");
                }
                return false;
            }
        }

        public static SeatSide ResolveSide(string role, SeatSide requestedSide)
        {
            if (requestedSide == SeatSide.BackLeft || requestedSide == SeatSide.BackRight)
            {
                return requestedSide;
            }

            if (!string.IsNullOrEmpty(role) &&
                role.IndexOf("CLIENT", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return SeatSide.BackRight;
            }

            return SeatSide.BackLeft;
        }

        private static bool TryResolveRoadTripSeat(string role, SeatSide requestedSide, out SeatPose pose)
        {
            pose = default;
            var truck = Find<MikeTruckInLoopScene>();
            if (truck == null || truck.transform == null || !truck.gameObject.activeInHierarchy)
            {
                return false;
            }

            var speed = 0f;
            TryReadFloat(truck, "speed", out speed);
            return BuildSeatPose(role, requestedSide, truck.transform, speed, out pose);
        }

        private static bool TryResolvePizzeriaSeat(string role, SeatSide requestedSide, out SeatPose pose)
        {
            pose = default;
            var manager = Find<PizzeriaGameManager>();
            var driving = GetFieldValue<MikeDrivingInPizzeriaScene>(manager, "mikeDriving") ??
                          Find<MikeDrivingInPizzeriaScene>();
            var player = Find<PizzeriaPlayerController>();
            var drivingCameraActive = IsObjectActiveInHierarchy(player != null ? player.playerDrivingParent : null) ||
                                      IsObjectActiveInHierarchy(player != null ? player.playerDrivingCam : null);
            var mike = manager != null && manager.mikePizzeria != null
                ? manager.mikePizzeria
                : Find<MikePizzeria>();
            var speed = 0f;
            var drivingActive = driving != null && driving.transform != null && driving.gameObject.activeInHierarchy;
            if (drivingActive)
            {
                TryReadFloat(driving, "speed", out speed);
            }

            var startSlowDown = drivingActive && GetFieldValue<bool>(driving, "startSlowDown");
            var pushBreak = drivingActive && GetFieldValue<bool>(driving, "pushBreak");
            var introDrivingActive = drivingActive &&
                                     (drivingCameraActive || Mathf.Abs(speed) > 0.02f || !startSlowDown || !pushBreak);
            var mikeReturningToCar = mike != null &&
                                     (mike.state == MikePizzeria.State.GoBackToCar ||
                                      mike.state == MikePizzeria.State.WaitingInCar);

            if (!introDrivingActive && !mikeReturningToCar)
            {
                return false;
            }

            var root = introDrivingActive ? driving.transform : ResolvePizzeriaTruckAnchor(mike);
            if (root == null)
            {
                return false;
            }

            return BuildSeatPose(role, requestedSide, root, speed, out pose);
        }

        private static Transform ResolvePizzeriaTruckAnchor(MikePizzeria mike)
        {
            if (mike == null) return null;

            if (mike.mikeTruckParent != null)
            {
                return mike.mikeTruckParent.parent != null ? mike.mikeTruckParent.parent : mike.mikeTruckParent;
            }

            if (mike.outsideTruck != null)
            {
                return mike.outsideTruck;
            }

            if (mike.outsideCarWaitingPoint != null)
            {
                return mike.outsideCarWaitingPoint;
            }

            return mike.transform;
        }

        private static bool BuildSeatPose(
            string role,
            SeatSide requestedSide,
            Transform root,
            float rawSpeed,
            out SeatPose pose, Camera nativeCamera = null)
        {
            pose = default;
            if (root == null)
            {
                return false;
            }

            var side = ResolveSide(role, requestedSide);
            int key = root.GetInstanceID();
            if (!Eyes.TryGetValue(key, out var eye))
            {
                // Native first-person eye pivot, not the scaled seat mesh origin.
                Camera native = nativeCamera;
                if (native == null) foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                    if (candidate.CompareTag("MainCamera")) { native = candidate; break; }
                if (native == null) return false;
                eye = root.InverseTransformPoint(native.transform.position);
                Eyes[key] = eye;
                Cameras[key] = native;
            }
            // Split the passenger bench; retain Mike's native driver position.
            eye.x += side == SeatSide.BackLeft ? -.22f : .22f;
            pose = new SeatPose {
                Active = true, Vehicle = root, Camera = Cameras[key], LocalEye = eye, Side = side,
                Velocity = root.forward * Mathf.Clamp(rawSpeed, -40f, 40f), Speed = Mathf.Abs(rawSpeed),
                VehicleName = root.name, SeatName = side == SeatSide.BackLeft ? "passenger-inner" : "passenger-window",
                FallbackPose = false
            };
            pose.Refresh();
            return true;
        }

        public static bool TryReadTruckFloat(MikeTruckInLoopScene truck, string fieldName, out float value)
        {
            return TryReadFloat(truck, fieldName, out value);
        }

        private static bool TryReadFloat(object target, string fieldName, out float value)
        {
            value = 0f;
            if (target == null || string.IsNullOrEmpty(fieldName)) return false;

            var field = GetField(target.GetType(), fieldName);
            if (field == null || field.FieldType != typeof(float)) return false;

            try
            {
                value = (float)field.GetValue(target);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsObjectActive(object target)
        {
            var go = GetGameObject(target);
            return go != null && go.activeSelf;
        }

        private static bool IsObjectActiveInHierarchy(object target)
        {
            var go = GetGameObject(target);
            return go != null && go.activeInHierarchy;
        }

        private static GameObject GetGameObject(object target)
        {
            if (target is GameObject go) return go;
            if (target is Component component) return component.gameObject;
            return null;
        }

        private static T GetFieldValue<T>(object target, string fieldName)
        {
            if (target == null || string.IsNullOrEmpty(fieldName)) return default(T);
            var field = GetField(target.GetType(), fieldName);
            if (field == null) return default(T);

            try
            {
                var value = field.GetValue(target);
                if (value is T typed) return typed;
            }
            catch
            {
            }

            return default(T);
        }

        private static FieldInfo GetField(Type type, string name)
        {
            var key = (type != null ? type.FullName : string.Empty) + "." + name;
            if (FieldCache.TryGetValue(key, out var field))
            {
                return field;
            }

            var current = type;
            while (current != null)
            {
                field = current.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    FieldCache[key] = field;
                    return field;
                }

                current = current.BaseType;
            }

            FieldCache[key] = null;
            return null;
        }
    }
}
