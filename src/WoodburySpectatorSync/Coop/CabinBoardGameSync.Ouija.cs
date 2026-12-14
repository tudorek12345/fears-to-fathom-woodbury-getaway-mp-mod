using UnityEngine;
using WoodburySpectatorSync.Net;
using WoodburySpectatorSync.UI;
using Bits = WoodburySpectatorSync.Coop.OuijaFrame.Bits;

namespace WoodburySpectatorSync.Coop
{
    internal static partial class CabinBoardGameSync
    {
        private sealed class BoardRig
        {
            public readonly CabinGameManager Manager;
            public readonly CabinPlayerController Player;
            public readonly OuijaController Board;
            public readonly Transform Table, Parent, Piece;
            public readonly Light Lamp;
            public readonly GameObject Seat;
            public readonly Behaviour Look, Zoom;
            public readonly Camera Camera;
            public readonly FirstPersonController Walker;
            public readonly AudioSource Drag, Thud;

            public BoardRig(CabinGameManager manager)
            {
                Manager = manager;
                Player = ResolveCabinPlayer(manager);
                Board = ResolveOuijaController(manager, Player);
                Seat = GetFieldObject(Player, "sittingPlayerOuijaBoardGame") as GameObject;
                Look = GetFieldObject(Player, "sittingCamOuijaBoardGame") as Behaviour;
                Zoom = GetFieldObject(Player, "fovZoomOuijaBoardGame") as Behaviour;
                Camera = Look != null ? Look.GetComponent<Camera>() : null;
                Walker = GetFieldObject(Player, "firstPersonController") as FirstPersonController;
                var table = GetFieldObject(Player, "basementTable") as CabinSittablePlace;
                Table = table != null ? table.transform : null;
                var lamp = GetFieldObject(Player, "basementTableLight") as GameObject;
                Lamp = lamp != null ? lamp.GetComponent<Light>() : null;
                Parent = GetFieldObject(Board, "parentTransform") as Transform;
                Piece = GetFieldObject(Board, "planchetteTransform") as Transform;
                Drag = GetFieldObject(Board, "dragSFXAudioSource") as AudioSource;
                Thud = GetFieldObject(manager, "thudSoundAS") as AudioSource;
            }

            public bool Ready => Board != null && Player != null && Seat != null && Look != null &&
                Camera != null && Walker != null && Table != null && Piece != null && Parent != null;

            public bool Seated => Ready && Seat.activeInHierarchy && Camera.gameObject.activeInHierarchy &&
                !Walker.gameObject.activeInHierarchy && (Camera.enabled || DeveloperMenu.GameplayCamera == Camera);

            // The first guided YES and the following two question rounds all
            // begin with native roundIndex == 0 or 1. The final scare starts a
            // third timed segment. Keep each of those input windows distinct.
            public int Turn
            {
                get
                {
                    // A delayed oven callback can still write PickingBoardGame
                    // while the player and native controller are already playing.
                    if ((Manager.CurrentSequence != SequenceType.PlayingOuija &&
                        Manager.currentPlayerState != CabinGameManager.PlayerState.PlayingOuija) || !Board.isActiveAndEnabled ||
                        !GetBool(Board, "canTakeMouseInput") || GetBool(Board, "movingToYesPoint")) return 0;
                    if (GetBool(Board, "startMoveYesTimer")) return 1;
                    int round = GetInt(Board, "roundIndex");
                    return GetBool(Board, "startRound") && round >= 0 && round <= 2 ? 2 + round : 0;
                }
            }

            public OuijaFrame Capture()
            {
                var audio = GenericAudioReferences.instance;
                int turn = Turn;
                Bits flags = Bits.Seated;
                if (turn > 0 || (GetBool(Board, "movingToYesPoint") && !GetBool(Board, "hasReachedYesPoint")))
                    flags |= Bits.Contact;
                if (Board.gameObject.activeInHierarchy) flags |= Bits.BoardVisible;
                if (Lamp != null && Lamp.isActiveAndEnabled) flags |= Bits.Lamp;
                if (Drag != null && Drag.isPlaying) flags |= Bits.Drag;
                if (Drag != null && Drag.mute) flags |= Bits.Muted;
                if (Thud != null && Thud.isPlaying) flags |= Bits.Thud;
                if (audio != null)
                {
                    if (Playing(audio.ouijaAmbientPiano)) flags |= Bits.Piano;
                    if (Playing(audio.lowAndDeep)) flags |= Bits.Rumble;
                    if (Playing(audio.thudBell)) flags |= Bits.Bell;
                    if (Playing(audio.draggingMetalAS)) flags |= Bits.Metal;
                    if (Playing(audio.creepiesPiano)) flags |= Bits.CreepyPiano;
                }
                return new OuijaFrame
                {
                    Turn = turn, Flags = flags,
                    Seat = Seat.transform.position, BodyRotation = Seat.transform.rotation,
                    Eye = Camera.transform.position, EyeRotation = Camera.transform.rotation, Fov = Camera.fieldOfView,
                    Table = Table.position, TableRotation = Table.rotation,
                    LampIntensity = Lamp != null ? Lamp.intensity : 0f, LampRange = Lamp != null ? Lamp.range : 0f,
                    Parent = Parent.position, Offset = Piece.localPosition, Volume = Drag != null ? Drag.volume : 0f
                };
            }

