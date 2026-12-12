using System.Collections.Generic;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Units;
using PerfectRandom.Sulfur.Core.Weapons;
using UnityEngine;

namespace ImprovisedAmmo
{
    /// What improvised rounds change in a fight beyond the projectile itself:
    ///  - weapon XP: a kill's XP is split between the weapons that hurt the enemy (Npc.DistributeExperience);
    ///    each weapon's share is scaled by how much of its damage came from improvised rounds, and which ones.
    ///  - same kind: a body or machine part fired at the kind of enemy that drops it gets extra crit chance
    ///    (the game's own crit: double damage and crit feedback). An enemy's kind is read from its hitboxes'
    ///    organ drops, so it works for every enemy without a hand-made list.
    [HarmonyPatch]
    internal static class CombatPatches
    {
        // ------------------------------------------------------------------ same kind

        private static readonly Dictionary<UnitSO, HashSet<ItemId>> kinCache = new Dictionary<UnitSO, HashSet<ItemId>>();

        private static HashSet<ItemId> KindOf(Npc npc)
        {
            var key = npc.unitSO;
            if (key != null && kinCache.TryGetValue(key, out var set)) return set;
            set = new HashSet<ItemId>();
            foreach (var mesh in npc.GetComponentsInChildren<Hitmesh>(true))
            {
                if (mesh.hitShapes != null)
                    foreach (var shape in mesh.hitShapes)
                        if (shape.organItems != null)
                            foreach (var def in shape.organItems)
                                if (def != null) set.Add(def.id);
                if (mesh.organItemsOnDisable != null)
                    foreach (var id in mesh.organItemsOnDisable) set.Add(id);
            }
            if (key != null) kinCache[key] = set;
            return set;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Unit), nameof(Unit.ReceiveDamage),
            new[] { typeof(float), typeof(DamageSourceData), typeof(Hitmesh.Data), typeof(Vector3?) })]
        private static void ReceiveDamage(Unit __instance, ref DamageSourceData sourceData)
        {
            if (Plugin.KinCrit.Value <= 0f || !sourceData.isPlayer || sourceData.melee) return;
            if (!(__instance is Npc npc) || !npc.IsAlive) return;
            var w = sourceData.sourceWeapon;
            if (w == null || !WeaponPatches.Firing.TryGetValue(w, out var a) || !a.Kin) return;
            if (KindOf(npc).Contains(a.Id))
                sourceData.critChance = Mathf.Min(1f, sourceData.critChance + Plugin.KinCrit.Value);
        }

        // ------------------------------------------------------------------ weapon XP

        private class Share { public float Total, Weighted; }
        private static readonly Dictionary<Npc, Dictionary<Weapon, Share>> damage = new Dictionary<Npc, Dictionary<Weapon, Share>>();
        private static Npc distributing;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Npc), nameof(Npc.RegisterExpAttributionDamage))]
        private static void RegisterDamage(Npc __instance, Weapon weapon, float damage)
        {
            if (weapon == null || damage <= 0f || !Improvised.IsPlayerWeapon(weapon)) return;
            if (!CombatPatches.damage.TryGetValue(__instance, out var byWeapon))
                CombatPatches.damage[__instance] = byWeapon = new Dictionary<Weapon, Share>();
            if (!byWeapon.TryGetValue(weapon, out var share)) byWeapon[weapon] = share = new Share();
            float factor = WeaponPatches.Firing.TryGetValue(weapon, out var a) ? Mathf.Max(0f, a.Xp * Plugin.XpScale.Value) : 1f;
            share.Total += damage;
            share.Weighted += damage * factor;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Npc), nameof(Npc.DistributeExperience))]
        private static void DistributeStart(Npc __instance) => distributing = __instance;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Npc), nameof(Npc.DistributeExperience))]
        private static void DistributeEnd(Npc __instance)
        {
            distributing = null;
            damage.Remove(__instance);
            if (damage.Count > 64) // enemies that despawned without dying to the player
            {
                var dead = new List<Npc>();
                foreach (var k in damage.Keys) if (k == null) dead.Add(k);
                foreach (var k in dead) damage.Remove(k);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Weapon), nameof(Weapon.AddExperience))]
        private static void AddExperience(Weapon __instance, ref float experienceIncrease)
        {
            if (distributing == null || !damage.TryGetValue(distributing, out var byWeapon)) return;
            if (byWeapon.TryGetValue(__instance, out var share) && share.Total > 0f)
                experienceIncrease *= share.Weighted / share.Total;
        }
    }
}
