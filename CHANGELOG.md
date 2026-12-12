# Changelog

## 0.6.2

Fixed: loading your last item of an improvised ammo (all its rounds fitting in the magazine) switched the HUD back to the regular ammo icon at the end of the reload, as if the item had been wasted. The rounds were in the magazine all along; the HUD now keeps showing the improvised ammo (stock 0) until they're fired.

## 0.6.1

Fixed: after a level change (or loading a save) a weapon that was loaded with improvised rounds spawned with an empty magazine and had to be reloaded. Its magazine now comes back as it was.

## 0.6.0

Bigger calibers cost much more material, following the game's own ammo prices: a shotgun shell is worth 5.8 pistol rounds (was 2), 5.56 3.3 (was 1.25), 7.62 4 (was 1.7), .50 BMG 16.7 (was 4). A Velvet Bell now makes 3 shells instead of 8. Items worth less than one round of the caliber take several items per round. Your ammo file is replaced by the new defaults (old one kept as `.v4.bak`).

## 0.5.1

- Fixed: the ammo choice was shared by every weapon of the same caliber, so switching to your other 9mm gun kept showing the improvised stock while it fired normal bullets. Each weapon now keeps its own choice (saved with the run, by equipment slot).
- The regular ammo slot in the ammo menu uses the game's ammo box artwork instead of the tiny HUD icon.

## 0.5.0

68 improvised ammo types instead of 31. New: Swing-Ding and Karl-Oskar mushrooms, chicken (raw poisons, Nashville Hot burns), herbs, frog leg, butter, bark, cleaning junk, Green Glob, robot parts, and body parts from corpses (skins, flesh, eyes, organs). Body and machine parts come last in the automatic fallback, cheapest first; the precious ones (control unit, tongue, kidney, bladder, pancreas, human eye, brain, heart) are only loaded when you pick them. They hit harder and carry the strongest effects, like fear (eye) and charm (heart). Your ammo file is replaced by the new defaults (old one kept as `.v3.bak`).

## 0.4.0

Ammo menu: hold **B** to open a row of HUD slots with everything the held weapon can load (regular ammo, then each improvised ammo with its rounds), the highlighted one shown like the game's item prompt with its damage and effects. Built from the game's own HUD pieces and colour. Scroll with the mouse wheel and release B to load the highlighted one. The wheel doesn't switch weapons while the menu is open. A quick tap on B still cycles to the next ammo. Hold time set by `Controls / HoldForMenu` (0.25 s, 0 = no menu).

## 0.3.1

With [Battle Improvements](https://thunderstore.io/c/sulfur/p/ryuka_labs/BattleImprovements_fix/) installed, its damage numbers now name the improvised item you fired ("Velvet Bell 42") instead of the weapon's caliber ("Normal 9mm Bullet 42"). Can be turned off with `Compatibility / BattleImprovementsLabels`.

## 0.3.0

Rebalanced on the game's own data. Damage and rounds per item now follow how common each item really is (loot tables and level placements): abundant items give a few weak shots, rare ones hit harder than real ammo. Effects follow what the game says about each item: the False Sulfcap poisons (not the Velvet Bell, which no longer has an effect), Rödsopp shocks, black pepper burns, rice roots. New: Flour, Banana peel, Black Pepper, Used Rubber. Auto fallback spends the most common items first. Cycling with B now only selects; the magazine is swapped once you stop pressing (`SwapDelay`, 0.8 s), so scrolling through your ammo no longer uses one item of each kind. Your old ammo file is kept as `.v2.bak` and replaced by the new defaults.

## 0.2.0

Improvised ammo is no longer just Velvet Bells: 27 common resources (junk, mushrooms, food) can be loaded, each with its own behaviour built from the game's own effects (stun, poison, burn, fear, blind, root, wet, oil, charm, ricochets, piercing, arcing shots, arrow and mud-ball visuals). Works with 9mm, 5.56, 7.62, 12 gauge and .50 BMG weapons, with fewer rounds per item for bigger calibers. B now cycles through the ammo you carry. The ammo table is a JSON file you can edit. The improvised stock is now saved with your inventory and survives level changes and reloads; improvised rounds left in a magazine are never turned into real ammo.

## 0.1.0

First release. Velvet Bell mushrooms as improvised 9mm rounds (15 per mushroom, 40 % damage, 25 % slower), automatic fallback when the 9mm pool is empty, B to toggle, HUD shows the improvised stock, configurable substitutes.
