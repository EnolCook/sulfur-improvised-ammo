using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;
using UnityEngine;

namespace ImprovisedAmmo
{
    /// One kind of improvised round. Values are relative to the weapon's own shot.
    public class AmmoDef
    {
        /// ItemIds field name, e.g. "Item_Rock".
        public string Item;
        /// Rounds per item for a 9mm weapon (scaled per ammo pool, see AmmoTable.Pools).
        public int Rounds = 10;
        public float Damage = 0.5f;
        public float Speed = 1f;
        /// 0 = the weapon's usual trajectory; above 0, the round arcs (1 = full game gravity).
        public float Gravity;
        public float Knockback = 1f;
        public float Size = 1f;
        public int Bounces;
        public int Pierce;
        /// Game on-hit attribute (ItemAttributes name), e.g. "ProjectileApplyPoison".
        public string OnHit;
        /// Proc chance in percent. 0 = the game's own chance for that attribute.
        public float OnHitChance;
        public float OnHitStrength = 1f;
        /// Game projectile visual: "Arrow", "MudBall", "Snowball", "Sludge" or empty.
        public string Visual;
        /// Bullet colour, "#RRGGBB". Empty = the effect's or the game's default.
        public string Tint;
        /// Restrict to these ammo pools (WorldResources names). Empty = every pool in AmmoTable.Pools.
        public List<string> Pools;

        [JsonIgnore] public ItemId Id;
        [JsonIgnore] public ItemAttributes OnHitAttr = ItemAttributes.None;
        [JsonIgnore] public ItemAttributes VisualAttr = ItemAttributes.None;
        [JsonIgnore] public Color? TintColor;
        [JsonIgnore] public HashSet<WorldResources> PoolSet;
    }

    public class AmmoTable
    {
        public const int CurrentVersion = 3;

        public int TableVersion = CurrentVersion;
        /// Ammo pools that accept improvised rounds, with a multiplier on rounds per item
        /// (a 12 gauge shell or a .50 BMG round eats more material than a 9mm).
        public Dictionary<string, float> Pools = new Dictionary<string, float>();
        /// Auto fallback picks the first available entry, so the list goes from the most common item to the rarest.
        public List<AmmoDef> Ammo = new List<AmmoDef>();

        [JsonIgnore] public readonly Dictionary<WorldResources, float> PoolFactor = new Dictionary<WorldResources, float>();

