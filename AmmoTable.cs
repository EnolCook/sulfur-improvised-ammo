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
        /// false = never loaded by the automatic fallback, only when picked by hand (valuable items).
        public bool Auto = true;
        /// Share of weapon XP earned by damage dealt with this ammo (1 = like real ammo).
        public float Xp = 1f;
        /// Body or machine part: extra crit chance against enemies that drop this item (their own kind).
        public bool Kin;

        [JsonIgnore] public ItemId Id;
        [JsonIgnore] public ItemAttributes OnHitAttr = ItemAttributes.None;
        [JsonIgnore] public ItemAttributes VisualAttr = ItemAttributes.None;
        [JsonIgnore] public Color? TintColor;
        [JsonIgnore] public HashSet<WorldResources> PoolSet;
    }

    public class AmmoTable
    {
        public const int CurrentVersion = 6;

        public int TableVersion = CurrentVersion;
        /// Ammo pools that accept improvised rounds, with a multiplier on rounds per item: what one round of that
        /// caliber is worth next to a 9mm round, from the game's own ammo boxes (price / rounds in the box).
        /// Below one round per item, a round takes several items.
        public Dictionary<string, float> Pools = new Dictionary<string, float>();
        /// Auto fallback picks the first available entry, so the list goes from the most common item to the rarest.
        public List<AmmoDef> Ammo = new List<AmmoDef>();

        [JsonIgnore] public readonly Dictionary<WorldResources, float> PoolFactor = new Dictionary<WorldResources, float>();

        public static AmmoTable Defaults()
        {
            var t = BaseDefaults();
            bool parts = false;
            foreach (var a in t.Ammo)
            {
                // Weapon XP follows what one item is worth (rounds x damage, in normal shots): abundant junk
                // levels a gun at a quarter of the usual pace, rare loot close to real ammo.
                a.Xp = Mathf.Round(Mathf.Clamp(a.Rounds * a.Damage / 20f, 0.25f, 0.8f) * 100f) / 100f;
                if (a.Item == "Item_RobotFlesh") parts = true; // machine and body parts close the list
                a.Kin = parts;
            }
            return t;
        }

        private static AmmoTable BaseDefaults()
        {
            AmmoDef A(string item, int rounds, float dmg, float speed = 1f, string onHit = null, float chance = 0f,
                      string tint = null, float gravity = 0f, float kb = 1f, float size = 1f, int bounces = 0, int pierce = 0, string visual = null,
                      bool auto = true)
                => new AmmoDef { Item = item, Rounds = rounds, Damage = dmg, Speed = speed, OnHit = onHit, OnHitChance = chance, Tint = tint,
                                 Gravity = gravity, Knockback = kb, Size = size, Bounces = bounces, Pierce = pierce, Visual = visual, Auto = auto };

            return new AmmoTable
            {
                Pools =
                {
                    ["Resource_Ammo_9mm"] = 1f,      // box: 50 rounds for 50  -> 1 per round
                    ["Resource_Ammo_556"] = 0.3f,    // 30 for 100 -> 3.3
                    ["Resource_Ammo_762"] = 0.25f,   // 30 for 120 -> 4
                    ["Resource_Ammo_12Ga"] = 0.17f,  // 12 for 70  -> 5.8
                    ["Resource_Ammo_50BMG"] = 0.06f, // 6 for 100  -> 16.7
                },
                // Ordered by how common the item is in the game (loot tables + room placements), which is also
                // the auto-fallback order: abundant items are spent first, rare ones last.
                // Value per item (rounds x damage, in normal shots) grows with rarity: ~5 abundant, ~8 common,
                // ~11 uncommon, ~15 rare. Heavy items spend it in a few big hits, small ones in many weak shots.
                // Status effects only where the game itself hints at one: what the item does when eaten, or its
                // description. Heavy impacts stun and splashes blind as plain physics. See docs/NOTES.md.
                // Body parts come last: they sell well and feed quests and recipes, so the fallback reaches them only
                // when nothing else is left, cheapest first, and the precious ones (Auto = false) only by hand.
                // In exchange they hit harder (value ~ 11 + price / 15) and carry the strongest effects.
                Ammo =
                {
                    // abundant: everywhere in the world
                    A("Item_Stick", 6, 0.8f, 0.8f, tint: "#8A6A44", gravity: 0.3f, pierce: 1, visual: "Arrow"),
                    A("Item_Rock", 5, 1f, 0.7f, "ProjectileApplyStun", 10, "#8C8C8C", gravity: 0.6f, kb: 2.5f, size: 1.6f, visual: "MudBall"),
                    A("Item_Bone", 5, 0.9f, 0.85f, tint: "#E8E0C8", pierce: 1),
                    A("Item_VelvetBell", 15, 0.35f, 0.75f, tint: "#8E5A8C", kb: 1.3f),                        // meaty, earthy: no effect
                    A("Item_Rodsopp", 12, 0.4f, 0.8f, "ProjectileApplyElectricity", 15, "#C0473A"),            // "stings to the touch, metallic odor"
                    A("Item_Cactus", 10, 0.5f, 0.9f, tint: "#5E8C4A", pierce: 1),                              // spines
                    A("Item_SwingDing", 18, 0.3f, 0.9f, tint: "#D9C27A", size: 0.7f),                          // "small mushrooms"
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
                    A("Item_KarlOskar", 6, 1.3f, 0.75f, tint: "#8B5A3C", gravity: 0.3f, kb: 2f, size: 1.4f),  // "a large bolete"
                    A("Item_ChickenLeg", 8, 1f, 0.85f, "ProjectileApplyPoison", 40, "#D9A066"),               // raw: "salmonella"
                    A("Item_ChickenNashvilleHot", 7, 1.2f, 0.85f, "ProjectileApplyFire", 50, "#C0392B"),      // hot chicken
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
                    A("Item_Herb", 20, 0.55f, 1f, tint: "#6B8E3A", size: 0.6f),
                    A("Item_FrogLeg", 12, 0.9f, 0.9f, "ProjectileApplyWet", 40, "#7FA35B"),
                    A("Item_Butter", 10, 1.1f, 0.85f, "ProjectileApplyOil", 70, "#F3E08A"),                   // greasy
                    A("Item_Bark", 14, 0.8f, 0.9f, "ProjectileApplyBlind", 25, "#6E4E33"),                    // "crumbled into sawdust"
                    A("Item_Toiletpaper", 22, 0.5f, 0.9f, tint: "#F2F0EA", size: 0.8f),
                    A("Item_CottonSwab", 25, 0.45f, 1f, tint: "#F5F5F5", size: 0.5f, pierce: 1),
                    A("Item_Svinto", 14, 0.8f, 0.9f, "ProjectileApplyOil", 50, "#B9C4D0"),                    // soapy: slippery
                    A("Item_MicrofiberDishCloth", 14, 0.8f, 0.9f, "ProjectileApplyWet", 50, "#5B8FB9"),       // "horrible when used"
                    A("Item_GreenGlob", 8, 1.4f, 0.8f, "ProjectileApplyPoison", 50, "#7FBF3F", visual: "Sludge"), // "smells funky"
                    // rare
                    A("Item_Beans", 6, 2.5f, 0.9f, tint: "#7A3B2E", kb: 3f),                                  // beanbag
                    A("Item_UsedRubber", 10, 1.5f, 0.8f, "ProjectileApplyPoison", 50, "#6B5B4B", bounces: 2), // eating it poisons you
                    A("Item_MycotaSquamata", 5, 3f, 0.8f, "ProjectileApplyRoot", 30, "#7A8F4A"),              // "from dark swamplands"
                    // machine parts, from destroyed robots
                    A("Item_RobotFlesh", 10, 1.1f, 0.9f, tint: "#8E9AA0"),
                    A("Item_RobotPlate", 5, 2.4f, 1f, tint: "#9AA3A8", kb: 1.5f, pierce: 2),                  // "extremely tough"
                    A("Item_RobotJoint", 6, 2f, 0.9f, tint: "#7D8A90", kb: 3f),                               // pneumatic
                    A("Item_RobotHydraul", 8, 1.5f, 0.9f, "ProjectileApplyOil", 60, "#5A6A70"),               // hydraulic fluid
                    A("Item_RobotControlUnit", 4, 3.5f, 1f, "ProjectileApplyElectricity", 50, "#4FC3F7", auto: false),
                    // body parts, from corpses: last in the fallback, cheapest first
                    A("Item_GoblinSkin", 12, 0.9f, 0.9f, "ProjectileApplyWet", 50, "#6E8B4E", size: 1.2f),    // "like a wet suit"
                    A("Item_GoblinEye", 6, 1.8f, 1f, "ProjectileApplyBlind", 50, "#B7E05A"),                  // "see very well in dark depths"
                    A("Item_DogSkin", 12, 0.9f, 0.9f, tint: "#A07850", size: 1.2f),
                    A("Item_Intestines", 9, 1.3f, 0.85f, "ProjectileApplyPoison", 50, "#B5657A", visual: "Sludge"), // "where food goes to die"
                    A("Item_Spleen", 9, 1.3f, 0.85f, "ProjectileApplyRoot", 20, "#7A2E3A"),
                    A("Item_DogFlesh", 7, 1.6f, 0.85f, tint: "#B0605A", kb: 2f),
                    A("Item_GoblinFlesh", 8, 1.5f, 0.8f, "ProjectileApplyBlind", 30, "#7C9A50", visual: "Sludge"), // "surprisingly mushy"
                    A("Item_HumanSkin", 10, 1.3f, 0.9f, tint: "#E0B49A", kb: 1.5f, size: 1.3f),               // "the biggest organ"
                    A("Item_HumanFlesh", 6, 2.2f, 0.8f, tint: "#C46A6A", gravity: 0.3f, kb: 2.5f, size: 1.4f),
                    A("Item_Lung", 8, 1.6f, 0.9f, tint: "#E39A9A", kb: 4f, size: 1.3f),                       // a burst of air
                    A("Item_Thyroid", 5, 2.6f, 0.9f, "ProjectileApplyStun", 25, "#C9707A"),
                    A("Item_Liver", 6, 2.4f, 0.8f, "ProjectileApplyRoot", 30, "#7A2A2A", gravity: 0.3f, size: 1.3f),
                    // precious organs: hand-picked only
                    A("Item_Tongue", 5, 3.2f, 0.9f, "ProjectileApplyWet", 70, "#D9707F", auto: false),
                    A("Item_Kidney", 5, 3.2f, 0.9f, "ProjectileApplyPoison", 50, "#8E3B46", auto: false),     // filters the toxins
                    A("Item_Bladder", 5, 3.2f, 0.7f, "ProjectileApplyWet", 90, "#E8D27A", gravity: 0.4f, kb: 2f, visual: "Snowball", auto: false),
                    A("Item_Pancreas", 5, 3.4f, 0.9f, "ProjectileApplyFire", 40, "#E0A070", auto: false),     // digestive juices
                    A("Item_HumanEye", 4, 4f, 1f, "ProjectileApplyFear", 50, "#F0F0F0", auto: false),        // "the mirror to someone's soul"
                    A("Item_Brain", 3, 6f, 0.9f, "ProjectileApplyStun", 50, "#D9A0A8", auto: false),
                    A("Item_Heart", 3, 6f, 0.9f, "ProjectileApplyCharm", 35, "#B0303A", auto: false),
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

        /// One "batch": how many items make how many rounds of this caliber. Either N rounds from 1 item,
        /// or 1 round from N items when the item is worth less than one round (shotgun shells, .50 BMG).
        public (int rounds, int items) Batch(WorldResources pool, AmmoDef a)
        {
            float exact = a.Rounds * (PoolFactor.TryGetValue(pool, out var k) ? k : 1f);
            if (exact >= 0.75f) return (Mathf.Max(1, Mathf.RoundToInt(exact)), 1);
            return (1, Mathf.Max(1, Mathf.RoundToInt(1f / Mathf.Max(exact, 0.01f))));
        }

        public int RoundsPerItem(WorldResources pool, AmmoDef a) => Batch(pool, a).rounds;
        public int ItemsPerRound(WorldResources pool, AmmoDef a) => Batch(pool, a).items;
    }
}
