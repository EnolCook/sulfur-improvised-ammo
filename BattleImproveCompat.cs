using System;
using BepInEx.Bootstrap;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.Weapons;

namespace ImprovisedAmmo
{
    /// Battle Improvements (ryuka_labs) shows damage numbers labelled "<damage type> <caliber> Bullet".
    /// Improvised rounds go through the weapon's own caliber, so they read "Normal 9mm Bullet".
    /// When that mod is loaded, its label builder is postfixed to name the item actually fired instead.
    /// Applied by hand (no [HarmonyPatch]) so nothing happens when the mod is absent.
    internal static class BattleImproveCompat
    {
        internal const string Guid = "BattleImprove";
        private const string Target = "BattleImprove.Patcher.TakeHitPatcher.ClientHitFeedback:DescribeDamage";

        public static void Apply(Harmony harmony)
        {
            if (!Plugin.BattleImproveLabels.Value || !Chainloader.PluginInfos.ContainsKey(Guid)) return;
            try
            {
                var method = AccessTools.Method(Target);
                if (method == null)
                {
                    Plugin.Log.LogWarning("Battle Improvements found, but not its damage label method (it changed?). Its numbers will keep the caliber name.");
                    return;
                }
                harmony.Patch(method, postfix: new HarmonyMethod(typeof(BattleImproveCompat), nameof(Postfix)));
                Plugin.Log.LogInfo("Battle Improvements found: its damage numbers name the improvised item fired.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Battle Improvements compatibility skipped: {e.Message}");
            }
        }

        private static void Postfix(DamageTypes damageType, Weapon weapon, bool melee, ref string __result)
        {
            try
            {
                if (melee || weapon == null || !WeaponPatches.Firing.TryGetValue(weapon, out var a)) return;
                var def = a.Id.GetAsset();
                if (def == null) return;
                string name = def.LocalizedDisplayName;
                if (damageType == DamageTypes.Normal || damageType == DamageTypes.None)
                {
                    __result = name;
                    return;
                }
                var type = AssetAccess.GetAsset(damageType);
                string label = type != null && !string.IsNullOrEmpty(type.shortLabel) ? type.shortLabel : damageType.ToString();
                __result = label + " " + name;
            }
            catch
            {
                // keep their label
            }
        }
    }
}
