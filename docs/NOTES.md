# Technical notes

## How the game handles ammo

- Ammo is not an item. It is a counter in the player's stats: `WorldResources` (`Resource_Ammo_9mm`, `_12Ga`, `_556`, `_762`, `_50BMG`, `_EnergyCell`), read with `EntityStats.GetWorldResource`.
- `Holdable.GetStoredAmmo()` reads the pool and `Weapon.ModifyStoredAmmo(int)` changes it: negative on reload, positive on unload (`ReclaimAmmoToStorage`, holstering). `Weapon.Shoot()` empties the magazine (`iAmmoCurrent`). `Weapon.GetDamage()` computes the damage when the projectile is dispatched.
- The HUD (`PlayerHUD` → `AmmoCounter.SetStorageAmount`) reads the pool straight from the stats, not through the weapon.
- Projectiles can carry a `ProjectileEffect` (MudBall, Snowball, EvilSeed, SuperSoaker…). That is the natural hook for giving improvised rounds their own look and behaviour.
- The Velvet Bell mushroom is `ItemIds.Item_VelvetBell`.

## Game hooks used for the effects

- `ProjectileSystem.StartProjectile(ProjectileRay, ProjectileData, ProjectileCustomVisuals)` is where every projectile is launched. A prefix with `ref` arguments can change it right before launch: `velocity`, `gravity` (`ProjectileRay.GRAVITY` × factor), `knockbackPower`, `radius`, `bounceHits`/`bounciness`, `penetrationBehavior`/`penetrationsLeft`, `color`/`coreColor`/`hasCustomColors`, and the custom visuals prefab.
- On-hit statuses: each `ItemAttributes.ProjectileApply*` asset (`ItemAttribute`) holds `projEffectDefinition` (visual) and `applyAttributeModifier` (status, stack value, `procChance` in percent). Weapons add them to `projData.modifiersOnHit` the same way. That `FixedList32Bytes<ModifierData>` holds only **one** modifier, so ours is skipped when the weapon already has one.
- Values read from the assets (attribute, stack value, base proc %): Poison 5 / 25, Fire 25 / 20, Frost 10 / 100, Stun 3 / 20, Fear 10 / 20, Blind 5 / 100, Root 5 / 40, Wet 100 / 100, Oil 50 / 100, Charm 120 / 3, Electricity 50 / 15, Petrification 6 / 10.
- Projectile visuals with a custom prefab: `ProjectileVisualArrow`, `ProjectileMudBall`, `ProjectileSnowmanHead`, `ProjectileVisualCorruptedSludge`.

## What the mod patches

| Patch | Why |
|---|---|
| `Holdable.GetStoredAmmo` (postfix) | When improvised ammo is in use (cycled or auto fallback), the pool becomes the improvised stock for that ammo type. |
| `Weapon.ModifyStoredAmmo` (prefix) | A reload takes improvised rounds (eating backpack items) and pushes them as a segment on top of the weapon's magazine. An unload pops segments back to the loose pool; only what's left goes to the real pool. |
| `Weapon.Shoot` (prefix + postfix) | The top segment fires first: it flags what the shot is, then pops the rounds used. |
| `Weapon.GetDamage` (postfix) | Damage multiplier for flagged shots. |
| `ProjectileSystem.StartProjectile` (prefix) | Applies the round's behaviour and look. |
| `Weapon.OnUnselected` (postfix) | Clears the shot flag. |
| `InputReader.SelectByScroll` (prefix) | While the ammo menu (`AmmoMenu`) is open, the wheel moves its highlight and the weapon switch is skipped. Reads the same `mouseScrollMultiplier` as the game, so "invert scroll" applies to the menu too. |
| `AmmoCounter.SetStorageAmount` (prefix) | The HUD shows the improvised stock, the item icon and its tint. |

### Persistence (`SavePatches.cs`)

The game saves the carried ammo pools and the inventory together in `GameManager.SaveInventoryData` (level change, level complete, stations, safe-zone exit), and rebuilds them in `GameManager.LoadEquipmentData` when the inventory UI is created. Magazines are saved as `InventoryData.currentAmmo`, with no item id, so the mod can't tag them. Instead:

| Patch | Why |
|---|---|
| `GameManager.SaveInventoryData` (prefix) | Writes the stock to `SulfurSaveState.active.PLAYER_RECORDS` as `ImprovisedAmmo:<pool>:<Item_X> -> rounds`. Rounds sitting in live magazines are added to it. `PLAYER_RECORDS` is a plain string→int dictionary only read by id, so extra keys are harmless and survive without the mod. |
| `InventoryItem.GetSerialized` (postfix) | Every saved copy of a weapon (inventory, stash, shop, insurance) drops its improvised rounds from `currentAmmo`: they're in the saved stock. |
| `GameManager.LoadEquipmentData` (prefix) | Reads the stock back and forgets the old magazines. |
| `EquipmentManager.AddUsableToHands` (postfix) | The weapon from the save spawns with its real rounds only: `Improvised.RestoreMagazine` puts its improvised rounds back from the pouch, segment by segment. The save lists them as `ImprovisedAmmo:mag:<slot>:<weapon id>:<index>:<Item_X> -> rounds`, on top of counting them in the pouch, so a refill that can't happen (weapon moved, slot changed) just leaves them in the pouch. |
| `InventoryItem.DropFromPlayer` (prefix) | The pickup is built from the weapon's `currentAmmo`: unload the improvised rounds into the stock first (instanced weapon and item). |
| `InventoryItem.OnDestroy` (prefix) | Sold, scrapped or torn down: rounds go back to the stock. On a level change this runs after the save and before the reload, so it can't double-count. |
| `InventoryItem.GetRemovedByExternalFactor` (prefix) | Death wipes, insurance and scripted removals: the rounds are lost, not refunded. |
| `LootManager.ClearAllResources` (postfix) | Medium/Hard death empties the ammo pools: the loose stock too. Kept weapons keep their magazines, like the game. |
| `GameManager.ClearPlayerInventoryAndResources` (postfix) | Hardcore death: everything, and the save keys. |

## Combat (CombatPatches)

- **Weapon XP.** The game gives XP on kills only: `Npc.DistributeExperience` splits `ExperienceOnKill` between the weapons that hurt the enemy and calls `Weapon.AddExperience` for each. `Npc.RegisterExpAttributionDamage(weapon, damage)` (called from `Unit.ReceiveDamage`) is prefixed to sum, per enemy and weapon, the damage and the damage weighted by the round's `Xp` (1 for real rounds, `WeaponPatches.Firing` tells which). During `DistributeExperience`, `AddExperience` is scaled by weighted / total. Default `Xp` = clamp(Rounds x Damage / 20, 0.25, 0.8), i.e. what one item is worth in normal shots.
- **Same kind.** `Unit.ReceiveDamage(float, DamageSourceData, Hitmesh.Data, Vector3?)` prefix adds `SameKindCritChance` to `sourceData.critChance` when the round is a `Kin` ammo (machine and body parts) and its item is in the target's organ drops: every `Hitmesh.hitShapes[].organItems` plus `organItemsOnDisable` of the enemy, cached per `UnitSO`. The game then rolls the crit itself (x2, `isCritical`, crit feedback).

## Ammo choice

`Improvised.Selected(Weapon)` is keyed by the weapon's `InventoryItem` (until 0.5.0 it was per ammo pool, which leaked the choice to every weapon of that caliber). Saved as `ImprovisedAmmo:choice:<InventorySlot>:<Item_X> -> 1` in `PLAYER_RECORDS`; after a load the choice waits in `savedChoices` and is adopted by the weapon found in that `paperdollSlot.exactSlot` the first time it is queried.

## Ammo menu