            private static bool Playing(AudioSource audio) => audio != null && audio.isPlaying;
        }

        internal static bool ProbeBoardView(out string detail)
        {
            detail = "missing rig";
            var rig = _guest ?? _host;
            if (rig == null || !rig.Ready || rig.Lamp == null) return false;
            var center = rig.Camera.WorldToViewportPoint(rig.Board.transform.position);
            detail = "table=" + rig.Table.position + " board=" + rig.Board.transform.position + " viewport=" + center +
                " lamp=" + rig.Lamp.transform.position + " enabled=" + rig.Lamp.isActiveAndEnabled +
                " intensity=" + rig.Lamp.intensity + " range=" + rig.Lamp.range + " eye=" + rig.Camera.transform.position;
            return rig.Board.gameObject.activeInHierarchy && center.z > 0 &&
                rig.Lamp.isActiveAndEnabled && rig.Lamp.intensity > 0 &&
                Vector3.Distance(rig.Lamp.transform.position, rig.Piece.position) < rig.Lamp.range;
        }

        private static BoardRig _host, _guest;
        private static readonly OuijaInput GuestInput = new OuijaInput();
        private static float _nextFrame, _lastReceive, _seatPendingUntil;
        private static int _frameId, _received, _sampled;
        private static bool _hostSeated, _restoreWalker;
        private static OuijaFrame _latest;
        private static Bits _sound;
        private static Vector3 _accumulated;
        private static int _samples;
        internal static Transform ActivePlanchette { get; private set; }
        internal static Camera OuijaCamera { get; private set; }
        internal static bool AtOuijaTable => OuijaCamera != null;
        internal static int GuestMovesApplied { get; private set; }
        internal static int ReceivedBoardFrame => _received;
        internal static int GuestTurn => _latest.Turn;
        internal static System.Func<Vector3> ProbeMouse;

        internal static bool TryGetOuijaCenter(out Vector3 center)
        {
            var rig = _guest ?? _host;
            center = AtOuijaTable && rig != null && rig.Board != null ? GetVector3(rig.Board, "initialPosition") : Vector3.zero;
            return center.sqrMagnitude > .0001f;
        }

        internal static void SendOuijaFrame(CabinGameManager manager, CoopServer server, int generation)
        {
            if (manager == null || (manager.CurrentSequence != SequenceType.GoingToPlayOuija &&
                manager.CurrentSequence != SequenceType.PlayingOuija && manager.CurrentSequence != SequenceType.Eating &&
                manager.currentPlayerState != CabinGameManager.PlayerState.PlayingOuija && !_hostSeated)) return;
            if (_host == null || _host.Manager != manager || !_host.Ready) _host = new BoardRig(manager);
            bool seated = _host.Seated;
            if (!seated && !_hostSeated) return;
            float now = Time.realtimeSinceStartup;
            if (seated && _hostSeated && now < _nextFrame) return;
            _nextFrame = Mathf.Max(now, _nextFrame) + .05f;
            _hostSeated = seated;
            OuijaFrame frame = seated ? _host.Capture() : default;
            OuijaCamera = seated ? _host.Camera : null;
            ActivePlanchette = frame.Has(Bits.Contact) ? _host.Piece : null;
            // Reliable release includes the post-scare interval where the
            // sequence is already Eating but the host has not stood up yet.
            server.Enqueue(new SceneEventStateMessage(frame.Encode(server.ActiveSessionId, generation, ++_frameId)));
        }

