using UnityEngine;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    public sealed class CoopClientInteractor
    {
        private readonly CoopClient _client;
        private readonly float _range;
        private readonly System.Func<bool> _suppressWorldClick;

        public CoopClientInteractor(CoopClient client, System.Func<bool> suppressWorldClick = null, float range = 3f)
        {
            _client = client;
            _suppressWorldClick = suppressWorldClick;
            _range = range;
        }

        internal void Update(Camera camera, int session, int generation, HoldableSync items)
        {
            if (WoodburySpectatorSync.UI.DeveloperMenu.InputCaptured) return;
            if (_client == null || !_client.IsConnected || camera == null) return;

            if (Input.GetMouseButtonDown(0))
            {
                if (_suppressWorldClick != null && _suppressWorldClick())
                {
                    return;
                }

                var ray = camera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit, _range))
                {
                    var interactable = hit.collider.GetComponent<Iinteractable>();
                    if (interactable == null)
                    {
                        interactable = hit.collider.GetComponentInParent<Iinteractable>();
                    }
                    if (interactable == null)
                    {
                        interactable = hit.collider.GetComponentInChildren<Iinteractable>();
                    }
                    if (interactable != null)
                    {
                        Request(interactable, session, generation, items);
                    }
                }
            }
        }

        internal void Request(Iinteractable target, int session, int generation, HoldableSync items)
        {
            var path = items.Path(target.gameObject.transform);
            _client.Enqueue(new InteractRequestMessage(1, path, 0, session, generation));
        }
    }

    // Let PlayerController.Interact provide the real removal delegate, phone/dialogue
    // checks and the shared click cooldown. Never replace the host's own aim target.
    internal static class NativeInteraction
    {
        private const System.Reflection.BindingFlags Instance =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        private static readonly System.Reflection.FieldInfo Target = typeof(PlayerController).GetField("objectToInteract", Instance);
        private static readonly System.Reflection.MethodInfo Interact = typeof(PlayerController).GetMethod("Interact", Instance);

        internal static void ClearTarget(PlayerController player)
        {
            if (player != null) Target?.SetValue(player, null);
        }

        internal static void Click(PlayerController player, Iinteractable target)
        {
            if (player == null || !player.isActiveAndEnabled || target == null || Target == null || Interact == null) return;
            var saved = Target.GetValue(player);
            try
            {
                Target.SetValue(player, target);
                Interact.Invoke(player, null);
            }
            finally { if (player != null) Target.SetValue(player, saved); }
        }
    }
}
