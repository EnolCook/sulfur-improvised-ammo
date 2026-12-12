<!-- repo-only -->
<p align="center"><img src="assets/icon.png" width="160" alt="Improvised Ammo icon"></p>
<!-- /repo-only -->

# Improvised Ammo

Running dry early on and never firing your gun, or spending every coin on ammo at each trader? Improvised Ammo lets you keep shooting with whatever you carry: rocks, sticks, scrap, mushrooms, potatoes, nuts, salt…

## Who it's for

This is a **beginner-friendly** mod. It's meant for:

- **New players** still learning to manage their ammo, who end up with an empty gun two rooms into a run.
- **Players who'd rather not farm ammo** between runs, and want another way to keep their gun fed.
- **Players less at ease with melee**, who still want to use their pistol instead of being forced into close combat.

If you already know SULFUR well, or you're deep into your runs with plenty of ammo and good weapons, this mod probably isn't for you: the common improvised rounds are deliberately weaker than real ammo and won't change much for you.

Each kind behaves differently (poison, knockback, ricochets, arcs…), so even with a few bullets left some situations are worth switching for.

## How it works

- **Automatic fallback.** When a weapon's real ammo pool is empty, reloading loads the first improvised ammo you carry. The most common items go first, so your rare ones stay in the bag.
- **Ammo menu.** Hold **B**: a row of HUD slots under the crosshair shows regular ammo and every improvised ammo the held weapon can load, with the rounds available, and the highlighted one's name, damage and effects. Scroll with the mouse wheel (it doesn't switch weapons while the menu is open) and release B to load your pick. Nothing is used until you release.
- **Quick cycle.** Tap **B** to go to the next ammo instead. A message shows each choice, how many rounds per item, its damage and its effects. The magazine is only swapped once you stop tapping (0.8 s), so tapping past an ammo doesn't use one of those items.
- **68 items.** Mushrooms, rocks, food, junk, machine parts and body parts. A rock gives 5 rounds, a Velvet Bell 15, a bag of rice 30. Bigger calibers eat more material, in proportion to what one real round of that caliber is worth in the game (ammo box price ÷ rounds): a 5.56 round counts as 3.3 pistol rounds, 7.62 as 4, a shotgun shell as 5.8, a .50 BMG round as 16.7. A Velvet Bell gives 15 pistol rounds but 3 shotgun shells; when an item is worth less than one round, a round takes several items (a Heart makes one shell from 2 hearts, a .50 round from a stick takes 3 sticks). Energy weapons are not affected.
- **An item loaded is an item spent.** Reloading takes the whole item out of your backpack straight away; the rounds it doesn't fit in the magazine wait in a loose improvised stock. A half-shot mushroom can't go back into a recipe. The next reloads use that stock first, and only take a new item when it runs out: with 15 rounds per Velvet Bell and an 8-round pistol, the first reload eats one mushroom and keeps 7 rounds aside, the second uses those 7 and eats the next one.
- **Switching ammo loses nothing.** Swapping to another ammo puts the rounds left in the magazine back in that stock, ready for the next time you pick it.
- **No ammo farming.** Unloading improvised rounds puts them back in that stock. They never turn into real ammo or back into items.
- **Weapon XP stays earned.** Kills with improvised rounds level your gun more slowly: the XP share follows what the item is worth, from 25 % for sticks, rocks and Velvet Bells to 80 % for hearts and brains. Shown in the ammo info. Real ammo is unchanged.
- **Know your enemy.** Body and machine parts get +50 % crit chance against the kind of enemy they come from: goblin skin at goblins, human flesh at humans, robot plates at robots. Crits are the game's own (double damage).
- **Saved with your run.** Your improvised stock is saved with your inventory and follows you between levels. Your magazines come back loaded as they were on the next level, and a reloaded save never turns improvised rounds into real ammo. Dropping, selling or scrapping a weapon puts its improvised rounds back in the stock. Death follows the game's rules for your difficulty: lost when your carried ammo is lost.
- **Clear HUD.** While improvised rounds are in use, the ammo counter shows the improvised stock with the item's icon, tinted to its colour.

## The ammo

Rarer items are worth more. How common an item is comes from the game's own data (loot tables and where items are placed in levels), and it sets the total value of one item: about 5 normal shots for abundant items, 8 for common, 11 for uncommon, 15 for rare. Heavy items spend that value in a few hits that can beat a real bullet, small ones in many weak shots.

Effects follow what the game already says about each item: the False Sulfcap poisons you when eaten, so it poisons on hit; black pepper protects you from frost, so it burns; rice slows you down, so it can root. Items the game gives no effect to only differ physically (weight, speed, piercing, ricochets). Effects use the game's own on-hit statuses, the same ones as enchantments, so they combine with your build. For example, wet targets take more from electric weapons.