        // Mike enables the table even when the box was dropped. Sitting
        // empty-handed disables walking without starting the only sequence
        // that subscribes the get-up callback. Guard only this co-op table.
        internal static bool CanSitAtOuijaTable(CabinSittablePlace __instance, bool ___isInteractable)
        {
            if (_host == null || _host.Table != __instance.transform || !_host.Ready ||
                !___isInteractable || !GetBool(_host.Manager, "mikeHasPlacedBasementTable")) return true;
            if (_host.Seated || Time.time < _seatPendingUntil) return false;
            var held = _host.Player.GetHoldingObject();
            // The native GetCurrentHoldingBoardGame emits OnTakeBoardGame.
            // Inspect the same component directly to avoid duplicate events.
            if (held == null || held.GetComponent<BoardGame>()?.type != BoardGameType.Ouija)
            {
                var prompt = SubTextManager.GetInstance();
                if (prompt != null && !_host.Manager.playerTalking)
                    prompt.ShowSubText(F2FLocalizedText.GetLocalizedText("ep5_subs", "GetOuija"));
                return false;
            }
            _seatPendingUntil = Time.time + 2f; // Native fade starts the seat asynchronously.
            return true;
        }

        internal static void ReceiveOuijaInput(SceneActionIntent state, int session, int generation)
        {
            if (!_hostSeated || _host == null || !_host.Seated || DeveloperMenu.InputCaptured) return;
            GuestInput.Accept(state, session, generation, _frameId, _host.Turn, Time.realtimeSinceStartup);
        }

        // Prefix only the mouse offset. The game's own Update still chooses
        // targets, moves the parent, times the rounds and fires story events.
        internal static bool CombineGuestMouseMovement(OuijaController __instance, ref float ___mouseX, ref float ___mouseY,
            float ___mouseSensitivity, float ___mouseMoveSpeed, float ___maxPlanchetteDistance)
        {
            if (!_hostSeated || _host == null || _host.Board != __instance || !_host.Seated ||
                DeveloperMenu.InputCaptured || Time.timeScale <= 0f) return true;
            var guest = GuestInput.Read(_host.Turn, Time.realtimeSinceStartup);
            if (guest.sqrMagnitude == 0f) return true;
            ___mouseX = Input.GetAxis("Mouse X") + guest.x;
            ___mouseY = Input.GetAxis("Mouse Y") + guest.y;
            var target = new Vector3(-___mouseX, ___mouseY, 0) * ___mouseSensitivity;
            var position = Vector3.Lerp(_host.Piece.localPosition, target, Time.deltaTime * ___mouseMoveSpeed * ___mouseSensitivity);
            _host.Piece.localPosition = Vector3.ClampMagnitude(position, ___maxPlanchetteDistance);
            GuestMovesApplied++;
            return false;
        }

        internal static void ReceiveOuijaFrame(SceneEventState state, int session, int generation)
        {
            if (!OuijaFrame.TryDecode(state, session, generation, _received, out var next)) return;
            if (next.Turn != _latest.Turn) { _accumulated = Vector3.zero; _samples = 0; }
            _latest = next;
            _received = state.EventSeq;
            _lastReceive = Time.realtimeSinceStartup;
        }

