# Improvised Ammo

Running dry on 9mm early on and never firing your gun, or spending every coin on ammo at each trader? Improvised Ammo lets you keep shooting with what you have plenty of: **Velvet Bell** mushrooms.

## How it works

- **Automatic fallback.** When your 9mm pool is empty, reloading eats Velvet Bells from your backpack. Each mushroom gives **15 rounds**.
- **Fire mode toggle.** Press **B** to switch the held weapon between regular ammo and improvised rounds, even with real ammo left. The magazine is swapped on the spot.
- **Weaker, slower shots.** Improvised rounds deal **40 %** of the normal damage and fly **25 %** slower. Good enough to finish a fight, not a replacement for real ammo.
- **No ammo farming.** Unloading improvised rounds puts them back in a loose improvised stock. They never turn into real 9mm.
- **Clear HUD.** While improvised rounds are in use, the ammo counter shows the improvised stock, in green, with the mushroom icon.
- Mushrooms are also a cooking ingredient, so every one you shoot is a meal you don't cook.

## Configuration

`BepInEx/config/enol.sulfur.improvisedammo.cfg` (or Gale's config editor):

| Setting | Default | |
|---|---|---|
| Controls / ToggleKey | `B` | Switch between regular and improvised rounds. |
| Gameplay / AutoFallback | `true` | Use improvised rounds automatically when the real pool is empty. |
| Gameplay / SwapMagazineOnToggle | `true` | Unload and reload when toggling. |
| Gameplay / Substitutes | see below | Which item feeds which ammo pool. |

The `Substitutes` format is one entry per ammo pool, separated by `;`:

```
Resource_Ammo_9mm = Item_VelvetBell : 15 rounds : 0.4 damage : 0.75 speed
```

Ammo pools: `Resource_Ammo_9mm`, `Resource_Ammo_12Ga`, `Resource_Ammo_556`, `Resource_Ammo_762`, `Resource_Ammo_50BMG`, `Resource_Ammo_EnergyCell`. Items use the game's internal item names (`Item_...`).

## Known limitations

- Loose improvised rounds, and the improvised rounds sitting in a magazine, are not saved yet. They are lost when the level changes or a save is loaded, and rounds left in the magazine become normal rounds.
- A few weapons with their own firing logic (Mowlock, Neuraxis F22, Termite) don't apply the damage reduction yet.

## Planned

- Distinct visuals and sound for improvised shots.
- Weapon × substitute combinations with their own effects.
- Saving the improvised stock.

## Compatibility

Standalone, no other mod required. Made to sit alongside other mods, including [Quick Cookbook](https://github.com/EnolCook/sulfur-quick-cookbook).

Unofficial fan mod, not affiliated with Perfect Random.
