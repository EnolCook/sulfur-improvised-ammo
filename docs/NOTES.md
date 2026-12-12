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
| `AmmoCounter.SetStorageAmount` (prefix) | The HUD shows the improvised stock, the item icon and its tint. |

### Persistence (`SavePatches.cs`)

The game saves the carried ammo pools and the inventory together in `GameManager.SaveInventoryData` (level change, level complete, stations, safe-zone exit), and rebuilds them in `GameManager.LoadEquipmentData` when the inventory UI is created. Magazines are saved as `InventoryData.currentAmmo`, with no item id, so the mod can't tag them. Instead:

| Patch | Why |
|---|---|
| `GameManager.SaveInventoryData` (prefix) | Writes the stock to `SulfurSaveState.active.PLAYER_RECORDS` as `ImprovisedAmmo:<pool>:<Item_X> -> rounds`. Rounds sitting in live magazines are added to it. `PLAYER_RECORDS` is a plain string→int dictionary only read by id, so extra keys are harmless and survive without the mod. |
| `InventoryItem.GetSerialized` (postfix) | Every saved copy of a weapon (inventory, stash, shop, insurance) drops its improvised rounds from `currentAmmo`: they're in the saved stock. |
| `GameManager.LoadEquipmentData` (prefix) | Reads the stock back and forgets the old magazines. |
| `InventoryItem.DropFromPlayer` (prefix) | The pickup is built from the weapon's `currentAmmo`: unload the improvised rounds into the stock first (instanced weapon and item). |
| `InventoryItem.OnDestroy` (prefix) | Sold, scrapped or torn down: rounds go back to the stock. On a level change this runs after the save and before the reload, so it can't double-count. |
| `InventoryItem.GetRemovedByExternalFactor` (prefix) | Death wipes, insurance and scripted removals: the rounds are lost, not refunded. |
| `LootManager.ClearAllResources` (postfix) | Medium/Hard death empties the ammo pools: the loose stock too. Kept weapons keep their magazines, like the game. |
| `GameManager.ClearPlayerInventoryAndResources` (postfix) | Hardcore death: everything, and the save keys. |

## Data

The ammo table (`AmmoTable.Defaults()`, written to `BepInEx/config/enol.sulfur.improvisedammo.ammo.json`) lists 27 common items. Every item is quality Common and their base price is 4 to 120 (read from the game's `ItemDefinition` assets). Bump `AmmoTable.CurrentVersion` when the format changes: older files are then kept as `.bak` and the defaults are rewritten.

## Known gaps

- After a reload, improvised rounds that were in a magazine come back as loose stock, not in the magazine. A weapon sold to a shop refunds its rounds to the stock at the next save.
- `Mowlock`, `NeuraxisF22` and `Termite` override `Shoot()` without calling the base, so their shots don't get flagged.
