using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WoodburySpectatorSync.Config;
using WoodburySpectatorSync.Coop;

namespace WoodburySpectatorSync
{
    public sealed partial class Plugin
    {
        // Opt-in paired fixture. Use real authored objects, the native pickup/click
        // callbacks and the selected test transport. Skip the earlier coffee recipe.
        private IEnumerator RunCarryProbe()
        {
            bool host = _settings.ModeSetting.Value == Mode.CoopHost;
            if (host)
            {
                yield return WaitForProbeLive("MainMenu");
                PlayerPrefs.SetInt(PlayerPrefKeys.FROM_MENU, 1);
                SceneManager.LoadSceneAsync("OfficeLayout");
            }
            yield return WaitForProbeLive("OfficeLayout");
            if (_developmentFailed) { ProbeCheck(false, "complete"); yield break; }
            if (host)
            {
                var player = PlayerController.GetInstance();
                var cupsSource = Object.FindObjectOfType<CupDispenser>(true);
                var lidsSource = Object.FindObjectOfType<LidDispenser>(true);
                Vector3 origin = Vector3.zero;
                bool ready = player != null && cupsSource != null && lidsSource != null && _coopHost.TryGetInteractionSource(out origin);
                ProbeCheck(ready, $"carry-native-props player={player != null} cups={cupsSource != null} lids={lidsSource != null}");
                if (!ready) { ProbeCheck(false, "complete"); yield break; }
                NativeInteraction.Click(player, cupsSource);
                var cup = player.GetHoldingObject() as CoffeeCup;
                ProbeCheck(cup != null, "carry-host-dispenser");
                if (cup == null) { ProbeCheck(false, "complete"); yield break; }
                yield return new WaitForSecondsRealtime(1.2f);
                cup.SetForUse();
                cup.transform.SetParent(null, true);
                cup.transform.position = origin + Vector3.up * .32f;
                cup.gameObject.layer = 0;
                yield return new WaitForSecondsRealtime(.8f);
                cup.coffeeItem = ICoffeeSequenceItem.CoffeeItem.HasCoffee;
                NativeInteraction.Click(player, lidsSource);
                var lid = player.GetHoldingObject() as Lid;
                ProbeCheck(lid != null, "carry-host-pickup");
                if (lid == null) { ProbeCheck(false, "complete"); yield break; }
                float until = Time.realtimeSinceStartup + 18;
                while (Time.realtimeSinceStartup < until && cup.coffeeItem != ICoffeeSequenceItem.CoffeeItem.HasLid)
                    yield return null;
                ProbeCheck(cup.coffeeItem == ICoffeeSequenceItem.CoffeeItem.HasLid &&
                    player.GetHoldingObject() == null && !lid.gameObject.activeSelf, "carry-host-consumed");
                yield return new WaitForSecondsRealtime(1);
                var machine = Object.FindObjectOfType<VendingMachineManager>();
                var prefabs = machine == null ? null : VendingMachineSceneSync.CanPrefabs(machine);
                if (prefabs == null || prefabs.Length == 0) { ProbeCheck(false, "complete"); yield break; }
                // Use the real vending prefab. The purchase dialogue is outside this fixture.
                var can = Object.Instantiate(prefabs[0], origin, Quaternion.identity).GetComponent<SodaPickable>();
                can.firstPersonController = machine.firstPersonController;
                yield return new WaitForSecondsRealtime(1.5f);
                NativeInteraction.Click(player, can);
                ProbeCheck(player.GetHoldingObject() == can, "carry-host-can");
                yield return new WaitForSecondsRealtime(1.5f);
                Object.Destroy(can.gameObject);
                yield return new WaitForSecondsRealtime(3);
                ProbeCheck(!_developmentFailed, "complete");
                yield break;
            }

            Lid carried = null;
            CoffeeCup brewed = null;
            float deadline = Time.realtimeSinceStartup + 15;
            while (Time.realtimeSinceStartup < deadline && (carried == null || brewed == null))
            {
                foreach (var lid in Object.FindObjectsOfType<Lid>()) if (_coopClientCoordinator.IsCarried(lid)) carried = lid;
                foreach (var cup in Object.FindObjectsOfType<CoffeeCup>()) if (cup.coffeeItem == ICoffeeSequenceItem.CoffeeItem.HasCoffee) brewed = cup;
                yield return new WaitForSecondsRealtime(.15f);
            }
            bool havePair = carried != null && brewed != null && carried.gameObject.activeInHierarchy;
            ProbeCheck(havePair, "carry-client-pickup");
            if (!havePair) yield break;
            yield return new WaitForSecondsRealtime(1.5f);
            ProbeCheck(_coopClientCoordinator.GripMatches(carried), "carry-client-grip");
            _coopClientCoordinator.ProbeInteraction(brewed);
            deadline = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < deadline && (carried.gameObject.activeSelf ||
                brewed.coffeeItem != ICoffeeSequenceItem.CoffeeItem.HasLid)) yield return null;
            ProbeCheck(!_coopClientCoordinator.IsCarried(carried) && !carried.gameObject.activeSelf &&
                brewed.coffeeItem == ICoffeeSequenceItem.CoffeeItem.HasLid, "carry-client-consumed");
            SodaPickable replica = null;
            deadline = Time.realtimeSinceStartup + 6;
            while (Time.realtimeSinceStartup < deadline && replica == null)
            {
                foreach (var can in Object.FindObjectsOfType<SodaPickable>())
                    if (_coopClientCoordinator.IsCarried(can)) replica = can;
                yield return new WaitForSecondsRealtime(.1f);
            }
            ProbeCheck(replica != null && !replica.enabled && replica.GetComponent<Rigidbody>().isKinematic &&
                replica.GetComponentInChildren<Renderer>() != null, "carry-client-can");
            if (replica == null) yield break;
            deadline = Time.realtimeSinceStartup + 4;
            while (Time.realtimeSinceStartup < deadline && replica.gameObject.activeSelf) yield return null;
            ProbeCheck(!replica.gameObject.activeSelf && !_coopClientCoordinator.IsCarried(replica), "carry-client-removed");
        }
    }
}
