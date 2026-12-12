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
            ["alert.on"] = ("Improvised rounds: {0} ({1} per item)", "Munitions improvisées : {0} ({1} par objet)"),
            ["alert.off"] = ("Regular ammo", "Munitions normales"),
        };
    }
}
