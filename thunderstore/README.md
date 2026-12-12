# Improvised Ammo

Running dry early on and never firing your gun, or spending every coin on ammo at each trader? Improvised Ammo lets you keep shooting with whatever you carry: rocks, sticks, scrap, mushrooms, potatoes, nuts, salt…

Improvised rounds are weaker than real ammo, but each kind behaves differently. Some situations are worth switching for even when you still have bullets.

## How it works

- **Automatic fallback.** When a weapon's real ammo pool is empty, reloading loads the first improvised ammo you carry. Junk comes first, then mushrooms, then food, so you don't shoot your dinner by accident.
- **Cycle key.** Press **B** to cycle the held weapon through regular ammo and every improvised ammo you carry. The magazine is swapped on the spot and a message shows what you loaded, how many rounds per item, its damage and its effects.
- **One item, several rounds.** A rock gives 6 rounds, a Velvet Bell 15, a handful of rice 30. Bigger calibers eat more material: 5.56 ×0.8, 7.62 ×0.6, 12 gauge ×0.5, .50 BMG ×0.25. Energy weapons are not affected.
- **No ammo farming.** Unloading improvised rounds puts them back in a loose improvised stock. They never turn into real ammo.
- **Saved with your run.** Your improvised stock is saved with your inventory and follows you between levels. Rounds still in a magazine are saved back into the stock, so a reloaded save never turns them into real ammo. Dropping, selling or scrapping a weapon puts its improvised rounds back in the stock. Death follows the game's rules for your difficulty: lost when your carried ammo is lost.
- **Clear HUD.** While improvised rounds are in use, the ammo counter shows the improvised stock with the item's icon, tinted to its colour.

## The ammo

Effects use the game's own on-hit statuses (the same ones as enchantments), so they combine with your build. For example, wet targets take more from electric weapons.

| Item | Rounds (9mm) | Damage | Effect |
|---|---|---|---|
| Rock | 6 | 60 % | stun 15 %, heavy knockback, arcs, mud-ball shot |
| Stick | 4 | 70 % | pierces, arcs, flies like an arrow |
| Metal Scrap | 6 | 80 % | ricochets once |
| Bone | 4 | 65 % | pierces, fear 10 % |
| Rubber | 10 | 30 % | ricochets 3×, knockback |
| Salt | 15 | 30 % | fear 15 % (rock salt) |
| Sawdust | 20 | 20 % | blind 15 % |
| Paper | 10 | 20 % | wet 50 % (spitballs) |
| Kidney Stone | 3 | 90 % | stun 25 % |
| Fatberg Chunk | 6 | 40 % | oily 60 %, arcs |
| Velvet Bell | 15 | 40 % | poison 25 % |
| Rödsopp | 12 | 40 % | burn 20 % |
| False Sulfcap | 10 | 45 % | charm 4 % |
| Mycota Squamata | 10 | 50 % | root 30 % |
| Potato | 5 | 80 % | stun 15 %, huge knockback, arcs |
| Pine nuts / Peanut / Hazelnut / Walnut | 20 / 15 / 10 / 8 | 30–50 % | small, fast |
| Beans | 12 | 30 % | beanbag knockback |
| Rice | 30 | 15 % | birdshot |
| Berries | 15 | 25 % | wet 60 % |
| Egg | 4 | 30 % | blind 40 %, arcs, snowball-like splat |
| Snail | 6 | 30 % | root 25 % |
| Earthworm | 6 | 25 % | wet 50 % |
| Cactus | 6 | 50 % | pierces, poison 10 % |
| Seaweed | 8 | 30 % | wet 80 % |

Damage is relative to the weapon's own shot. Shot speed also changes per item: rocks and potatoes are slow and heavy, nuts and salt are close to a real bullet.

## Configuration

`BepInEx/config/enol.sulfur.improvisedammo.cfg` (or Gale's config editor):

| Setting | Default | |
|---|---|---|
| Controls / CycleKey | `B` | Cycle regular / improvised ammo. |
| Gameplay / AutoFallback | `true` | Load improvised rounds automatically when the real pool is empty. |
| Gameplay / SwapMagazineOnCycle | `true` | Unload and reload when cycling. |

The ammo list itself is in `BepInEx/config/enol.sulfur.improvisedammo.ammo.json`, written on first launch. You can add any item (by its internal `Item_...` name), remove some, or tune:

- `Rounds`, `Damage`, `Speed`
- `Gravity` (0 = straight, 1 = full arc), `Knockback`, `Size`
- `Bounces`, `Pierce`
- `OnHit`: a game attribute such as `ProjectileApplyPoison`, `ProjectileApplyFire`, `ProjectileApplyFrost`, `ProjectileApplyStun`, `ProjectileApplyElectricity`…
- `OnHitChance` (%), `OnHitStrength`
- `Visual`: `Arrow`, `MudBall`, `Snowball` or `Sludge`
- `Tint`: `#RRGGBB`
- `Pools`: limit an entry to some calibers.

Entry order is the auto-fallback priority. Pools and their rounds multipliers are in `Pools`. Delete the file to get the defaults back.

## Known limitations

- A few weapons with their own firing logic (Mowlock, Neuraxis F22, Termite) don't get the improvised damage and effects yet.

## Compatibility

Standalone, no other mod required. Made to sit alongside other mods, including [Quick Cookbook](https://github.com/EnolCook/sulfur-quick-cookbook).

Unofficial fan mod, not affiliated with Perfect Random.
