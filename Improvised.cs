using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;

namespace ImprovisedAmmo
{
    internal class Substitute
    {
        public WorldResources Pool;
        public ItemId Item;
        public int RoundsPerItem;
        public float Damage;
        public float Speed;
    }

    /// Improvised rounds: a weapon whose ammo pool has a substitute item can be fed from that item.
    /// One item becomes N loose rounds; rounds loaded from it are tracked per weapon item so they
    /// fire weaker and never turn into real ammo when the magazine is unloaded.
    internal static class Improvised
    {
        /// Player pressed the toggle: use improvised rounds even with real ammo left.
        public static bool Forced;

        private static readonly Dictionary<WorldResources, Substitute> subs = new Dictionary<WorldResources, Substitute>();
        private static readonly Dictionary<WorldResources, int> looseRounds = new Dictionary<WorldResources, int>();
        private static readonly Dictionary<InventoryItem, int> loadedInMag = new Dictionary<InventoryItem, int>();

        public static int Count => subs.Count;

        public static void Load(string spec)
        {
            subs.Clear();
            foreach (var raw in spec.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    var kv = raw.Split('=');
                    var parts = kv[1].Split(':');
                    var s = new Substitute
                    {
                        Pool = (WorldResources)Enum.Parse(typeof(WorldResources), kv[0].Trim()),
                        Item = ItemIdByName(parts[0].Trim()),
                        RoundsPerItem = int.Parse(FirstToken(parts[1]), CultureInfo.InvariantCulture),
                        Damage = parts.Length > 2 ? float.Parse(FirstToken(parts[2]), CultureInfo.InvariantCulture) : 0.5f,
                        Speed = parts.Length > 3 ? float.Parse(FirstToken(parts[3]), CultureInfo.InvariantCulture) : 1f,
                    };
                    subs[s.Pool] = s;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Bad substitute '{raw}': {e.Message}");
                }
            }
        }

        private static string FirstToken(string s) => s.Trim().Split(' ')[0];

        private static ItemId ItemIdByName(string name)
        {
            var f = typeof(ItemIds).GetField(name, BindingFlags.Public | BindingFlags.Static);
            if (f == null) throw new ArgumentException("unknown ItemIds." + name);
            return (ItemId)f.GetValue(null);
        }

        public static bool IsPlayerWeapon(Weapon w) => w != null && !w.bOwnerIsNpc && w.owner != null && w.owner.isPlayer && w.inventoryItem != null;

        public static Substitute For(Weapon w)
        {
            if (!IsPlayerWeapon(w)) return null;
            var pool = w.inventoryItem.UsesResource;
            return pool != WorldResources.None && subs.TryGetValue(pool, out var s) ? s : null;
        }

        /// Should reloads of this weapon draw improvised rounds right now?
        public static bool Active(Weapon w, out Substitute sub)
        {
            sub = For(w);
            if (sub == null) return false;
            if (Forced) return true;
            return Plugin.AutoFallback.Value && w.owner.Stats.GetWorldResource(sub.Pool) <= 0;
        }

        private static ItemGrid Bag => StaticInstance<UIManager>.Instance?.PlayerBackpackGrid;

        public static int Loose(Substitute s) => looseRounds.TryGetValue(s.Pool, out var n) ? n : 0;

        public static int Available(Substitute s)
        {
            var bag = Bag;
            int items = bag != null ? bag.ItemCount(s.Item) : 0;
            return items * s.RoundsPerItem + Loose(s);
        }

        /// Take up to n rounds, eating substitute items as needed.
        public static int Take(Substitute s, int n)
        {
            int loose = Loose(s);
            var bag = Bag;
            while (loose < n && bag != null && bag.ItemCount(s.Item) > 0)
            {
                bag.RemoveItem(s.Item.GetAsset(), "ImprovisedAmmo", 1);
                loose += s.RoundsPerItem;
            }
            int taken = Math.Min(n, loose);
            looseRounds[s.Pool] = loose - taken;
            return taken;
        }

        public static void GiveBack(Substitute s, int n) => looseRounds[s.Pool] = Loose(s) + n;

        public static int LoadedIn(Weapon w) => loadedInMag.TryGetValue(w.inventoryItem, out var n) ? n : 0;

        public static void SetLoaded(Weapon w, int n)
        {
            if (n <= 0) loadedInMag.Remove(w.inventoryItem);
            else loadedInMag[w.inventoryItem] = n;
        }
    }
}