| Item | Rarity | Rounds (9mm) | Damage | Effect | Why |
|---|---|---|---|---|---|
| Stick | abundant | 6 | 80 % | pierces, arcs, flies like an arrow | |
| Rock | abundant | 5 | 100 % | stun 10 %, heavy knockback, arcs, mud-ball shot | |
| Bone | abundant | 5 | 90 % | pierces | |
| Velvet Bell | abundant | 15 | 35 % | soft, slow | a meaty mushroom, no effect when eaten |
| Rödsopp | abundant | 12 | 40 % | shock 15 % | "stings to the touch, metallic odor" |
| Cactus | abundant | 10 | 50 % | pierces | spines |
| Swing-Ding | abundant | 18 | 30 % | small | "small mushrooms" |
| Potato | common | 5 | 150 % | stun 15 %, huge knockback, arcs | |
| Salt | common | 20 | 40 % | small, fast | |
| Flour | common | 20 | 40 % | blind 30 % | "crushed into a fine powder" |
| Peanut / Pine nuts / Hazelnut / Walnut | common | 20 / 16 / 10 / 8 | 40–100 % | small, fast | the harder to crack, the harder it hits |
| Berries | common | 16 | 50 % | wet 40 % | juice |
| Snail | common | 10 | 80 % | wet 50 % | "cold and slimey" |
| Earthworm | common | 10 | 60 % | | |
| Karl-Oskar | common | 6 | 130 % | knockback, arcs | "a large bolete" |
| Chicken Leg | common | 8 | 100 % | poison 40 % | raw chicken: "salmonella" |
| Nashville Hot Chicken | common | 7 | 120 % | burn 50 % | hot |
| Paper | uncommon | 15 | 70 % | | |
| Sawdust | uncommon | 25 | 45 % | blind 25 % | "powderous dust" |
| Rubber | uncommon | 14 | 80 % | ricochets 3×, knockback | |
| Metal Scrap | uncommon | 8 | 140 % | ricochets once | "screws and bolts" |
| Banana peel | uncommon | 9 | 120 % | oily 60 % | "might be slippery" |
| Black Pepper | uncommon | 20 | 55 % | burn 30 % | eating it gives frost resistance |
| Rice | uncommon | 30 | 35 % | root 15 %, birdshot | eating it slows you down |
| Seaweed | uncommon | 14 | 80 % | wet 60 % | |
| False Sulfcap | uncommon | 11 | 100 % | poison 60 % | eating it poisons you |
| Fatberg Chunk | uncommon | 5 | 200 % | poison 50 %, knockback, arcs | eating it poisons you, "rock-like" |
| Egg | uncommon | 4 | 250 % | blind 50 %, arcs, splat | |
| Kidney Stone | uncommon | 4 | 275 % | stun 25 % | "surprisingly hard" |
| Herbs | uncommon | 20 | 55 % | small | |
| Frog Leg | uncommon | 12 | 90 % | wet 40 % | |
| Butter | uncommon | 10 | 110 % | oily 70 % | greasy |
| Bark | uncommon | 14 | 80 % | blind 25 % | "crumbled into sawdust" |
| Toilet Paper | uncommon | 22 | 50 % | | |
| Cotton Swabs | uncommon | 25 | 45 % | small, pierces | |
| Soapy Wool | uncommon | 14 | 80 % | oily 50 % | soap is slippery |
| Microfiber Dish Cloth | uncommon | 14 | 80 % | wet 50 % | "horrible when used" |
| Green Glob | uncommon | 8 | 140 % | poison 50 %, sludge shot | "smells funky" |
| Beans | rare | 6 | 250 % | huge knockback (beanbag) | |
| Used Rubber | rare | 10 | 150 % | poison 50 %, ricochets 2× | eating it poisons you |
| Mycota Squamata | rare | 5 | 300 % | root 30 % | "from dark swamplands" |

**Machine parts and body parts.** What you harvest from corpses and destroyed robots is the most plentiful loot of a run, but it sells well and feeds recipes and quests. So these come last: the automatic fallback only reaches them when nothing else is left, cheapest first, and the precious ones (marked ✋) are never loaded automatically, only when you pick them. In exchange they're worth more per item and carry the strongest effects.

