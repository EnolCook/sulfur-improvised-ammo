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
        public const int CurrentVersion = 2;

        public int TableVersion = CurrentVersion;
        /// Ammo pools that accept improvised rounds, with a multiplier on rounds per item
        /// (a 12 gauge shell or a .50 BMG round eats more material than a 9mm).
        public Dictionary<string, float> Pools = new Dictionary<string, float>();
        /// Auto fallback picks the first available entry in this order: junk, then mushrooms, then food.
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
                Ammo =
                {
                    // junk
                    A("Item_Rock", 6, 0.6f, 0.7f, "ProjectileApplyStun", 15, "#8C8C8C", gravity: 0.6f, kb: 2.5f, size: 1.6f, visual: "MudBall"),
                    A("Item_Stick", 4, 0.7f, 0.8f, tint: "#8A6A44", gravity: 0.3f, pierce: 1, visual: "Arrow"),
                    A("Item_MetalScrap", 6, 0.8f, 0.9f, tint: "#B8B8C0", bounces: 1),
                    A("Item_Bone", 4, 0.65f, 0.85f, "ProjectileApplyFear", 10, "#E8E0C8", pierce: 1),
                    A("Item_Rubber", 10, 0.3f, 0.8f, tint: "#3A3A3A", kb: 1.5f, bounces: 3),
                    A("Item_Salt", 15, 0.3f, 1f, "ProjectileApplyFear", 15, "#F2F2F2", size: 0.7f),
                    A("Item_Sawdust", 20, 0.2f, 0.9f, "ProjectileApplyBlind", 15, "#C8A36A", size: 0.6f),
                    A("Item_Paper", 10, 0.2f, 0.9f, "ProjectileApplyWet", 50, "#EDE6D3"),
                    A("Item_KidneyStone", 3, 0.9f, 0.9f, "ProjectileApplyStun", 25, "#D4B483"),
                    A("Item_FatbergChunk", 6, 0.4f, 0.8f, "ProjectileApplyOil", 60, "#C9B26A", gravity: 0.4f),
                    // mushrooms
                    A("Item_VelvetBell", 15, 0.4f, 0.75f, "ProjectileApplyPoison", 25, "#8E5A8C"),
                    A("Item_Rodsopp", 12, 0.4f, 0.8f, "ProjectileApplyFire", 20, "#C0473A"),
                    A("Item_FalseSulfcap", 10, 0.45f, 0.8f, "ProjectileApplyCharm", 4, "#E0B040"),
                    A("Item_MycotaSquamata", 10, 0.5f, 0.8f, "ProjectileApplyRoot", 30, "#7A8F4A"),
                    // food
                    A("Item_Potato", 5, 0.8f, 0.6f, "ProjectileApplyStun", 15, "#B08850", gravity: 0.8f, kb: 3f, size: 1.8f, visual: "MudBall"),
                    A("Item_PineNut", 20, 0.3f, 1f, tint: "#8B5A2B", size: 0.6f),
                    A("Item_Peanut", 15, 0.3f, 1f, tint: "#C49A5A", size: 0.7f),
                    A("Item_Hazelnut", 10, 0.4f, 1f, tint: "#7B4B25"),
                    A("Item_Walnut", 8, 0.5f, 0.9f, tint: "#6B4A2E", kb: 1.5f),
                    A("Item_Beans", 12, 0.3f, 0.9f, tint: "#7A3B2E", kb: 2f),
                    A("Item_Rice", 30, 0.15f, 1f, tint: "#F5F1E6", size: 0.5f),
                    A("Item_Berries", 15, 0.25f, 0.9f, "ProjectileApplyWet", 60, "#6A2C5A"),
                    A("Item_Egg", 4, 0.3f, 0.7f, "ProjectileApplyBlind", 40, "#F4EBD0", gravity: 0.5f, visual: "Snowball"),
                    A("Item_Snail", 6, 0.3f, 0.8f, "ProjectileApplyRoot", 25, "#7E8C5A"),
                    A("Item_Worm", 6, 0.25f, 0.8f, "ProjectileApplyWet", 50, "#C27C7C"),
                    A("Item_Cactus", 6, 0.5f, 0.9f, "ProjectileApplyPoison", 10, "#5E8C4A", pierce: 1),
                    A("Item_Seaweed", 8, 0.3f, 0.9f, "ProjectileApplyWet", 80, "#3E6B4A"),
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
