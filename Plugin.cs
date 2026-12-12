using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;
using UnityEngine.InputSystem;

namespace ImprovisedAmmo
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        internal static ConfigEntry<Key> ToggleKey;
        internal static ConfigEntry<bool> AutoFallback;
        internal static ConfigEntry<bool> SwapMagOnToggle;
        internal static ConfigEntry<string> Substitutes;

        private void Awake()
        {
            Log = Logger;

            ToggleKey = Config.Bind("Controls", "ToggleKey", Key.B,
                "Switch the held weapon between its real ammo and improvised rounds.");
            AutoFallback = Config.Bind("Gameplay", "AutoFallback", true,
                "When the real ammo pool is empty, reload with improvised rounds automatically.");
            SwapMagOnToggle = Config.Bind("Gameplay", "SwapMagazineOnToggle", true,
                "Toggling unloads the current magazine (rounds go back where they came from) and reloads with the other ammo.");
            Substitutes = Config.Bind("Gameplay", "Substitutes",
                "Resource_Ammo_9mm = Item_VelvetBell : 15 rounds : 0.4 damage : 0.75 speed",
                "Improvised ammo per ammo pool, separated by ';'. Format: <WorldResources> = <ItemIds field> : <rounds per item> rounds : <damage multiplier> damage : <bullet speed multiplier> speed");

            Improvised.Load(Substitutes.Value);
            new Harmony(PluginInfo.Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded ({Improvised.Count} substitute(s))");
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb[ToggleKey.Value].wasPressedThisFrame) return;

            var gm = StaticInstance<GameManager>.Instance;
            if (gm == null || gm.EquipmentManager == null) return;
            if (!(gm.EquipmentManager.CurrentHoldable is Weapon w) || w.owner == null || !w.owner.isPlayer) return;

            var sub = Improvised.For(w);
            if (sub == null) return;

            Improvised.Forced = !Improvised.Forced;
            StaticInstance<UIManager>.Instance?.ShowSmallAlert(Improvised.Forced
                ? L.Format("alert.on", sub.Item.GetAsset().LocalizedDisplayName, sub.RoundsPerItem)
                : L.Get("alert.off"));

            if (SwapMagOnToggle.Value && !w.isReloading)
            {
                w.ReclaimAmmoToStorage();
                w.Reload();
            }
        }
    }
}
