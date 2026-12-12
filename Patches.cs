using System.Collections.Generic;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.Weapons;
using Unity.Mathematics;
using UnityEngine;

namespace ImprovisedAmmo
{
    [HarmonyPatch]
    internal static class WeaponPatches
    {
        /// What the weapon's last trigger pull fired (read while the projectile is built and launched).
        internal static readonly Dictionary<Weapon, AmmoDef> Firing = new Dictionary<Weapon, AmmoDef>();

        /// The pool a reload looks at: improvised rounds when they are in use.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Holdable), nameof(Holdable.GetStoredAmmo))]
        private static void GetStoredAmmo(Holdable __instance, ref int __result)
        {
            if (!(__instance is Weapon w)) return;
            var a = Improvised.Current(w);
            if (a == null) return;
            __result = Improvised.Available(Improvised.PoolOf(w), a);
            w.ammoInStorage = __result;
            if (w.Animator != null)
            {
                w.Animator.SetInteger("StoredAmmo", __result);
                w.Animator.SetInteger("AmmoPool", __result);
            }
        }

        /// Reload (negative) draws improvised rounds; unloading (positive) sends improvised rounds back to
        /// the loose pool instead of minting real ammo.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.ModifyStoredAmmo))]
        private static bool ModifyStoredAmmo(Weapon __instance, ref int modification)
        {
            var w = __instance;
            var pool = Improvised.PoolOf(w);
            if (pool == WorldResources.None || modification == 0) return true;

            if (modification < 0)
            {
                var a = Improvised.Current(w);
                if (a == null) return true;
                Improvised.PushLoaded(w, a, Improvised.Take(pool, a, -modification));
                w.UpdateAmmo();
                return false;
            }

            Improvised.Clamp(w);
            modification -= Improvised.PopLoaded(w, modification, returnToLoose: true);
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
            if (Improvised.PoolOf(__instance) == WorldResources.None) return;
            Improvised.Clamp(__instance);
            var top = Improvised.Top(__instance);
            if (top != null) Firing[__instance] = top; else Firing.Remove(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.Shoot))]
        private static void ShootPostfix(Weapon __instance, int __state)
        {
            if (!Firing.ContainsKey(__instance)) return;
            int used = Mathf.Max(0, __state - __instance.iAmmoCurrent);
            Improvised.PopLoaded(__instance, used, returnToLoose: false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.GetDamage))]
        private static void GetDamage(Weapon __instance, ref float __result)
        {
            if (Firing.TryGetValue(__instance, out var a)) __result *= a.Damage;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.OnUnselected))]
        private static void OnUnselected(Weapon __instance)
        {
            Firing.Remove(__instance);
        }
    }

    /// Gives each improvised round its own behaviour, using the game's own projectile features:
    /// on-hit statuses (the same attributes enchantments use), projectile visuals, arcs, bounces, piercing.
    [HarmonyPatch(typeof(ProjectileSystem), nameof(ProjectileSystem.StartProjectile))]
    internal static class ProjectilePatch
    {
        private static void Prefix(ref ProjectileRay projState, ref ProjectileData projData, ref ProjectileCustomVisuals customVisualsPrefab)
        {
            var w = projData.sourceWeapon;
            if (w == null || !WeaponPatches.Firing.TryGetValue(w, out var a)) return;

            projState.velocity *= a.Speed;
            if (a.Gravity > 0f) projState.gravity = ProjectileRay.GRAVITY * a.Gravity;
            projState.knockbackPower *= a.Knockback;
            projState.radius *= a.Size;

            if (a.Bounces > 0)
            {
                projState.bounceHits = Mathf.Max(projState.bounceHits, a.Bounces);
                projState.bounciness = Mathf.Max(projState.bounciness, 0.6f);
            }
            if (a.Pierce > 0 && projState.penetrationsLeft < a.Pierce)
            {
                projState.penetrationBehavior = PenetrationBehavior.Constant;
                projState.penetrationsLeft = a.Pierce;
                projState.penetrationDamageMultiplier = Mathf.Max(projState.penetrationDamageMultiplier, 1f);
            }

            if (a.OnHitAttr != ItemAttributes.None)
            {
                var attr = a.OnHitAttr.GetAsset();
                if (attr != null)
                {
                    if (attr.projEffectDefinition != null && projState.effect == ProjectileEffect.None)
                        attr.projEffectDefinition.ApplyToProjectile(ref projState, ref projData);

                    var mod = attr.applyAttributeModifier;
                    if (mod != null && mod.attribute != EntityAttributes.None && projData.modifiersOnHit.Length < projData.modifiersOnHit.Capacity)
                    {
                        projData.modifiersOnHit.Add(new ModifierData
                        {
                            attribute = mod.attribute,
                            modType = mod.modType,
                            value = mod.value * a.OnHitStrength,
                            procChance = a.OnHitChance > 0f ? a.OnHitChance : mod.procChance,
                        });
                    }
                }
            }

            if (a.VisualAttr != ItemAttributes.None)
            {
                var visual = a.VisualAttr.GetAsset();
                if (visual != null && visual.customVisualsPrefab != null)
                {
                    customVisualsPrefab = visual.customVisualsPrefab;
                    projState.drawDefaultBullet = a.VisualAttr == ItemAttributes.ProjectileSnowmanHead;
                }
            }

            if (a.TintColor is Color c)
            {
                projState.color = new float3(c.r, c.g, c.b);
                projState.coreColor = math.lerp(projState.color, new float3(1f, 1f, 1f), 0.35f);
                projState.hasCustomColors = true;
            }
        }
    }

    /// While the ammo menu is open the wheel moves its highlight instead of switching weapons.
    [HarmonyPatch(typeof(PerfectRandom.Sulfur.Core.Input.InputReader), nameof(PerfectRandom.Sulfur.Core.Input.InputReader.SelectByScroll))]
    internal static class ScrollPatch
    {
        private static bool Prefix(PerfectRandom.Sulfur.Core.Input.InputReader __instance, UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            float y = context.ReadValue<Vector2>().y * __instance.mouseScrollMultiplier;
            return !Plugin.MenuScroll(y);
        }
    }

    /// HUD: shows the improvised stock and the item's icon, tinted, instead of the real pool. The improvised ammo
    /// shown is what the next reload uses, or, once that stock is spent, what is still in the magazine (so loading
    /// your last item doesn't flip the HUD back to regular ammo while you're still firing it).
    [HarmonyPatch(typeof(AmmoCounter))]
    internal static class HudPatches
    {
        private static Weapon HeldWeapon =>
            StaticInstance<GameManager>.Instance?.EquipmentManager?.CurrentHoldable as Weapon;

        private static readonly Dictionary<AmmoCounter, Color> textColor = new Dictionary<AmmoCounter, Color>();
        private static readonly Color DefaultTint = new Color(0.62f, 0.85f, 0.45f, 1f);

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AmmoCounter.SetStorageAmount))]
        private static void SetStorageAmount(AmmoCounter __instance, ref int amount)
        {
            var w = HeldWeapon;
            var a = w != null ? Improvised.Current(w) : null;
            if (a == null && w != null && Improvised.PoolOf(w) != WorldResources.None)
            {
                Improvised.Clamp(w);
                a = Improvised.Top(w);
            }
            var text = __instance.storageText;
            if (text != null && !textColor.ContainsKey(__instance)) textColor[__instance] = text.color;

            if (a != null)
            {
                amount = Improvised.Available(Improvised.PoolOf(w), a);
                if (__instance.ammoTypeIcon != null) __instance.ammoTypeIcon.sprite = a.Id.GetAsset().artwork;
                __instance.lastAmmoResource = WorldResources.None; // so the real icon comes back afterwards
                __instance.lastStorageAmount = -1;
            }
            if (text != null)
            {
                var tint = a?.TintColor ?? DefaultTint;
                text.color = a != null ? Color.Lerp(tint, Color.white, 0.35f) : textColor[__instance];
            }
        }
    }
}
