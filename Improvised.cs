using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;

namespace ImprovisedAmmo
{
    /// Improvised rounds state.
    ///  - Selected: per weapon, the improvised ammo the player chose for it (null = regular). Saved by equipment slot.
    ///  - Loose rounds: per pool and item, rounds left over from an item or unloaded from a magazine.
    ///  - Magazine segments: per weapon item, which improvised rounds sit on top of the magazine, in order.
    ///    They fire first and go back to the loose pool when unloaded, never to the real ammo pool.
    internal static class Improvised
    {
        public static AmmoTable Table;

        private static readonly Dictionary<InventoryItem, AmmoDef> selected = new Dictionary<InventoryItem, AmmoDef>();
        /// Choices read from a save, by equipment slot, adopted by the weapon found in that slot on first use.
        private static readonly Dictionary<InventorySlot, AmmoDef> savedChoices = new Dictionary<InventorySlot, AmmoDef>();
        private static readonly Dictionary<(WorldResources, ItemId), int> loose = new Dictionary<(WorldResources, ItemId), int>();
        private static readonly Dictionary<InventoryItem, List<Segment>> mags = new Dictionary<InventoryItem, List<Segment>>();

        private class Segment
        {
            public AmmoDef Ammo;
            public int Count;
        }

        // ------------------------------------------------------------------ queries

        public static bool IsPlayerWeapon(Weapon w) =>
            w != null && !w.bOwnerIsNpc && w.owner != null && w.owner.isPlayer && w.inventoryItem != null;

        public static WorldResources PoolOf(Weapon w)
        {
            if (!IsPlayerWeapon(w)) return WorldResources.None;
            var pool = w.inventoryItem.UsesResource;
            return Table != null && Table.PoolFactor.ContainsKey(pool) ? pool : WorldResources.None;
        }

        private static ItemGrid Bag => StaticInstance<UIManager>.Instance?.PlayerBackpackGrid;

        public static int Loose(WorldResources pool, AmmoDef a) => loose.TryGetValue((pool, a.Id), out var n) ? n : 0;

        public static int Available(WorldResources pool, AmmoDef a)
        {
            var bag = Bag;
            int items = bag != null ? bag.ItemCount(a.Id) : 0;
            var (rounds, per) = Table.Batch(pool, a);
            return items / per * rounds + Loose(pool, a);
        }

        public static AmmoDef Selected(Weapon w)
        {
            var item = w != null ? w.inventoryItem : null;
            if (item == null) return null;
            if (selected.TryGetValue(item, out var a)) return a;
            var slot = item.paperdollSlot != null ? item.paperdollSlot.exactSlot : InventorySlot.None;
            if (slot != InventorySlot.None && savedChoices.TryGetValue(slot, out a))
            {
                savedChoices.Remove(slot);
                if (a != null && Table.Accepts(PoolOf(w), a)) { selected[item] = a; return a; }
            }
            return null;
        }

        /// The improvised ammo a reload of this weapon would use right now, or null for regular ammo.
        public static AmmoDef Current(Weapon w)
        {
            var pool = PoolOf(w);
            if (pool == WorldResources.None) return null;

            var pick = Selected(w);
            if (pick != null && Available(pool, pick) > 0) return pick;

            if (!Plugin.AutoFallback.Value || w.owner.Stats.GetWorldResource(pool) > 0) return null;
            foreach (var a in Table.Ammo)
                if (a.Auto && Table.Accepts(pool, a) && Available(pool, a) > 0) return a;
            return null;
        }

        /// Everything the player could load in this weapon right now, in table order.
        public static List<AmmoDef> Choices(Weapon w)
        {
            var list = new List<AmmoDef>();
            var pool = PoolOf(w);
            if (pool == WorldResources.None) return list;
            foreach (var a in Table.Ammo)
                if (Table.Accepts(pool, a) && Available(pool, a) > 0) list.Add(a);
            return list;
        }

