using System.Collections.Generic;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Weapons;
using UnityEngine;

namespace ImprovisedAmmo
{
    [HarmonyPatch]
    internal static class WeaponPatches
    {
        /// Weapons whose last trigger pull fired an improvised round (read by GetDamage during dispatch).
        private static readonly HashSet<Weapon> firingImprovised = new HashSet<Weapon>();
        private static readonly Dictionary<Weapon, float> baseSpeed = new Dictionary<Weapon, float>();

        /// The pool a reload looks at: improvised rounds when active.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Holdable), nameof(Holdable.GetStoredAmmo))]
        private static void GetStoredAmmo(Holdable __instance, ref int __result)
        {
            if (!(__instance is Weapon w) || !Improvised.Active(w, out var sub)) return;
            __result = Improvised.Available(sub);
            w.ammoInStorage = __result;
            if (w.Animator != null)
            {
                w.Animator.SetInteger("StoredAmmo", __result);
                w.Animator.SetInteger("AmmoPool", __result);
            }
        }

        /// Reload (negative) draws improvised rounds; unloading (positive) returns improvised rounds
        /// to the loose pool instead of minting real ammo.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.ModifyStoredAmmo))]
        private static bool ModifyStoredAmmo(Weapon __instance, ref int modification)
        {
            var w = __instance;
            var sub = Improvised.For(w);
            if (sub == null || modification == 0) return true;

            if (modification < 0)
            {
                if (!Improvised.Active(w, out _)) return true;
                int taken = Improvised.Take(sub, -modification);
                Improvised.SetLoaded(w, Improvised.LoadedIn(w) + taken);
                w.UpdateAmmo();
                return false;
            }

            int loaded = Improvised.LoadedIn(w);
            if (loaded <= 0) return true;
            int back = Mathf.Min(modification, loaded);
            Improvised.SetLoaded(w, loaded - back);
            Improvised.GiveBack(sub, back);
            modification -= back;
            if (modification > 0) return true;
            w.UpdateAmmo();
            return false;
        }

        /// Improvised rounds sit on top of the magazine: they fire first.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.Shoot))]
        private static void ShootPrefix(Weapon __instance, out int __state)
        {
            __state = __instance.iAmmoCurrent;
            var sub = Improvised.For(__instance);
            bool impro = sub != null && Improvised.LoadedIn(__instance) > 0;
            if (impro) firingImprovised.Add(__instance); else firingImprovised.Remove(__instance);

            // Slower, lobbier shots while improvised; restore whatever the weapon had before.
            if (impro && !baseSpeed.ContainsKey(__instance))
            {
                baseSpeed[__instance] = __instance.bulletSpeed;
                __instance.bulletSpeed *= sub.Speed;
            }
            else if (!impro && baseSpeed.TryGetValue(__instance, out var speed))
            {
                __instance.bulletSpeed = speed;
                baseSpeed.Remove(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.Shoot))]
        private static void ShootPostfix(Weapon __instance, int __state)
        {
            if (!firingImprovised.Contains(__instance)) return;
            int used = Mathf.Max(0, __state - __instance.iAmmoCurrent);
            Improvised.SetLoaded(__instance, Mathf.Max(0, Improvised.LoadedIn(__instance) - used));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.GetDamage))]
        private static void GetDamage(Weapon __instance, ref float __result)
        {
            if (!firingImprovised.Contains(__instance)) return;
            var sub = Improvised.For(__instance);
            if (sub != null) __result *= sub.Damage;
        }
    }

    /// HUD: show the improvised stock and the substitute's icon instead of the empty real pool.
    [HarmonyPatch(typeof(AmmoCounter))]
    internal static class HudPatches
    {
        private static Weapon HeldWeapon =>
            StaticInstance<GameManager>.Instance?.EquipmentManager?.CurrentHoldable as Weapon;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AmmoCounter.SetStorageAmount))]
        private static void SetStorageAmount(AmmoCounter __instance, ref int amount)
        {
            var w = HeldWeapon;
            bool active = Improvised.Active(w, out var sub);
            if (active)
            {
                amount = Improvised.Available(sub);
                if (__instance.ammoTypeIcon != null) __instance.ammoTypeIcon.sprite = sub.Item.GetAsset().artwork;
                __instance.lastAmmoResource = WorldResourcesNone; // force the real icon back later
            }
            var text = __instance.storageText;
            if (text == null) return;
            if (!textColor.ContainsKey(__instance)) textColor[__instance] = text.color;
            text.color = active ? ImprovisedTint : textColor[__instance];
        }

        private static readonly Color ImprovisedTint = new Color(0.62f, 0.85f, 0.45f, 1f);
        private static readonly Dictionary<AmmoCounter, Color> textColor = new Dictionary<AmmoCounter, Color>();

        private static readonly PerfectRandom.Sulfur.Core.Stats.WorldResources WorldResourcesNone =
            PerfectRandom.Sulfur.Core.Stats.WorldResources.None;
    }
}
