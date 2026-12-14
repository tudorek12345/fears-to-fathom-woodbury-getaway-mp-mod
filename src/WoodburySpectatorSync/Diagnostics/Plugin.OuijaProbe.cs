using System;
using System.Collections;
using System.Reflection;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Coop;

namespace WoodburySpectatorSync
{
    public sealed partial class Plugin
    {
        // Opt-in paired diagnostic. Enter the native basement test route from
        // the supported oven checkpoint. Advance conversations explicitly so
        // this verifies the game callbacks without claiming natural progression.
        private IEnumerator RunOuijaProbe()
        {
            if (_settings.ModeSetting.Value != Mode.CoopHost)
            {
                yield return ObserveOuijaGuest();
                yield break;
            }
            yield return WaitForProbeLive("MainMenu");
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
            CheckpointRuntime.PrepareEntry("CabinScene", 10, 1);
            SceneManager.LoadSceneAsync("CabinScene");
            yield return WaitForProbeLive("CabinScene");
            var manager = UnityEngine.Object.FindObjectOfType<CabinGameManager>();
            ProbeCheck(manager != null && NativeCheckpointReady("CabinScene", 10), "ouija-host-kitchen");
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }

            // Kitchen setup already started the oven. The all-in-one basement
            // shortcut starts it again and that delayed callback pulls Mike out
            // of his chair. Use only its native player/NPC setup here.
            if (DialogueManager.isConversationActive) DialogueManager.StopConversation();
            yield return new WaitForSecondsRealtime(1);
            var mike = UnityEngine.Object.FindObjectOfType<MikeCabinCookController>();
            if (mike == null) { ProbeCheck(false, "ouija-host-mike"); ProbeCheck(false, "complete"); yield break; }
            manager.CurrentSequence = SequenceType.PlayingOuija;
            manager.ChangePlayerState(CabinGameManager.PlayerState.SittingAtSittablePlace);
            mike.TestingModeStartOnBasementTable();
            manager.cabinPlayerController.TestingModeStartOnBasementTable();
            typeof(CabinGameManager).GetField("isPlayingOuija", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(manager, true);
            float deadline = Time.realtimeSinceStartup + 20;
            while (!CabinBoardGameSync.AtOuijaTable && Time.realtimeSinceStartup < deadline) yield return null;
            var board = UnityEngine.Object.FindObjectOfType<OuijaController>();
            ProbeCheck(CabinBoardGameSync.AtOuijaTable && board != null && board.isActiveAndEnabled, "ouija-host-seat");
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
            yield return new WaitForSecondsRealtime(2);
            int yes = 0, rounds = 0;
            Action reached = () => ++yes;
            Action<int> ended = round => { if (round == rounds) ++rounds; };
            board.OnReachingYesPoint += reached;
            board.OnRoundEnd += ended;
            manager.StartOuijaMiniGame();
            yield return new WaitForSecondsRealtime(4);
            var piece = CabinBoardGameSync.ActivePlanchette;
            ProbeCheck(piece != null && CabinBoardGameSync.GuestMovesApplied > 0 && piece.localPosition.sqrMagnitude > 0,
                "ouija-host-input applied=" + CabinBoardGameSync.GuestMovesApplied +
                " offset=" + (piece != null ? piece.localPosition.ToString("F4") : "missing"));
            ProbeCheck(CabinBoardGameSync.ProbeBoardView(out var view), "ouija-host-view " + view);
            CaptureBoardView("ouija-host", CabinBoardGameSync.OuijaCamera);
            deadline = Time.realtimeSinceStartup + 40;
            while (yes == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            ProbeCheck(yes == 1, "ouija-host-yes");
            yield return new WaitForSecondsRealtime(3);
            for (int i = 1; i <= 2 && !_developmentFailed; i++)
            {
                if (DialogueManager.isConversationActive) DialogueManager.StopConversation();
                yield return null;
                int before = CabinBoardGameSync.GuestMovesApplied;
                manager.ContinueOuijaMinigame();
                deadline = Time.realtimeSinceStartup + 35;
                while (rounds < i && Time.realtimeSinceStartup < deadline) yield return null;
                ProbeCheck(rounds == i && CabinBoardGameSync.GuestMovesApplied > before, "ouija-host-round=" + i);
                yield return new WaitForSecondsRealtime(1);
            }
            board.OnReachingYesPoint -= reached;
            board.OnRoundEnd -= ended;
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
            if (DialogueManager.isConversationActive) DialogueManager.StopConversation();
            yield return null;
            manager.BoxFallsAndMikeRunsUp();
            deadline = Time.realtimeSinceStartup + 20;
            while (manager.CurrentSequence != SequenceType.Eating && Time.realtimeSinceStartup < deadline) yield return null;
            ProbeCheck(manager.CurrentSequence == SequenceType.Eating && CabinBoardGameSync.AtOuijaTable &&
                CabinBoardGameSync.ActivePlanchette == null, "ouija-host-scare");
            yield return new WaitForSecondsRealtime(2);
            if (DialogueManager.isConversationActive) DialogueManager.StopConversation();
            // The testing shortcut does not supply the held box that the
            // native get-up coroutine consumes. Use the scene's Ouija pickup.
            var player = manager.cabinPlayerController;
            if (player.GetHoldingObject() == null)
            {
                foreach (var box in Resources.FindObjectsOfTypeAll<BoardGame>())
                {
                    if (box.gameObject.scene != manager.gameObject.scene || box.type != BoardGameType.Ouija) continue;
                    var pickup = box.GetComponent<Holdable>();
                    if (pickup == null) continue;
                    typeof(PlayerController).GetField("currentHoldingObject", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.SetValue(player, pickup);
                    break;
                }
            }
            var held = player.GetHoldingObject();
            ProbeCheck(held != null && held.GetComponent<BoardGame>()?.type == BoardGameType.Ouija, "ouija-host-pickup");
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
            player.MoveBackFromBasementTable();
            yield return new WaitForSecondsRealtime(5);
            ProbeCheck(ProbeLive && !CabinBoardGameSync.AtOuijaTable && player.GetHoldingObject() == null &&
                UnityEngine.Object.FindObjectOfType<FirstPersonController>() != null, "ouija-host-release");
            ProbeCheck(!_developmentFailed, "complete");
        }

        private IEnumerator ObserveOuijaGuest()
        {
            float deadline = Time.realtimeSinceStartup + 360;
            while (CabinBoardGameSync.GuestTurn != 1 && Time.realtimeSinceStartup < deadline) yield return null;
            int first = CabinBoardGameSync.ReceivedBoardFrame;
            CabinBoardGameSync.ProbeMouse = () => new Vector3(.35f, -.2f, 0);
            yield return new WaitForSecondsRealtime(3);
            var piece = CabinBoardGameSync.ActivePlanchette;
            var camera = CabinBoardGameSync.OuijaCamera;
            var board = UnityEngine.Object.FindObjectOfType<OuijaController>();
            var point = camera != null && piece != null ? camera.WorldToViewportPoint(piece.position) : Vector3.zero;
            ProbeCheck(ProbeLive && camera != null && camera.isActiveAndEnabled && board != null && !board.enabled &&
                piece != null && piece.localPosition.sqrMagnitude > 0 && point.z > 0 && point.x > 0 && point.x < 1 &&
                point.y > 0 && point.y < 1 && CabinBoardGameSync.ReceivedBoardFrame > first + 2,
                "ouija-client-follow frames=" + (CabinBoardGameSync.ReceivedBoardFrame - first) + " viewport=" + point +
                " offset=" + (piece != null ? piece.localPosition.ToString("F4") : "missing"));
            ProbeCheck(CabinBoardGameSync.ProbeBoardView(out var view), "ouija-client-view " + view);
            CaptureBoardView("ouija-client", camera);
            bool scare = false;
            deadline = Time.realtimeSinceStartup + 160;
            var manager = UnityEngine.Object.FindObjectOfType<CabinGameManager>();
            while (CabinBoardGameSync.AtOuijaTable && Time.realtimeSinceStartup < deadline)
            {
                if (manager != null && manager.CurrentSequence == SequenceType.Eating) scare = true;
                yield return null;
            }
            CabinBoardGameSync.ProbeMouse = null;
            ProbeCheck(ProbeLive && scare && !CabinBoardGameSync.AtOuijaTable && CabinBoardGameSync.GuestTurn == 0 &&
                UnityEngine.Object.FindObjectOfType<FirstPersonController>() != null, "ouija-client-release");
        }

        private Camera _captureBoardCamera;
        private string _captureBoardName;
        private void CaptureBoardView(string name, Camera camera)
        {
            _captureBoardName = name;
            _captureBoardCamera = camera;
        }

        private void FlushBoardCapture()
        {
            if (_captureBoardName == null) return;
            var camera = _captureBoardCamera;
            string name = _captureBoardName;
            _captureBoardName = null;
            _captureBoardCamera = null;
            string directory = Environment.GetEnvironmentVariable("WSS_CAPTURE_MENU");
            if (string.IsNullOrEmpty(directory) || camera == null) return;
            System.IO.Directory.CreateDirectory(directory);
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var frame = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                frame.Apply();
                var encode = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")
                    .GetMethod("EncodeToPNG", new[] { typeof(Texture2D) });
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, name + ".png"), (byte[])encode.Invoke(null, new object[] { frame }));
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                Destroy(frame);
            }
        }
    }
}