        internal static void FollowOuija(CabinGameManager manager, CoopClient client, int session, int generation, bool allowInput)
        {
            if (!_latest.Has(Bits.Seated) || manager == null || Time.realtimeSinceStartup - _lastReceive > 2f)
            {
                ReleaseGuest();
                return;
            }
            if (_guest == null || _guest.Manager != manager || !_guest.Ready)
            {
                ReleaseGuest();
                _guest = new BoardRig(manager);
                if (!_guest.Ready) { _guest = null; return; }
                _restoreWalker = _guest.Walker.gameObject.activeSelf;
            }
            var rig = _guest;
            rig.Board.enabled = false;
            rig.Walker.gameObject.SetActive(false);
            rig.Look.enabled = false;
            if (rig.Zoom != null) rig.Zoom.enabled = false;
            rig.Seat.transform.SetPositionAndRotation(_latest.Seat, _latest.BodyRotation);
            rig.Seat.SetActive(true);
            rig.Camera.gameObject.SetActive(true);
            if (DeveloperMenu.GameplayCamera == null) rig.Camera.enabled = true;
            SetFieldValue(rig.Player, "currentCamera", rig.Camera);
            OuijaCamera = rig.Camera;
            float alpha = 1 - Mathf.Exp(-42f * Time.unscaledDeltaTime);
            rig.Camera.transform.SetPositionAndRotation(_latest.Eye,
                Quaternion.Slerp(rig.Camera.transform.rotation, _latest.EyeRotation, alpha));
            rig.Camera.fieldOfView = _latest.Fov;
            // The whole table is under "Mike related". NPC path filtering
            // skips it, and Mike can move it without changing its parent.
            // Set the root before reading or moving its board/light children.
            rig.Table.SetPositionAndRotation(_latest.Table, _latest.TableRotation);
            rig.Table.gameObject.SetActive(true);
            rig.Board.gameObject.SetActive(_latest.Has(Bits.BoardVisible));
            if (rig.Lamp != null)
            {
                bool lit = _latest.Has(Bits.Lamp);
                rig.Lamp.gameObject.SetActive(lit);
                if (lit)
                {
                    rig.Lamp.enabled = true;
                    rig.Lamp.intensity = _latest.LampIntensity;
                    rig.Lamp.range = _latest.LampRange;
                }
            }
            rig.Parent.position = Vector3.Lerp(rig.Parent.position, _latest.Parent, alpha);
            rig.Piece.localPosition = Vector3.Lerp(rig.Piece.localPosition, _latest.Offset, alpha);
            ActivePlanchette = _latest.Has(Bits.Contact) ? rig.Piece : null;
            MirrorSounds(rig);

            if (!allowInput || _latest.Turn <= 0 || DeveloperMenu.InputCaptured || Time.timeScale <= 0)
            {
                _accumulated = Vector3.zero; _samples = 0;
                return;
            }
            _accumulated += ProbeMouse != null ? ProbeMouse() : new Vector3(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"), 0);
            _samples++;
            if (_sampled == _received) return;
            _sampled = _received;
            var movement = _accumulated / _samples;
            _accumulated = Vector3.zero; _samples = 0;
            client.Enqueue(new SceneActionIntentMessage(OuijaInput.Sample(session, generation, _received,
                _latest.Turn, movement.x, movement.y)));
        }

        private static void MirrorSounds(BoardRig rig)
        {
            if (rig.Drag != null)
            {
                rig.Drag.mute = _latest.Has(Bits.Muted);
                rig.Drag.volume = _latest.Volume;
                MirrorPlayback(rig.Drag, _latest.Has(Bits.Drag));
            }
            var audio = GenericAudioReferences.instance;
            var started = _latest.Flags & ~_sound;
            if (audio != null)
            {
                MirrorPlayback(audio.ouijaAmbientPiano, _latest.Has(Bits.Piano));
                if ((started & Bits.Rumble) != 0) PlayCue(audio.lowAndDeep);
                if ((started & Bits.Bell) != 0) PlayCue(audio.thudBell);
                if ((started & Bits.CreepyPiano) != 0) PlayCue(audio.creepiesPiano);
                if ((started & Bits.Metal) != 0 && audio.draggingMetalAS != null && audio.draggingSounds?.Length > 0)
                    audio.PlayRandomMetalDragSound();
            }
            if ((started & Bits.Thud) != 0) PlayCue(rig.Thud);
            _sound = _latest.Flags;
        }

        private static void PlayCue(AudioSource audio)
        {
            if (audio != null && audio.isActiveAndEnabled && audio.clip != null) audio.Play();
        }

        private static void MirrorPlayback(AudioSource audio, bool playing)
        {
            if (audio == null || audio.isPlaying == playing) return;
            if (playing) PlayCue(audio);
            else audio.Stop();
        }

        private static void ReleaseGuest()
        {
            if (_guest == null) return;
            if (_guest.Drag != null) _guest.Drag.Stop();
            var audio = GenericAudioReferences.instance;
            if (audio != null && (_sound & Bits.Piano) != 0) MirrorPlayback(audio.ouijaAmbientPiano, false);
            if (_guest.Seat != null) _guest.Seat.SetActive(false);
            if (_guest.Camera != null) _guest.Camera.gameObject.SetActive(false);
            if (_guest.Walker != null)
            {
                _guest.Walker.gameObject.SetActive(_restoreWalker);
                if (_guest.Player != null) SetFieldValue(_guest.Player, "currentCamera", _guest.Walker.playerCamera);
            }
            _guest = null; _sound = 0;
            OuijaCamera = null; ActivePlanchette = null;
        }

        internal static void ResetOuija()
        {
            ReleaseGuest();
            GuestInput.Reset();
            _host = null; _hostSeated = false; _latest = default;
            _frameId = _received = _sampled = _samples = GuestMovesApplied = 0;
            _seatPendingUntil = _nextFrame = _lastReceive = 0; _accumulated = Vector3.zero;
            OuijaCamera = null; ActivePlanchette = null;
        }
    }
}
