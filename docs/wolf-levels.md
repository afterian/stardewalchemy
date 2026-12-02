# Wolf levels

The werewolf's own level, 0 to 10, so the form keeps up with the late game (user, 2026-12-02: a wolf XP and level
system fed by combat and farming XP, with special attacks and passives, and Infinity-weapon damage at the top).
Code: `src/StardewAlchemy.Core/Forms/WolfLevel.cs` (every number, pinned by `tests/.../WolfLevelTests.cs`),
`src/StardewAlchemy/Forms/WolfLevels.cs` (XP tracking, level-up message), `Forms/WerewolfAbilities.cs` (the perks).
Play tests `alchemy:wolf-level-*` and `alchemy:wolf-sheds-fur`. Console: `alchemy_wolflevel [0-10]`.

## Wolf XP

- Combat XP earned as a wolf counts in full, combat XP as a human half, farming XP a quarter (at most 75 wolf XP a
  day from farming, so a big harvest can't max the wolf). The mod watches the player's own XP totals, so XP from any
  source counts.
- The wolf starts at the first change. Its starting XP comes from the farmer's XP so far: half the combat XP plus a
  quarter of the farming XP, at most level 5. Existing saves get this on load (a message says the level), so a
  late-game save starts at level 5 and earns 6 to 10 as a wolf.
- Saved in the player's `modData` (`afterian.StardewAlchemy/WolfLevel`), so each co-op player has their own wolf.

## The table

Damage is per hit. A swipe is two hits in 480 ms; the pounce hits for 1.5x a swipe hit.

| Level | Total XP | Swipe | Underground | Unlock |
| --- | --- | --- | --- | --- |
| 0 | 0 | 5-8 | 10-16 | The starting kit |
| 1 | 100 | 8-12 | 15-23 | Thick Fur: +1 defense |
| 2 | 300 | 11-16 | 20-30 | Keen Nose: sniff reaches 12 tiles (was 8) |
| 3 | 650 | 15-21 | 26-36 | Fleet Paws: +1 speed |
| 4 | 1,150 | 19-26 | 32-44 | Savage Pounce: hits all 9 tiles around the landing, 2 s cooldown (was 3) |
| 5 | 1,850 | 24-32 | 39-52 | Moon Blood: 1 health back every 2 s as a wolf |
| 6 | 2,800 | 30-39 | 46-60 | Dread Howl: 8 tiles, 3 s stun, 7 s cooldown (was 5, 2 s, 10 s) |
| 7 | 4,000 | 36-47 | 52-68 | Rending Claws: 8% crits (was 2%), x3 crit power (was x2) |
| 8 | 5,500 | 43-56 | 59-77 | Blood Frenzy: each kill heals 5 health |
| 9 | 7,400 | 51-66 | 66-86 | Alpha Lope: the run starts after 0.75 s (was 1.5), +3 speed (was +2) |
| 10 | 10,000 | 60-80 | 75-100 | Moonfang: hold the pounce 1 s; the landing is a 5x5 shockwave at twice the pounce, stunning what's left 1 s |

## Balance

- **Underground bonus:** x2 at level 0 (as before), fading by 0.075 a level to x1.25 at level 10. A flat x2 would put a
  level 10 wolf at 120-160 a hit underground, far past any weapon. With the fade, level 10 hits like the Galaxy Sword
  (60-80) above ground and the Infinity Blade (80-100) underground.
- **Damage per second:** a swipe's two hits in 0.48 s against a speed-0 sword's one hit in about 0.39 s. Level 10
  underground: about 360 a second, between a plain Infinity Blade (about 230) and a forged one; level 5 underground:
  about a plain Galaxy Sword. Swords still win on reach (a wide arc), forges, enchantments and specials.
- **Rings and buffs** boost the claws the way they boost a sword: attack (Ruby Ring, buffs), crit chance (Aquamarine)
  and crit power (Jade), plus the Fighter, Brute and Desperado professions and the Attack stat (the game's own
  `damageMonster`).
- **The swipe's two hits both land:** the swipe hits don't start the monster's short invincibility (they're 240 ms
  apart); the pounce's do, so its overlapping tiles hit once.
- **Pacing** (tests in `WolfLevelTests`): a spring-year-1 player doing the Mines as a wolf every other day reaches
  level 5 in about 17 days; farming alone takes over a year to level 10; a level 5 late-game wolf diving the Skull
  Cavern reaches level 10 in about two weeks.
- The Hollow Wolf boss's health still scales with the Combat level (unchanged).

## Showing it

- A **Wolf level** page at the top of the Grimoire's Werewolf chapter: the level and an XP bar, the XP to the next
  level, claw damage (surface and underground), the next unlock and the perks already had. Fits a Steam Deck at UI
  1.25 (play test).
- **Level up:** a HUD message per level ("Your wolf reached level N: Perk!") with the `achievement` sound, and a bark if
  it happens in wolf form. The werewolf buff's description names the level.

## Claws as tools

The swipe and pounce work the farm and the Mines too (user, 2026-12-02: the wolf couldn't mine rocks or chop trees).
Phase 1 had "no tools" on purpose, with claws that only cut weeds, grass and twigs and cracked small stones; now the
claws stand in for the axe and pickaxe. Code: `src/StardewAlchemy/Forms/WolfClaws.cs`, `Core/Forms/ClawTargets.cs`.

- **What breaks:** weeds and grass (as a sword), trees, tree stumps, twigs, large stumps and logs (as an axe), stones,
  ore and gem nodes, the Mines' big rocks, boulders and meteorites (as a pickaxe), and Mines barrels and crates.
- **Same as the tools:** each target goes through the game's own tool code with a hidden axe or pickaxe, so the wood,
  stone, ore, gems, hardwood, geodes, Mining and Foraging XP, professions, stats and secret notes all come as usual.
- **Stronger with the wolf level:** the claws are as strong as a plain tool at levels 0-1, copper at 2-3 (large stumps),
  steel at 4-6 (large logs, boulders), gold at 7-9 (meteorites) and iridium at 10. A swipe is two hits, so the claws
  work about twice as fast as one swing of that tool. Something too hard clanks and says which wolf level can break it
  (at most every 3 s). The Grimoire's Wolf level page shows the tool strength.
- **Energy:** 2 a hit on things (4 a swipe), about what the tools cost; monsters stay free.
- **Kept safe from a swipe in a fight:** saplings, fruit trees, tapped trees, Town trees (the game's own rule), bushes,
  giant crops and anything the player placed (chests, fences, machines).
- **Aiming:** on a controller the claws hit the tile the wolf faces, as the tools do. With a mouse, a click on a tile
  next to the wolf turns it to face that tile first.
- **The pounce** breaks things on every tile it hits too (9 tiles from Savage Pounce, 25 with Moonfang); a big stump or
  rock under several of those tiles takes one hit.
- Play test `alchemy:wolf-claws-tools`.

## Wolf fur

A werewolf sheds a tuft of wolf fur with a 4% chance each 10 game minutes (about 4-5 in a full wolf day), with a
rustle, so there's always fur for the Werewolf Draught (user, 2026-12-02).

## Not built (ask first)

- The Wolfman "rage" form (`wolfman.png`, switched off) could become a high-level unlock later. Not wired in.
