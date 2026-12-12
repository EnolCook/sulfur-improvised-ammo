using System.Collections.Generic;
using I2.Loc;

namespace ImprovisedAmmo
{
    /// Tiny EN/FR string table that follows the game's language (falls back to English).
    internal static class L
    {
        private static bool French
        {
            get
            {
                var lang = LocalizationManager.CurrentLanguage ?? "";
                return lang.StartsWith("French") || lang.StartsWith("Fran");
            }
        }

        public static string Get(string key)
        {
            if (!Strings.TryGetValue(key, out var pair)) return key;
            return French && pair.fr != null ? pair.fr : pair.en;
        }

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        private static readonly Dictionary<string, (string en, string fr)> Strings = new Dictionary<string, (string en, string fr)>
        {
            ["alert.regular"] = ("Regular ammo", "Munitions normales"),
            ["alert.none"] = ("Nothing to improvise ammo with", "Rien pour improviser des munitions"),
            ["alert.ammo"] = ("Improvised: {0} ({1} per item, {2}% dmg)", "Improvisé : {0} ({1} par objet, {2} % dégâts)"),
            ["fx.ProjectileApplyPoison"] = ("poison", "poison"),
            ["fx.ProjectileApplyFire"] = ("burn", "brûlure"),
            ["fx.ProjectileApplyFrost"] = ("freeze", "gel"),
            ["fx.ProjectileApplyStun"] = ("stun", "étourdit"),
            ["fx.ProjectileApplyFear"] = ("fear", "effraie"),
            ["fx.ProjectileApplyBlind"] = ("blind", "aveugle"),
            ["fx.ProjectileApplyRoot"] = ("root", "immobilise"),
            ["fx.ProjectileApplyWet"] = ("wet", "mouille"),
            ["fx.ProjectileApplyOil"] = ("oily", "huile"),
            ["fx.ProjectileApplyCharm"] = ("charm", "charme"),
            ["fx.ProjectileApplyElectricity"] = ("shock", "électrocute"),
            ["fx.ProjectileApplyPetrification"] = ("petrify", "pétrifie"),
            ["fx.knockback"] = ("knockback", "repousse"),
            ["fx.bounce"] = ("ricochets", "ricoche"),
            ["fx.pierce"] = ("pierces", "transperce"),
            ["fx.arc"] = ("arcs", "en cloche"),
        };
    }
}
