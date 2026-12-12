using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;
using UnityEngine;

namespace ImprovisedAmmo
{
    /// Keeps the improvised pouch in step with the game's own inventory saves (see Improvised persistence notes).
    [HarmonyPatch]
    internal static class SavePatches
    {
        /// Inventory + ammo pools are about to be saved: save the pouch with them.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.SaveInventoryData))]
        private static void SaveInventoryData()
        {
            if (StaticInstance<UIManager>.Instance?.PlayerBackpackGrid == null) return; // the game skips the save too
            Improvised.WriteTo(SulfurSaveState.active.PLAYER_RECORDS);
        }

        /// The saved copy of a weapon keeps only its real rounds; its improvised rounds are in the saved pouch.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(InventoryItem), nameof(InventoryItem.GetSerialized))]
        private static void GetSerialized(InventoryItem __instance, InventoryData __result)
        {
            int n = Improvised.LoadedIn(__instance);
            if (n > 0 && __result != null) __result.currentAmmo = Mathf.Max(0, __result.currentAmmo - n);
        }

        /// Inventory is rebuilt from the save: the pouch too.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadEquipmentData))]
        private static void LoadEquipmentData()
        {
            Improvised.ReadFrom(SulfurSaveState.active.PLAYER_RECORDS);
        }

        /// A weapon from the save spawns in the player's hands with its real rounds: refill its improvised ones,
        /// so changing level doesn't leave an empty magazine.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EquipmentManager), nameof(EquipmentManager.AddUsableToHands))]
        private static void AddUsableToHands(EquipmentManager __instance, InventoryItem inventoryItem, InventorySlot slot)
        {
            if (inventoryItem == null || !__instance.instancedItems.TryGetValue(inventoryItem, out var go) || go == null) return;
            var w = go.GetComponent<Weapon>();
            if (w != null) Improvised.RestoreMagazine(inventoryItem, slot, w);
        }

        /// Death on Medium/Hard empties the carried ammo pools: the pouch goes with them.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LootManager), nameof(LootManager.ClearAllResources))]
        private static void ClearAllResources() => Improvised.ClearLoose();

        /// Death wipes, insurance and scripted removals take the weapon away: its improvised rounds are lost,
        /// not refunded to the pouch by OnDestroy.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(InventoryItem), nameof(InventoryItem.GetRemovedByExternalFactor))]
        private static void GetRemovedByExternalFactor(InventoryItem __instance) => Improvised.DiscardLoaded(__instance);

        /// Hardcore death erases the saved inventory and pools: the pouch too.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.ClearPlayerInventoryAndResources))]
        private static void ClearPlayerInventoryAndResources()
        {
            if (GlobalSettings.Debug.KeepInventoryOnDeath) return;
            Improvised.ClearAll();
            Improvised.WriteTo(SulfurSaveState.active.PLAYER_RECORDS);
        }

        /// A dropped weapon would carry its improvised rounds as real ones: unload them into the pouch first.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(InventoryItem), nameof(InventoryItem.DropFromPlayer))]
        private static void DropFromPlayer(InventoryItem __instance)
        {
            var item = __instance;
            if (!item.OwnedByPlayer || (item.paperdollSlot != null && item.paperdollSlot.lockedSlot)) return;
            var station = item.inventoryUI != null ? item.inventoryUI.CurrentServiceStation : null;
            if (station != null && station.DisableItemDrop) return;

            int n = Improvised.UnloadIntoPouch(item);
            if (n <= 0) return;
            var go = StaticInstance<GameManager>.Instance.EquipmentManager?.GetInstancedInventoryItem(item);
            var w = go != null ? go.GetComponent<Weapon>() : null;
            if (w != null) w.iAmmoCurrent = Mathf.Max(0, w.iAmmoCurrent - n);
            item.currentAmmo = Mathf.Max(0, item.currentAmmo - n);
        }

        /// Sold, destroyed, or torn down on a level change: improvised rounds never vanish with the weapon.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(InventoryItem), nameof(InventoryItem.OnDestroy))]
        private static void OnDestroy(InventoryItem __instance)
        {
            Improvised.UnloadIntoPouch(__instance);
        }
    }
}