`AmmoMenu` is created inside the live `PlayerHUD` (so it follows the HUD scale, colour and visibility) and copies its parts at runtime: the gadget slot sprites (`gadget0Icon`'s parent `UIGadgetHUDSlot` and its `SelectedFrame` `UIGadgetHUDSlotSelected`, 56x55, icon inset 17, number above at size 14.5), the consumable prompt's sliced `ItemDescriptionPanel` card (`consumableTooltipBg`, 112 with 96 artwork) and its 28-pt text, `colorTextElements[0]` for the small texts, and `_lastHUDColor` for the tint. The regular ammo slot shows the caliber's ammo box item artwork (`ItemIds.Ammo_9mm` → `AmmoSmall` 112x92, 12ga → `AmmoShotgun`, 5.56 → `AmmoMedium`, 7.62 → `AmmoLarge`, .50 → `Item_Ammo_Sniper`); the `WorldResource.icon` HUD sprites are 16-25 px wide. Layout taken from the PlayerHUD prefab (`tools/dump_ui_prefab.py ... consumableTooltipBg`).

## Other mods

**Battle Improvements** (`BattleImprove`, ryuka_labs fork 1.6.0) labels its damage numbers with `ClientHitFeedback.DescribeDamage(DamageTypes damageType, Weapon weapon, bool melee)`: damage type short label + caliber label + projectile type. `BattleImproveCompat` postfixes it by name, only when `Chainloader.PluginInfos` has the plugin (soft `BepInDependency` so it loads first). When `WeaponPatches.Firing` has the weapon, the label becomes the item name, with the damage type in front unless it is Normal. The postfix is wrapped in try/catch and the method lookup logs a warning if it moves.

## Data

The ammo table (`AmmoTable.Defaults()`, written to `BepInEx/config/enol.sulfur.improvisedammo.ammo.json`) lists 68 items. Entries with `"Auto": false` are skipped by the automatic fallback (only loaded when picked). Bump `AmmoTable.CurrentVersion` when the format changes: older files are then kept as `.bak` and the defaults are rewritten.

### Calibers (0.6.0)

`Pools` factors come from the ammo box items: `Ammo_9mm` 50 rounds for 50, `Ammo_556` 30 for 100, `Ammo_762` 30 for 120, `Ammo_12Ga` 12 for 70, `Ammo_50BMG` 6 for 100. Factor = 9mm price per round / caliber price per round (1, 0.3, 0.25, 0.17, 0.06). The damage multiplier applies to every pellet of a shotgun blast, so the old 0.5 made shells from common items far too cheap. `AmmoTable.Batch` returns (rounds, items): `Rounds x factor` rounds from one item when that is at least 0.75, otherwise one round from `round(1 / (Rounds x factor))` items.

### Body and machine parts (0.5.0)

Corpse loot (`organItems` in the placements) is the most plentiful thing in a run (human flesh/skin ~800 placements each, goblin ~460) but it sells for 30-250 and appears in `possibleQuestItems`. Those entries sit at the end of the table (fallback order, cheapest first) with a value of about 11 + price / 15 normal shots per item. Price 100 and up is `Auto = false`. Effects from their descriptions or plain anatomy (bladder: wet; eye: fear; heart: charm). The game's own charm proc is 3 % with a 120 s charm, so the heart stays at 35 %.

### How the defaults were balanced (0.3.0)

Rarity comes from the game's data, extracted with the scripts in `../tools` (UnityPy, local only):

- `dump_loot.py`: every `LootTable` asset with its weights. `Loot_Scavenge_<biome>` is what containers give; each item's share per biome is weight / table total. Sticks, rocks and potatoes are in almost every biome; nuts and berries only in the forest, seaweed and rice in the fortress, the fatberg in the sewers.
- `dump_placements.py`: references from the room prefab bundles (`rooms_*`) to items and loot tables: `lootItem` in room loot lists, `staticItem` on placed `Pickup`s, `organItems` for enemy organ drops. Counts: Stick 3184, Bone 1248 (organ), Rock 843, Velvet Bell 646 (caves, sewers), Cactus 609 (desert), Rödsopp 527 (forest, bridge), Egg 70, False Sulfcap 55, Mycota Squamata 18, Beans 16.
- Base price (`ItemDefinition.basePrice`) breaks ties: Mycota Squamata 120, Beans 120, Used Rubber 150.

Tiers and value per item (rounds × damage, in normal shots): abundant ~5, common ~8, uncommon ~11, rare ~15. Heavy items (potato, egg, kidney stone, fatberg, beans, Mycota) spend it in a few hits above 100 %; powders and grains in many weak shots.

Effects come from `dump_full.py` (full `ItemDefinition` typetree): `addStatusOnConsume` (False Sulfcap, Fatberg Chunk and Used Rubber poison the eater: poison on hit), `buffsOnConsume` (Black Pepper gives frost resistance: burn; Rice gives -movement speed: root), otherwise the item's flavor text (Rödsopp "stings, metallic": shock; Flour/Sawdust powder: blind; Banana peel "slippery": oil; Snail "slimey": wet). Velvet Bell only heals a little when eaten, so it has no effect. Heavy impacts stun and the egg splat blinds as plain physics.

## Consumption

`Improvised.Take` removes whole items from the backpack at reload time, before any shot; the rounds that don't fit in the magazine go to the loose stock. A partly shot item is already gone from the inventory, so it can't be cooked or eaten afterwards. Later reloads draw from the loose stock first.

The cycle key only changes the selection; `Plugin.FinishPendingSwap` unloads and reloads `SwapDelay` seconds after the last press, if the same weapon is still held. Before 0.3.0 every press reloaded at once, so scrolling through the list ate one item of each kind on the way (the rounds went to the stock, but the items were gone).

## Known gaps

- After a reload, improvised rounds that were in a magazine come back as loose stock, not in the magazine. A weapon sold to a shop refunds its rounds to the stock at the next save.
- `Mowlock`, `NeuraxisF22` and `Termite` override `Shoot()` without calling the base, so their shots don't get flagged.