        // ------------------------------------------------------------------ selection

        /// Regular -> first improvised -> ... -> last -> regular. Returns the new selection (null = regular).
        public static AmmoDef Cycle(Weapon w)
        {
            var pool = PoolOf(w);
            if (pool == WorldResources.None) return null;
            var choices = Choices(w);
            var cur = Selected(w);
            int i = cur == null ? -1 : choices.IndexOf(cur);
            var next = i + 1 < choices.Count ? choices[i + 1] : null;
            Select(w, next);
            return next;
        }

        /// Direct pick from the ammo menu (null = regular).
        public static void Select(Weapon w, AmmoDef a)
        {
            var item = w != null ? w.inventoryItem : null;
            if (item == null) return;
            if (a == null) selected.Remove(item); else selected[item] = a;
        }

        // ------------------------------------------------------------------ rounds

        /// Take up to n rounds of a, eating items from the backpack as needed.
        public static int Take(WorldResources pool, AmmoDef a, int n)
        {
            int have = Loose(pool, a);
            var (rounds, items) = Table.Batch(pool, a);
            var bag = Bag;
            while (have < n && bag != null && bag.ItemCount(a.Id) >= items)
            {
                bag.RemoveItem(a.Id.GetAsset(), "ImprovisedAmmo", items);
                have += rounds;
            }
            int taken = System.Math.Min(n, have);
            loose[(pool, a.Id)] = have - taken;
            return taken;
        }

        private static List<Segment> Mag(InventoryItem item, bool create)
        {
            if (item == null) return null;
            if (mags.TryGetValue(item, out var m)) return m;
            if (!create) return null;
            m = new List<Segment>();
            mags[item] = m;
            return m;
        }

        public static void PushLoaded(Weapon w, AmmoDef a, int n)
        {
            if (n <= 0) return;
            var m = Mag(w.inventoryItem, true);
            if (m.Count > 0 && m[m.Count - 1].Ammo == a) m[m.Count - 1].Count += n;
            else m.Add(new Segment { Ammo = a, Count = n });
        }

        /// The improvised ammo on top of the magazine (what the next shot fires), or null.
        public static AmmoDef Top(Weapon w)
        {
            var m = Mag(w.inventoryItem, false);
            return m != null && m.Count > 0 ? m[m.Count - 1].Ammo : null;
        }

        public static int LoadedCount(InventoryItem item)
        {
            var m = Mag(item, false);
            int n = 0;
            if (m != null) foreach (var s in m) n += s.Count;
            return n;
        }

        /// Remove n rounds from the top. When returnToLoose, they go back to the loose pool. Returns how many were improvised.
        public static int PopLoaded(Weapon w, int n, bool returnToLoose) => PopLoaded(w.inventoryItem, n, returnToLoose);

        public static int PopLoaded(InventoryItem item, int n, bool returnToLoose)
        {
            var m = Mag(item, false);
            if (m == null) return 0;
            int popped = 0;
            var pool = item.UsesResource;
            while (n > 0 && m.Count > 0)
            {
                var top = m[m.Count - 1];
                int k = System.Math.Min(n, top.Count);
                top.Count -= k;
                n -= k;
                popped += k;
                if (returnToLoose) loose[(pool, top.Ammo.Id)] = Loose(pool, top.Ammo) + k;
                if (top.Count == 0) m.RemoveAt(m.Count - 1);
            }
            if (m.Count == 0) mags.Remove(item);
            return popped;
        }

        /// The magazine is now shorter than what we track (e.g. a save was reloaded): drop the excess.
        public static void Clamp(Weapon w)
        {
            int extra = LoadedCount(w.inventoryItem) - w.iAmmoCurrent;
            if (extra > 0) PopLoaded(w, extra, false);
        }