        public static AmmoTable Defaults()
        {
            AmmoDef A(string item, int rounds, float dmg, float speed = 1f, string onHit = null, float chance = 0f,
                      string tint = null, float gravity = 0f, float kb = 1f, float size = 1f, int bounces = 0, int pierce = 0, string visual = null)
                => new AmmoDef { Item = item, Rounds = rounds, Damage = dmg, Speed = speed, OnHit = onHit, OnHitChance = chance, Tint = tint,
                                 Gravity = gravity, Knockback = kb, Size = size, Bounces = bounces, Pierce = pierce, Visual = visual };

            return new AmmoTable
            {
                Pools =
                {
                    ["Resource_Ammo_9mm"] = 1f,
                    ["Resource_Ammo_556"] = 0.8f,
                    ["Resource_Ammo_762"] = 0.6f,
                    ["Resource_Ammo_12Ga"] = 0.5f,
                    ["Resource_Ammo_50BMG"] = 0.25f,
                },
                // Ordered by how common the item is in the game (loot tables + room placements), which is also
                // the auto-fallback order: abundant items are spent first, rare ones last.
                // Value per item (rounds x damage, in normal shots) grows with rarity: ~5 abundant, ~8 common,
                // ~11 uncommon, ~15 rare. Heavy items spend it in a few big hits, small ones in many weak shots.
                // Status effects only where the game itself hints at one: what the item does when eaten, or its
                // description. Heavy impacts stun and splashes blind as plain physics. See docs/NOTES.md.
                Ammo =
                {
                    // abundant: everywhere in the world
                    A("Item_Stick", 6, 0.8f, 0.8f, tint: "#8A6A44", gravity: 0.3f, pierce: 1, visual: "Arrow"),
                    A("Item_Rock", 5, 1f, 0.7f, "ProjectileApplyStun", 10, "#8C8C8C", gravity: 0.6f, kb: 2.5f, size: 1.6f, visual: "MudBall"),
                    A("Item_Bone", 5, 0.9f, 0.85f, tint: "#E8E0C8", pierce: 1),
                    A("Item_VelvetBell", 15, 0.35f, 0.75f, tint: "#8E5A8C", kb: 1.3f),                        // meaty, earthy: no effect
                    A("Item_Rodsopp", 12, 0.4f, 0.8f, "ProjectileApplyElectricity", 15, "#C0473A"),            // "stings to the touch, metallic odor"
                    A("Item_Cactus", 10, 0.5f, 0.9f, tint: "#5E8C4A", pierce: 1),                              // spines
                    // common
                    A("Item_Potato", 5, 1.5f, 0.6f, "ProjectileApplyStun", 15, "#B08850", gravity: 0.8f, kb: 3f, size: 1.8f, visual: "MudBall"),
                    A("Item_Salt", 20, 0.4f, 1f, tint: "#F2F2F2", size: 0.7f),
                    A("Item_Flour", 20, 0.4f, 0.9f, "ProjectileApplyBlind", 30, "#F0EADC", size: 0.7f),       // "crushed into a fine powder"
                    A("Item_Peanut", 20, 0.4f, 1f, tint: "#C49A5A", size: 0.7f),                             // "easy to crack"
                    A("Item_PineNut", 16, 0.5f, 1f, tint: "#8B5A2B", size: 0.6f),                            // "hard to crack"
                    A("Item_Hazelnut", 10, 0.8f, 1f, tint: "#7B4B25"),
                    A("Item_Walnut", 8, 1f, 0.9f, tint: "#6B4A2E", kb: 1.5f),
                    A("Item_Berries", 16, 0.5f, 0.9f, "ProjectileApplyWet", 40, "#6A2C5A"),                   // juice
                    A("Item_Snail", 10, 0.8f, 0.8f, "ProjectileApplyWet", 50, "#7E8C5A"),                     // "cold and slimey"
                    A("Item_Worm", 10, 0.6f, 0.8f, tint: "#C27C7C"),
                    // uncommon: a few biomes, or few per level
                    A("Item_Paper", 15, 0.7f, 0.9f, tint: "#EDE6D3"),
                    A("Item_Sawdust", 25, 0.45f, 0.9f, "ProjectileApplyBlind", 25, "#C8A36A", size: 0.6f),    // "powderous dust"
                    A("Item_Rubber", 14, 0.8f, 0.8f, tint: "#3A3A3A", kb: 1.5f, bounces: 3),
                    A("Item_MetalScrap", 8, 1.4f, 0.9f, tint: "#B8B8C0", bounces: 1),                         // "screws and bolts"
                    A("Item_BananaPeel", 9, 1.2f, 0.8f, "ProjectileApplyOil", 60, "#E3C54A"),                 // "might be slippery"
                    A("Item_BlackPepper", 20, 0.55f, 1f, "ProjectileApplyFire", 30, "#2B2B2B", size: 0.6f),   // eating it gives frost resistance: it's hot
                    A("Item_Rice", 30, 0.35f, 1f, "ProjectileApplyRoot", 15, "#F5F1E6", size: 0.5f),          // eating it slows you down
                    A("Item_Seaweed", 14, 0.8f, 0.9f, "ProjectileApplyWet", 60, "#3E6B4A"),
                    A("Item_FalseSulfcap", 11, 1f, 0.8f, "ProjectileApplyPoison", 60, "#E0B040"),             // eating it poisons you
                    A("Item_FatbergChunk", 5, 2f, 0.8f, "ProjectileApplyPoison", 50, "#C9B26A", gravity: 0.4f, kb: 2f, size: 1.4f), // poisons, "rock-like"
                    A("Item_Egg", 4, 2.5f, 0.7f, "ProjectileApplyBlind", 50, "#F4EBD0", gravity: 0.5f, visual: "Snowball"),
                    A("Item_KidneyStone", 4, 2.75f, 0.9f, "ProjectileApplyStun", 25, "#D4B483"),               // "surprisingly hard"
                    // rare
                    A("Item_Beans", 6, 2.5f, 0.9f, tint: "#7A3B2E", kb: 3f),                                  // beanbag
                    A("Item_UsedRubber", 10, 1.5f, 0.8f, "ProjectileApplyPoison", 50, "#6B5B4B", bounces: 2), // eating it poisons you
                    A("Item_MycotaSquamata", 5, 3f, 0.8f, "ProjectileApplyRoot", 30, "#7A8F4A"),              // "from dark swamplands"
                },
            };
        }

