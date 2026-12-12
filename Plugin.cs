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
    [BepInDependency(BattleImproveCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        internal static ConfigEntry<Key> CycleKey;
        internal static ConfigEntry<bool> AutoFallback;
        internal static ConfigEntry<bool> SwapMagOnCycle;
        internal static ConfigEntry<float> SwapDelay;
        internal static ConfigEntry<bool> BattleImproveLabels;
        internal static ConfigEntry<float> HoldTime;
        internal static ConfigEntry<float> XpScale;
        internal static ConfigEntry<float> KinCrit;

        // The magazine swap waits until the player stops cycling, so browsing with the key eats nothing.
        private Weapon pendingSwap;
        private float pendingSwapAt;

        // Tap the cycle key = next ammo; hold it = ammo menu, wheel to pick, release to load.
        private float keyDownAt = -1f;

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
            SwapDelay = Config.Bind("Gameplay", "SwapDelay", 0.8f,
                "Seconds to wait after the last cycle key press before swapping the magazine. Cycling through the list " +
                "within that time only selects: no item is used until you settle on one.");
            HoldTime = Config.Bind("Controls", "HoldForMenu", 0.25f,
                "Hold the cycle key this long (seconds) to open the ammo menu: mouse wheel to pick, release to load. " +
                "A shorter tap cycles to the next ammo. 0 = no menu, the key only cycles.");

            XpScale = Config.Bind("Gameplay", "ImprovisedXpScale", 1f,
                "Multiplier on the weapon XP earned with improvised rounds (each ammo has its own share in the ammo file, " +
                "from 25% for abundant junk to 80% for rare loot). 0 = improvised kills give the weapon no XP.");
            KinCrit = Config.Bind("Gameplay", "SameKindCritChance", 0.5f,
                "Extra crit chance (0-1) when a body or machine part is fired at the kind of enemy it comes from " +
                "(goblin skin at goblins, robot plate at robots...). Crits deal double damage, like the game's own.");
            BattleImproveLabels = Config.Bind("Compatibility", "BattleImprovementsLabels", true,
                "With Battle Improvements installed, its damage numbers show the improvised item fired " +
                "(\"Velvet Bell 42\") instead of the weapon's caliber (\"Normal 9mm Bullet 42\").");

            Improvised.Table = AmmoTable.LoadOrCreate(TablePath);
            var harmony = new Harmony(PluginInfo.Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            BattleImproveCompat.Apply(harmony);
            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded: {Improvised.Table.Ammo.Count} improvised ammo types, table at {TablePath}");
        }

        private void Update()
        {
            FinishPendingSwap();

            var kb = Keyboard.current;
            if (kb == null) return;
            var key = kb[CycleKey.Value];
            var menu = AmmoMenu.Instance;

            if (menu != null && menu.IsOpen)
            {
                // Weapon put away, dropped, or game paused/menu opened: drop the menu without changing anything.
                if (!ReferenceEquals(HeldWeapon(), menu.Weapon) || menu.Weapon == null || UnityEngine.Time.timeScale == 0f)
                {
                    menu.Close();
                    keyDownAt = -1f;
                    return;
                }
                if (!key.isPressed) Commit(menu);
                return;
            }

            if (key.wasPressedThisFrame)
            {
                keyDownAt = UnityEngine.Time.unscaledTime;
                if (HoldTime.Value <= 0f) { Tap(); keyDownAt = -1f; }
                return;
            }
            if (keyDownAt < 0f) return;

            if (!key.isPressed)
            {
                keyDownAt = -1f;
                Tap();
            }
            else if (UnityEngine.Time.unscaledTime - keyDownAt >= HoldTime.Value)
            {
                keyDownAt = -1f;
                OpenMenu();
            }
        }

        private static Weapon HeldWeapon()
        {
            var gm = StaticInstance<GameManager>.Instance;
            return gm != null && gm.EquipmentManager != null ? gm.EquipmentManager.CurrentHoldable as Weapon : null;
        }

        private bool CanImprovise(out Weapon w, out WorldResources pool)
        {
            pool = WorldResources.None;
            w = HeldWeapon();
            if (w == null) return false;
            pool = Improvised.PoolOf(w);
            if (pool == WorldResources.None) return false;
            if (Improvised.Choices(w).Count == 0 && Improvised.Selected(w) == null)
            {
                StaticInstance<UIManager>.Instance?.ShowSmallAlert(L.Get("alert.none"));
                return false;
            }
            return true;
        }

        private void Tap()
        {
            if (!CanImprovise(out var w, out var pool)) return;
            var next = Improvised.Cycle(w);
            StaticInstance<UIManager>.Instance?.ShowSmallAlert(next == null ? L.Get("alert.regular") : Describe(pool, next));
            ScheduleSwap(w, SwapDelay.Value);
        }

        private void OpenMenu()
        {
            if (!CanImprovise(out var w, out var pool)) return;
            var menu = AmmoMenu.Get();
            if (menu == null) { Tap(); return; } // no HUD to draw in: behave like a tap
            pendingSwap = null; // the menu decides
            menu.Open(w, pool);
        }

        private void Commit(AmmoMenu menu)
        {
            var w = menu.Weapon;
            var pick = menu.Highlighted;
            menu.Close();
            var pool = Improvised.PoolOf(w);
            if (pool == WorldResources.None) return;
            bool changed = !ReferenceEquals(Improvised.Selected(w), pick);
            Improvised.Select(w, pick);
            if (!changed) return;
            Sound(UISounds.UI_SelectClick);
            StaticInstance<UIManager>.Instance?.ShowSmallAlert(pick == null ? L.Get("alert.regular") : Describe(pool, pick));
            ScheduleSwap(w, 0f);
        }

        private void ScheduleSwap(Weapon w, float delay)
        {
            if (!SwapMagOnCycle.Value) return;
            pendingSwap = w;
            pendingSwapAt = UnityEngine.Time.unscaledTime + delay;
        }

        /// Wheel while the ammo menu is open: moves the highlight instead of switching weapons.
        internal static bool MenuScroll(float y)
        {
            var menu = AmmoMenu.Instance;
            if (menu == null || !menu.IsOpen) return false;
            if (y != 0f) menu.Move(y > 0f ? -1 : 1);
            return true;
        }

        internal static void Sound(UISounds clip)
        {
            try { StaticInstance<SoundBankUI>.Instance.PlayClip(clip); }
            catch { /* sound is optional */ }
        }

        private void FinishPendingSwap()
        {
            if (pendingSwap == null || UnityEngine.Time.unscaledTime < pendingSwapAt) return;
            var w = pendingSwap;
            pendingSwap = null;
            var gm = StaticInstance<GameManager>.Instance;
            // Switched weapon (or it's gone) in the meantime: the choice stays and applies on the next reload.
            if (gm == null || gm.EquipmentManager == null || !ReferenceEquals(gm.EquipmentManager.CurrentHoldable, w) || w == null) return;
            if (w.isReloading) return;
            w.ReclaimAmmoToStorage();
            w.Reload();
        }

        private static string Describe(WorldResources pool, AmmoDef a) =>
            L.Get("alert.improvised") + " " + a.Id.GetAsset().LocalizedDisplayName + " · " + Traits(pool, a);

        /// "15 per item · 35% dmg · poison, arcs"
        internal static string Traits(WorldResources pool, AmmoDef a)
        {
            var traits = new List<string>();
            if (a.OnHitAttr != ItemAttributes.None) traits.Add(L.Get("fx." + a.OnHitAttr));
            if (a.Knockback >= 2f) traits.Add(L.Get("fx.knockback"));
            if (a.Bounces > 0) traits.Add(L.Get("fx.bounce"));
            if (a.Pierce > 0) traits.Add(L.Get("fx.pierce"));
            if (a.Gravity > 0f) traits.Add(L.Get("fx.arc"));
            if (a.Kin && KinCrit.Value > 0f) traits.Add(L.Get("fx.kin"));

            var (rounds, items) = Improvised.Table.Batch(pool, a);
            int dmg = UnityEngine.Mathf.RoundToInt(a.Damage * 100f);
            string line = items > 1 ? L.Format("info.statsInv", items, dmg) : L.Format("info.stats", rounds, dmg);
            int xp = UnityEngine.Mathf.RoundToInt(a.Xp * XpScale.Value * 100f);
            if (xp < 100) line += " · " + L.Format("info.xp", xp);
            return traits.Count > 0 ? line + " · " + string.Join(", ", traits) : line;
        }
    }
}
