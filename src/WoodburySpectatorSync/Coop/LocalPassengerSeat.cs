using System;
using UnityEngine;
using WoodburySpectatorSync.UI;

namespace WoodburySpectatorSync.Coop
{
    // Seat choice belongs to the local player and travels in their normal pose.
    // Receivers must not independently relocate the partner to a different seat.
    internal sealed class LocalPassengerSeat : IDisposable
    {
        private Camera _camera;
        private Vector3 _originalLocalPosition;
        private bool _applied, _locked = true;
        private CoopVehiclePassengerSeat.SeatSide _side;
        private float _nextLog;
        private float _hintUntil;
        private string _lastSeat;
        private GUIStyle _hintStyle;
        private readonly Action<string> _log;
        public static bool Active { get; private set; }
        public static CoopVehiclePassengerSeat.SeatPose Pose { get; private set; }
        public LocalPassengerSeat(Action<string> log) { _log = log; Camera.onPreCull += BeforeCameraRender; }
        internal void ProbeSeat(bool locked, CoopVehiclePassengerSeat.SeatSide side) { _locked = locked; _side = side; }
        public void Update(string role, bool enabled)
        {
            Restore(); Active = false;
            if (!DeveloperMenu.InputCaptured && Input.GetKeyDown(KeyCode.F12))
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    _side = CoopVehiclePassengerSeat.ResolveSide(role, _side) == CoopVehiclePassengerSeat.SeatSide.BackLeft ? CoopVehiclePassengerSeat.SeatSide.BackRight : CoopVehiclePassengerSeat.SeatSide.BackLeft;
                else _locked = !_locked;
            }
            if (!enabled || !_locked || !CoopVehiclePassengerSeat.TryResolve(role, _side, out var pose)) return;
            if (_lastSeat != pose.VehicleName + pose.SeatName) { _hintUntil = Time.realtimeSinceStartup + 5f; _lastSeat = pose.VehicleName + pose.SeatName; }
            Pose = pose; Active = true; _camera = pose.Camera;
            ApplyCamera();
            if (Time.realtimeSinceStartup > _nextLog)
            {
                _nextLog = Time.realtimeSinceStartup + 8;
                _log?.Invoke("LocalPassenger active role=" + role + " vehicle=" + pose.VehicleName + " seat=" + pose.SeatName + " position=" + pose.Position);
            }
        }
        public void LateUpdate() { if (Active && !DeveloperMenu.InputCaptured) { Restore(); ApplyCamera(); } }
        private void BeforeCameraRender(Camera camera) { if (Active && camera == _camera) { Restore(); ApplyCamera(); } }
        private void ApplyCamera()
        {
            if (_camera == null || DeveloperMenu.InputCaptured) return;
            var pose = Pose; pose.Refresh(); Pose = pose;
            _originalLocalPosition = _camera.transform.localPosition;
            _camera.transform.position = Pose.EyePosition; _applied = true;
        }
        private void Restore() { if (_applied && _camera != null) _camera.transform.localPosition = _originalLocalPosition; _applied = false; }
        public static void ApplyPose(ref Net.PlayerTransformState state)
        {
            if (!Active) return;
            var pose = Pose; pose.Refresh(); Pose = pose;
            state.Position = Pose.Position; state.Rotation = Pose.Rotation;
            state.CameraPosition = Pose.EyePosition;
            state.LocalVelocity = Vector3.zero;
            state.PoseFlags = (state.PoseFlags & ~(Net.PlayerPoseFlags.Airborne | Net.PlayerPoseFlags.Crouching | Net.PlayerPoseFlags.Sprinting | Net.PlayerPoseFlags.VehicleRight)) | Net.PlayerPoseFlags.Seated | Net.PlayerPoseFlags.VehiclePassenger;
            if (Pose.Side == CoopVehiclePassengerSeat.SeatSide.BackRight) state.PoseFlags |= Net.PlayerPoseFlags.VehicleRight;
        }
        public void Draw(bool show)
        {
            if (!show || !Active || DeveloperMenu.InputCaptured || Time.realtimeSinceStartup > _hintUntil) return;
            if (_hintStyle == null) _hintStyle = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12,12,6,6) };
            GUI.Box(new Rect(Screen.width - 340, 18, 320, 48), "Passenger: " + Pose.SeatName + "\nF12 release | Shift+F12 switch side", _hintStyle);
        }
        public void Dispose() { Camera.onPreCull -= BeforeCameraRender; Restore(); _camera = null; Active = false; }
    }
}
