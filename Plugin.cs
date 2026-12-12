using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;
using UnityEngine.InputSystem;

namespace ImprovisedAmmo
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        internal static ConfigEntry<Key> CycleKey;
        internal static ConfigEntry<bool> AutoFallback;
        internal static ConfigEntry<bool> SwapMagOnCycle;

        internal static string TablePath => Path.Combine(Paths.ConfigPath, PluginInfo.Guid + ".ammo.json");

        private void Awake()
        {
            Log = Logger;

            CycleKey = Config.Bind("Controls", "CycleKey", Key.B,
                "Cycle the held weapon's ammo: regular, then every improvised ammo you carry, then back to regular.");
            AutoFallback = Config.Bind("Gameplay", "AutoFallback", true,
                "When the real ammo pool is empty, reload with improvised rounds automatically (first available in the ammo table).");
            SwapMagOnCycle = Config.Bind("Gameplay", "SwapMagazineOnCycle", true,
                "Cycling unloads the magazine (rounds go back where they came from) and reloads with the new ammo.");

            Improvised.Table = AmmoTable.LoadOrCreate(TablePath);
            new Harmony(PluginInfo.Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded: {Improvised.Table.Ammo.Count} improvised ammo types, table at {TablePath}");
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb[CycleKey.Value].wasPressedThisFrame) return;

            var gm = StaticInstance<GameManager>.Instance;
            if (gm == null || gm.EquipmentManager == null) return;
            if (!(gm.EquipmentManager.CurrentHoldable is Weapon w)) return;
            var pool = Improvised.PoolOf(w);
            if (pool == WorldResources.None) return;

            var ui = StaticInstance<UIManager>.Instance;
            if (Improvised.Choices(w).Count == 0 && Improvised.Selected(pool) == null)
            {
                ui?.ShowSmallAlert(L.Get("alert.none"));
                return;
            }

            var next = Improvised.Cycle(w);
            ui?.ShowSmallAlert(next == null ? L.Get("alert.regular") : Describe(pool, next));

            if (SwapMagOnCycle.Value && !w.isReloading)
            {
                w.ReclaimAmmoToStorage();
                w.Reload();
            }
        }

        private static string Describe(WorldResources pool, AmmoDef a)
        {
            var traits = new List<string>();
            if (a.OnHitAttr != ItemAttributes.None) traits.Add(L.Get("fx." + a.OnHitAttr));
            if (a.Knockback >= 2f) traits.Add(L.Get("fx.knockback"));
            if (a.Bounces > 0) traits.Add(L.Get("fx.bounce"));
            if (a.Pierce > 0) traits.Add(L.Get("fx.pierce"));
            if (a.Gravity > 0f) traits.Add(L.Get("fx.arc"));

            string line = L.Format("alert.ammo", a.Id.GetAsset().LocalizedDisplayName, Improvised.Table.RoundsPerItem(pool, a),
                UnityEngine.Mathf.RoundToInt(a.Damage * 100f));
            return traits.Count > 0 ? line + " · " + string.Join(", ", traits) : line;
        }
    }
}
