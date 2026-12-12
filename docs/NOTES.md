# Technical notes

## How the game handles ammo

- Ammo is not an item. It is a counter in the player's stats: `WorldResources` (`Resource_Ammo_9mm`, `_12Ga`, `_556`, `_762`, `_50BMG`, `_EnergyCell`), read with `EntityStats.GetWorldResource`.
- `Holdable.GetStoredAmmo()` reads the pool and `Weapon.ModifyStoredAmmo(int)` changes it: negative on reload, positive on unload (`ReclaimAmmoToStorage`, holstering). `Weapon.Shoot()` empties the magazine (`iAmmoCurrent`). `Weapon.GetDamage()` computes the damage when the projectile is dispatched.
- The HUD (`PlayerHUD` → `AmmoCounter.SetStorageAmount`) reads the pool straight from the stats, not through the weapon.
- Projectiles can carry a `ProjectileEffect` (MudBall, Snowball, EvilSeed, SuperSoaker…). That is the natural hook for giving improvised rounds their own look and behaviour.
- The Velvet Bell mushroom is `ItemIds.Item_VelvetBell`.

## What the mod patches

| Patch | Why |
|---|---|
| `Holdable.GetStoredAmmo` (postfix) | When improvised mode is active, the pool becomes the substitute items × rounds per item, plus loose rounds. |
| `Weapon.ModifyStoredAmmo` (prefix) | A reload takes improvised rounds (eating items) and counts them as "loaded" for this `InventoryItem`. An unload returns them to the loose pool, never to the real ammo pool. |
| `Weapon.Shoot` (prefix + postfix) | Improvised rounds fire first. It flags the shot and scales `bulletSpeed`, restoring the weapon's own speed afterwards. |
| `Weapon.GetDamage` (postfix) | Damage multiplier for flagged shots. |
| `AmmoCounter.SetStorageAmount` (prefix) | The HUD shows the improvised stock, the item icon and a green tint. |

## Known gaps

- Loose rounds and the "improvised in magazine" counts are kept in memory only.
- `Mowlock`, `NeuraxisF22` and `Termite` override `Shoot()` without calling the base, so they don't get the flag.