| Item | Rounds (9mm) | Damage | Effect | Why |
|---|---|---|---|---|
| Robot flesh | 10 | 110 % | | |
| Robot plate | 5 | 240 % | pierces 2×, knockback | "extremely tough" |
| Robot joint | 6 | 200 % | huge knockback | pneumatic |
| Robot hydraul | 8 | 150 % | oily 60 % | hydraulic fluid |
| Robot control unit ✋ | 4 | 350 % | shock 50 % | |
| Goblin skin | 12 | 90 % | wet 50 % | "like a wet suit" |
| Goblin eye | 6 | 180 % | blind 50 % | "see very well in dark depths" |
| Dog skin | 12 | 90 % | | |
| Intestines | 9 | 130 % | poison 50 %, sludge shot | "where food goes to die" |
| Spleen | 9 | 130 % | root 20 % | |
| Dog flesh | 7 | 160 % | knockback | |
| Goblin flesh | 8 | 150 % | blind 30 %, sludge shot | "surprisingly mushy" |
| Human skin | 10 | 130 % | knockback | "the biggest organ" |
| Human flesh | 6 | 220 % | heavy knockback, arcs | |
| Lung | 8 | 160 % | huge knockback | a burst of air |
| Thyroid | 5 | 260 % | stun 25 % | |
| Liver | 6 | 240 % | root 30 %, arcs | |
| Tongue ✋ | 5 | 320 % | wet 70 % | |
| Kidney ✋ | 5 | 320 % | poison 50 % | filters toxins |
| Bladder ✋ | 5 | 320 % | wet 90 %, knockback, arcs, splash | |
| Pancreas ✋ | 5 | 340 % | burn 40 % | digestive juices |
| Human eye ✋ | 4 | 400 % | fear 50 % | "the mirror to someone's soul" |
| Brain ✋ | 3 | 600 % | stun 50 % | |
| Heart ✋ | 3 | 600 % | charm 35 % (turns them on their friends) | |

Damage is relative to the weapon's own shot. Shot speed also changes per item: rocks and potatoes are slow and heavy, nuts and salt are close to a real bullet.

## Configuration

`BepInEx/config/enol.sulfur.improvisedammo.cfg` (or Gale's config editor):

| Setting | Default | |
|---|---|---|
| Controls / CycleKey | `B` | Tap: next ammo. Hold: ammo menu. |
| Controls / HoldForMenu | `0.25` | Seconds to hold the key before the menu opens. `0` = no menu, the key only cycles. |
| Gameplay / AutoFallback | `true` | Load improvised rounds automatically when the real pool is empty. |
| Gameplay / SwapMagazineOnCycle | `true` | Unload and reload when cycling. |
| Gameplay / SwapDelay | `0.8` | Seconds after the last cycle key press before the magazine is swapped. |
| Gameplay / ImprovisedXpScale | `1` | Multiplier on the weapon XP share of improvised rounds. `0` = no XP from them. |
| Gameplay / SameKindCritChance | `0.5` | Extra crit chance for a body or machine part fired at its own kind of enemy. `0` = off. |
| Compatibility / BattleImprovementsLabels | `true` | With Battle Improvements, its damage numbers show the improvised item fired instead of "Normal 9mm Bullet". |

The ammo list itself is in `BepInEx/config/enol.sulfur.improvisedammo.ammo.json`, written on first launch. You can add any item (by its internal `Item_...` name), remove some, or tune:

- `Rounds`, `Damage`, `Speed`
- `Gravity` (0 = straight, 1 = full arc), `Knockback`, `Size`
- `Bounces`, `Pierce`
- `OnHit`: a game attribute such as `ProjectileApplyPoison`, `ProjectileApplyFire`, `ProjectileApplyFrost`, `ProjectileApplyStun`, `ProjectileApplyElectricity`…
- `OnHitChance` (%), `OnHitStrength`
- `Visual`: `Arrow`, `MudBall`, `Snowball` or `Sludge`
- `Tint`: `#RRGGBB`
- `Pools`: limit an entry to some calibers.

Entry order is the auto-fallback priority (most common first). Pools and their rounds multipliers are in `Pools`. Delete the file to get the defaults back.

## Known limitations

- A few weapons with their own firing logic (Mowlock, Neuraxis F22, Termite) don't get the improvised damage and effects yet.

## Install

With a mod manager (Gale, r2modman…), install it from the mod's page. By hand: put `ImprovisedAmmo.dll` in `BepInEx/plugins/` on top of BepInEx 5 (BepInExPack 5.4.2305).

## Compatibility

Standalone, no other mod required. Made to sit alongside other mods, including [Quick Cookbook](https://github.com/EnolCook/sulfur-quick-cookbook).

- **Battle Improvements**: its damage numbers name the improvised item you fired (e.g. "Velvet Bell 42" rather than "Normal 9mm Bullet 42"). Nothing changes if it isn't installed.

Unofficial fan mod, not affiliated with Perfect Random.

<!-- repo-only -->
## Building

See [docs/BUILDING.md](docs/BUILDING.md). Technical notes: [docs/NOTES.md](docs/NOTES.md).

## License

MIT. Unofficial fan mod, not affiliated with Perfect Random. Game names and art belong to their owners.
<!-- /repo-only -->
