using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Coop;

namespace WoodburySpectatorSync.UI
{
    internal sealed class DeveloperMenu : IDisposable
    {
        private readonly CheckpointRuntime _checkpoints;
        private readonly Func<bool> _host;
        private readonly Func<string> _status;
        private readonly Action _dump, _overlay;
        private readonly Action<string> _log;
        private readonly List<Behaviour> _disabled = new List<Behaviour>();
        private Camera _camera, _original;
        private CursorLockMode _cursorLock;
        private bool _cursorVisible, _captured, _originalEnabled;
        private float _yaw, _pitch, _speed = 4, _fov = 60;
        private bool _armed;
        private int _deathTest;
        private float _nextCheckpointRefresh;
        private CoopCheckpoint _currentCheckpoint;
        private string _message = "";
        private GUISkin _skin;
        private Texture2D _buttonNormal, _buttonHover, _buttonActive;
        public bool IsOpen { get; private set; }
        public bool Freecam => _camera != null;
        public static bool InputCaptured { get; private set; }
        internal static Camera GameplayCamera { get; private set; }
        public DeveloperMenu(CheckpointRuntime checkpoints, Func<bool> host, Func<string> status, Action dump, Action overlay, Action<string> log)
        { _checkpoints = checkpoints; _host = host; _status = status; _dump = dump; _overlay = overlay; _log = log; SceneManager.activeSceneChanged += Changed; }
        public void Toggle() { SetOpen(!IsOpen); }
        public void SetOpen(bool value)
        {
            IsOpen = value;
            if (value) { _currentCheckpoint = _checkpoints.Current(); _nextCheckpointRefresh = Time.realtimeSinceStartup + .5f; } _armed = false; Capture(value || Freecam);
            if (value) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (Freecam) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            _log?.Invoke("DevMenu open=" + value + " freecam=" + Freecam);
        }
        private void Capture(bool capture)
        {
            InputCaptured = capture;
            if (capture == _captured) return;
            _captured = capture;
            if (capture)
            {
                _cursorLock = Cursor.lockState; _cursorVisible = Cursor.visible;
                foreach (var behaviour in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
                    if (behaviour != null && behaviour.enabled && (behaviour.GetType().Name == "FirstPersonController" || behaviour.GetType().Name == "MouseLook" || behaviour.GetType().Name == "InputManager" || behaviour.GetType().Name == "TruckController" || behaviour.GetType().Name == "interactableObjectUI"))
                    { behaviour.enabled = false; _disabled.Add(behaviour); }
            }
            else
            {
                foreach (var behaviour in _disabled) if (behaviour != null) behaviour.enabled = true;
                _disabled.Clear(); Cursor.lockState = _cursorLock; Cursor.visible = _cursorVisible;
            }
        }
        public bool SetFreecam(bool enabled)
        {
            if (enabled == Freecam) return true;
            if (!enabled)
            {
                if (_camera != null) { _camera.enabled = false; UnityEngine.Object.Destroy(_camera.gameObject); }
                _camera = null;
                if (_original != null) _original.enabled = _originalEnabled;
                _original = null; GameplayCamera = null; Capture(IsOpen); _log?.Invoke("DevFreecam restored"); return true;
            }
            _original = Camera.main;
            if (_original == null) { _message = "No active gameplay camera."; return false; }
            _originalEnabled = _original.enabled;
            GameplayCamera = _original;
            var root = new GameObject("Woodbury developer freecam"); root.tag = "MainCamera";
            _camera = root.AddComponent<Camera>(); _camera.CopyFrom(_original); _camera.targetTexture = null;
            _camera.transform.SetPositionAndRotation(_original.transform.position, _original.transform.rotation);
            _camera.depth = _original.depth + 10; _camera.enabled = true; _original.enabled = false;
            _yaw = _camera.transform.eulerAngles.y; _pitch = Mathf.DeltaAngle(0, _camera.transform.eulerAngles.x); _fov = _camera.fieldOfView;
            Capture(true); _log?.Invoke("DevFreecam started original=" + _original.name); return true;
        }
        public void Update()
        {
            if (IsOpen && Time.realtimeSinceStartup >= _nextCheckpointRefresh) { _currentCheckpoint = _checkpoints.Current(); _nextCheckpointRefresh = Time.realtimeSinceStartup + .5f; }
            if (Input.GetKeyDown(KeyCode.F5)) Toggle();
            if (Input.GetKeyDown(KeyCode.Escape) && (IsOpen || Freecam)) { SetFreecam(false); SetOpen(false); }
            if (Freecam && !IsOpen)
            {
                _yaw += Input.GetAxisRaw("Mouse X") * 2; _pitch = Mathf.Clamp(_pitch - Input.GetAxisRaw("Mouse Y") * 2, -89, 89);
                _camera.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
                var direction = new Vector3(Input.GetAxisRaw("Horizontal"), (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0), Input.GetAxisRaw("Vertical"));
                float speed = _speed * (Input.GetKey(KeyCode.LeftShift) ? 3 : 1);
                _camera.transform.position += _camera.transform.TransformDirection(Vector3.ClampMagnitude(direction, 1)) * speed * Mathf.Min(Time.unscaledDeltaTime, .1f);
                _fov = Mathf.Clamp(_fov - Input.mouseScrollDelta.y * 3, 25, 100); _camera.fieldOfView = _fov;
            }
        }
        public void Draw()
        {
            if (!IsOpen) return;
            var matrix = GUI.matrix; var previousSkin = GUI.skin;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            if (_skin == null)
            {
                _skin = UnityEngine.Object.Instantiate(GUI.skin);
                _skin.hideFlags = HideFlags.DontSave;
                if (ModernMenuUI.Font != null) _skin.font = ModernMenuUI.Font;
                foreach (var style in new[] { _skin.label, _skin.button, _skin.toggle, _skin.box }) style.fontSize = 18;
                _skin.label.normal.textColor = new Color(.84f, .87f, .88f);
                _skin.button.normal.background = _buttonNormal = Swatch(new Color(.14f, .17f, .18f));
                _skin.button.hover.background = _buttonHover = Swatch(new Color(.23f, .27f, .29f));
                _skin.button.active.background = _buttonActive = Swatch(new Color(.85f, .42f, .18f));
                _skin.button.normal.textColor = _skin.button.hover.textColor = _skin.button.active.textColor = Color.white;
                _skin.button.border = new RectOffset();
            }
            GUI.skin = _skin;
            var previous = GUI.color; GUI.color = new Color(.045f, .055f, .065f, .98f); GUI.DrawTexture(new Rect(160, 60, 960, 600), Texture2D.whiteTexture); GUI.color = previous;
            GUILayout.BeginArea(new Rect(192, 82, 896, 556));
            GUILayout.Label("WOODBURY  /  DEVELOPER TOOLS    F5", new GUIStyle(GUI.skin.label) { fontSize = 26 });
            GUILayout.Label(_status()); GUILayout.Space(12);
            GUILayout.Label("CAMERA — local only; your player stays in place");
            if (GUILayout.Button(Freecam ? "Return to player camera" : "Enter freecam", GUILayout.Height(34))) { if (SetFreecam(!Freecam) && Freecam) SetOpen(false); }
            GUILayout.Label("WASD fly · Q/E down/up · Shift faster · wheel FOV · F5 menu · Esc restore");
            GUILayout.BeginHorizontal(); GUILayout.Label("Fly speed " + _speed.ToString("0.0"), GUILayout.Width(150)); _speed = GUILayout.HorizontalSlider(_speed, .5f, 20); GUILayout.EndHorizontal();
            GUILayout.Space(12); GUILayout.Label("SHARED CHECKPOINT — host controls");
            var current = _currentCheckpoint; GUILayout.Label("Save resumes at: " + (current != null ? current.Label : "unavailable here"));
            GUILayout.Label(_checkpoints.Status);
            bool enabled = GUI.enabled; GUI.enabled = _host();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save checkpoint", GUILayout.Height(34))) _checkpoints.Save();
            if (GUILayout.Button("Resume saved checkpoint", GUILayout.Height(34))) { SetFreecam(false); SetOpen(false); _checkpoints.Resume(); }
            GUILayout.EndHorizontal(); GUI.enabled = enabled;
            GUILayout.Space(12); GUILayout.BeginHorizontal();
            if (GUILayout.Button("Dump scene state", GUILayout.Height(32))) { _dump(); _message = "Scene state written to the session log."; }
            if (GUILayout.Button("Toggle sync overlay", GUILayout.Height(32))) _overlay();
            GUILayout.EndHorizontal();
            GUI.enabled = _host(); _armed = GUILayout.Toggle(_armed, "Enable disruptive host tests (changes the current story)");
            GUI.enabled = _host() && _armed;
            _deathTest = GUILayout.Toolbar(_deathTest, new[]{"Run catch A", "Run catch B", "Close catch"});
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Test native Cabin catch", GUILayout.Height(30))) TriggerCatch(_deathTest + 1);
            if (GUILayout.Button("Test credits handoff", GUILayout.Height(30))) { SetFreecam(false); SetOpen(false); SceneManager.LoadSceneAsync("CreditsScene"); }
            GUILayout.EndHorizontal(); GUI.enabled = enabled;
            GUILayout.Label(_message); if (GUILayout.Button("Back", GUILayout.Height(32))) SetOpen(false);
            GUILayout.EndArea(); GUI.skin = previousSkin; GUI.matrix = matrix;
        }
        private static Texture2D Swatch(Color color)
        { var texture = new Texture2D(1, 1); texture.hideFlags = HideFlags.DontSave; texture.SetPixel(0, 0, color); texture.Apply(); return texture; }
        internal bool TriggerCatch(int variant = 1)
        {
            if (!_host()) return false;
            var death = DeathManager.instance;
            if (death == null || death.hostEndGame == null) { _message = "Native death setup unavailable in this scene."; return false; }
            SetFreecam(false); SetOpen(false); death.playerCaught = true;
            if (variant == 3) death.StartCoroutine(death.PerformJumpscareCloseFixed());
            else if (variant == 2) death.StartCoroutine(death.PerformJumpscareAtRun(false));
            else death.HuntTriggeredFar(.1f);
            _log?.Invoke("DevStory native-catch triggered"); return true;
        }
        private void Changed(Scene before, Scene after) { SetFreecam(false); SetOpen(false); }
        public void Dispose()
        {
            SetFreecam(false); SetOpen(false); SceneManager.activeSceneChanged -= Changed;
            foreach (var item in new UnityEngine.Object[] { _skin, _buttonNormal, _buttonHover, _buttonActive }) if (item != null) UnityEngine.Object.Destroy(item);
        }
    }
}