        // ------------------------------------------------------------------ persistence
        //
        // Same model as the game: the inventory and the ammo pools are written together by
        // GameManager.SaveInventoryData and cleared together on death. The improvised pouch rides along
        // in the save's PLAYER_RECORDS ("ImprovisedAmmo:<pool>:<item>" -> rounds). Improvised rounds still
        // in magazines are counted into the pouch in the saved copy, and stripped from the saved
        // magazines, so a reloaded save never turns them into real ammo.

        private const string RecordPrefix = "ImprovisedAmmo:";
        private const string ChoicePrefix = RecordPrefix + "choice:"; // "ImprovisedAmmo:choice:<slot>:<item>" -> 1
        private const string MagPrefix = RecordPrefix + "mag:";       // "ImprovisedAmmo:mag:<slot>:<weapon id>:<index>:<item>" -> rounds

        /// Magazines read from a save, by equipment slot: refilled from the pouch when that weapon spawns.
        private static readonly Dictionary<InventorySlot, (int weapon, List<(int index, AmmoDef ammo, int count)> segments)> savedMags =
            new Dictionary<InventorySlot, (int, List<(int, AmmoDef, int)>)>();

        public static void WriteTo(IDictionary<string, int> records)
        {
            var total = new Dictionary<(WorldResources, ItemId), int>(loose);
            foreach (var kv in mags)
            {
                if (kv.Key == null) continue; // destroyed item: its rounds were already returned by OnDestroy
                var pool = kv.Key.UsesResource;
                foreach (var seg in kv.Value)
                {
                    total.TryGetValue((pool, seg.Ammo.Id), out var n);
                    total[(pool, seg.Ammo.Id)] = n + seg.Count;
                }
            }

            var stale = new List<string>();
            foreach (var key in records.Keys) if (key.StartsWith(RecordPrefix)) stale.Add(key);
            foreach (var key in stale) records.Remove(key);

            // Magazines: also counted in the pouch above, so a failed refill never loses rounds.
            foreach (var kv in mags)
            {
                var item = kv.Key;
                if (item == null || item.paperdollSlot == null || item.itemDefinition == null) continue;
                var slot = item.paperdollSlot.exactSlot;
                if (slot == InventorySlot.None) continue;
                for (int i = 0; i < kv.Value.Count; i++)
                    if (kv.Value[i].Count > 0)
                        records[MagPrefix + slot + ":" + item.itemDefinition.id.value + ":" + i + ":" + kv.Value[i].Ammo.Item] = kv.Value[i].Count;
            }

            foreach (var kv in selected)
            {
                var item = kv.Key;
                if (item == null || kv.Value == null || item.paperdollSlot == null) continue;
                var slot = item.paperdollSlot.exactSlot;
                if (slot != InventorySlot.None) records[ChoicePrefix + slot + ":" + kv.Value.Item] = 1;
            }
            foreach (var kv in savedChoices) // not picked up yet this level
                if (kv.Value != null && !records.ContainsKey(ChoicePrefix + kv.Key + ":" + kv.Value.Item))
                    records[ChoicePrefix + kv.Key + ":" + kv.Value.Item] = 1;

            foreach (var kv in total)
            {
                if (kv.Value <= 0) continue;
                var def = Table.Ammo.Find(a => a.Id == kv.Key.Item2);
                string item = def != null ? def.Item : "id" + kv.Key.Item2.value;
                records[RecordPrefix + kv.Key.Item1 + ":" + item] = kv.Value;
            }
        }