        private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        /// Loads the table from disk, writing the defaults the first time (or when the file predates this format).
        public static AmmoTable LoadOrCreate(string path)
        {
            AmmoTable table = null;
            if (File.Exists(path))
            {
                try
                {
                    table = JsonConvert.DeserializeObject<AmmoTable>(File.ReadAllText(path), Json);
                    if (table != null && table.TableVersion < CurrentVersion)
                    {
                        File.Copy(path, path + ".v" + table.TableVersion + ".bak", true);
                        Plugin.Log.LogWarning($"Ammo table format changed, old file kept as {Path.GetFileName(path)}.v{table.TableVersion}.bak");
                        table = null;
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Could not read {path}, using defaults: {e.Message}");
                    return Resolve(Defaults());
                }
            }
            if (table == null)
            {
                table = Defaults();
                File.WriteAllText(path, JsonConvert.SerializeObject(table, Json));
            }
            return Resolve(table);
        }

        private static AmmoTable Resolve(AmmoTable t)
        {
            foreach (var kv in t.Pools)
                if (Enum.TryParse(kv.Key, out WorldResources pool)) t.PoolFactor[pool] = Mathf.Max(0f, kv.Value);
                else Plugin.Log.LogWarning("Unknown ammo pool " + kv.Key);

            var ok = new List<AmmoDef>();
            foreach (var a in t.Ammo)
            {
                var f = typeof(ItemIds).GetField(a.Item ?? "", BindingFlags.Public | BindingFlags.Static);
                if (f == null) { Plugin.Log.LogWarning("Unknown item " + a.Item); continue; }
                a.Id = (ItemId)f.GetValue(null);
                if (!string.IsNullOrEmpty(a.OnHit) && !Enum.TryParse(a.OnHit, out a.OnHitAttr))
                    Plugin.Log.LogWarning($"{a.Item}: unknown OnHit {a.OnHit}");
                a.VisualAttr = VisualFor(a.Visual);
                if (!string.IsNullOrEmpty(a.Tint) && ColorUtility.TryParseHtmlString(a.Tint, out var c)) a.TintColor = c;
                if (a.Pools != null && a.Pools.Count > 0)
                {
                    a.PoolSet = new HashSet<WorldResources>();
                    foreach (var p in a.Pools)
                        if (Enum.TryParse(p, out WorldResources pool)) a.PoolSet.Add(pool);
                }
                a.Rounds = Mathf.Max(1, a.Rounds);
                ok.Add(a);
            }
            t.Ammo = ok;
            return t;
        }

        private static ItemAttributes VisualFor(string v)
        {
            switch ((v ?? "").ToLowerInvariant())
            {
                case "arrow": return ItemAttributes.ProjectileVisualArrow;
                case "mudball": return ItemAttributes.ProjectileMudBall;
                case "snowball": return ItemAttributes.ProjectileSnowmanHead;
                case "sludge": return ItemAttributes.ProjectileVisualCorruptedSludge;
                default: return ItemAttributes.None;
            }
        }

        public bool Accepts(WorldResources pool, AmmoDef a) =>
            PoolFactor.ContainsKey(pool) && (a.PoolSet == null || a.PoolSet.Contains(pool));

        public int RoundsPerItem(WorldResources pool, AmmoDef a) =>
            Mathf.Max(1, Mathf.RoundToInt(a.Rounds * (PoolFactor.TryGetValue(pool, out var k) ? k : 1f)));
    }
}