        public static void ReadFrom(IDictionary<string, int> records)
        {
            loose.Clear();
            mags.Clear(); // the saved magazines hold real rounds only
            selected.Clear();
            savedChoices.Clear();
            savedMags.Clear();
            foreach (var kv in records)
            {
                if (kv.Key.StartsWith(MagPrefix))
                {
                    var m = kv.Key.Substring(MagPrefix.Length).Split(':');
                    if (m.Length == 4 && System.Enum.TryParse(m[0], out InventorySlot slot) && int.TryParse(m[1], out int weapon)
                        && int.TryParse(m[2], out int index) && kv.Value > 0)
                    {
                        var ammo = Table.Ammo.Find(a => a.Item == m[3]);
                        if (ammo == null) continue;
                        if (!savedMags.TryGetValue(slot, out var entry) || entry.weapon != weapon)
                            savedMags[slot] = entry = (weapon, new List<(int, AmmoDef, int)>());
                        entry.segments.Add((index, ammo, kv.Value));
                    }
                    continue;
                }
                if (kv.Key.StartsWith(ChoicePrefix))
                {
                    var c = kv.Key.Substring(ChoicePrefix.Length).Split(':');
                    if (c.Length == 2 && System.Enum.TryParse(c[0], out InventorySlot slot))
                    {
                        var pick = Table.Ammo.Find(a => a.Item == c[1]);
                        if (pick != null) savedChoices[slot] = pick;
                    }
                    continue;
                }
                if (!kv.Key.StartsWith(RecordPrefix) || kv.Value <= 0) continue;
                var parts = kv.Key.Substring(RecordPrefix.Length).Split(':');
                if (parts.Length != 2 || !System.Enum.TryParse(parts[0], out WorldResources pool)) continue;
                var def = Table.Ammo.Find(a => a.Item == parts[1]);
                if (def == null)
                {
                    Plugin.Log.LogWarning($"Saved improvised rounds for unknown ammo {parts[1]} ({kv.Value}) ignored");
                    continue;
                }
                loose[(pool, def.Id)] = kv.Value;
            }
        }

        public static void ClearAll()
        {
            loose.Clear();
            mags.Clear();
            selected.Clear();
            savedChoices.Clear();
            savedMags.Clear();
        }

        /// The game wiped the carried ammo pools (death on Medium/Hard): the pouch goes the same way.
        /// Magazines are left alone, like the game leaves real rounds in kept weapons.
        public static void ClearLoose() => loose.Clear();

        /// The weapon was taken by the game (death wipe, insurance, scripted removal): its rounds are lost.
        public static void DiscardLoaded(InventoryItem item) => PopLoaded(item, int.MaxValue, returnToLoose: false);

        /// The weapon leaves the player (dropped, sold, destroyed): its improvised rounds go back to the pouch.
        /// Returns how many rounds were unloaded.
        public static int UnloadIntoPouch(InventoryItem item) => PopLoaded(item, int.MaxValue, returnToLoose: true);

        /// A weapon from the save was just spawned in that slot with its real rounds only: put back the improvised
        /// rounds its magazine had, from the pouch (where the save keeps them), in the same order.
        public static void RestoreMagazine(InventoryItem item, InventorySlot slot, Weapon w)
        {
            if (item == null || w == null || item.itemDefinition == null || !savedMags.TryGetValue(slot, out var saved)) return;
            savedMags.Remove(slot);
            if (saved.weapon != item.itemDefinition.id.value) return;
            var pool = item.UsesResource;
            int room = w.iAmmoMax > 0 ? w.iAmmoMax - w.iAmmoCurrent : int.MaxValue;
            saved.segments.Sort((a, b) => a.index.CompareTo(b.index));
            int restored = 0;
            foreach (var (_, ammo, count) in saved.segments)
            {
                int n = System.Math.Min(count, System.Math.Min(Loose(pool, ammo), room));
                if (n <= 0) continue;
                loose[(pool, ammo.Id)] = Loose(pool, ammo) - n;
                var m = Mag(item, true);
                if (m.Count > 0 && m[m.Count - 1].Ammo == ammo) m[m.Count - 1].Count += n;
                else m.Add(new Segment { Ammo = ammo, Count = n });
                room -= n;
                restored += n;
            }
            if (restored <= 0) return;
            w.iAmmoCurrent += restored;
            item.currentAmmo = w.iAmmoCurrent;
        }

        /// Rounds the saved copy of this item must not count as real ammo.
        public static int LoadedIn(InventoryItem item) => LoadedCount(item);
    }
}
