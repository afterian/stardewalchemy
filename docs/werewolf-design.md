# Stardew Alchemy - Werewolf abilities and code

What the werewolf form does and how the code runs it. Written 2026-11-30. The art team owns how the werewolf looks;
the sprites the code needs are the werewolf rows of the [art list](art-asset-list.md#batch-1-werewolf-for-a-day-phase-1-needed-first).
Numbers are first guesses, tuned after play tests; each lives in `FormRules` (Core) with a test that pins it.

**Priority:** **P1** = the first werewolf release. **P2** = after P1 feels right. The Wolfman combat form for the
Mines is separate (art list batch 7).

## Abilities

| Ability | Priority | What happens | Controls (keyboard and mouse / controller) | Cost and limits |
| --- | --- | --- | --- | --- |
| Walk | P1 (built) | Faster than the farmer (+2 speed buff) | Normal movement | None |
| Lope | P1 | After a few steps (1.5 s) in one direction, switches to the lope animation and gets +2 more speed | Automatic (owner's choice); ends when you stop, turn or bump something | None |
| Claw swipe | P1 | Replaces tools and weapons: two quick hits on the tile in front. Damages monsters; chops and mines like an axe and pickaxe whose strength grows with the wolf level (docs/wolf-levels.md, "Claws as tools") | Use tool button / X | 5-15 damage by Combat level. 2 energy per hit on objects, free on monsters |
| Pounce | P1 | Hold to charge, release to leap up to 3 tiles forward, hitting what you land on | Hold, then release, the use tool button / X | 6 energy, 3 s cooldown. Stops at water, walls and cliffs |
| Sniff | P1 | Marks buried and hidden things within 8 tiles for 10 s: artifact spots, forage, story clues | Hold the action button / A for 0.5 s with nothing to talk to or open | Free |
| Dig | P1 | Digs up an artifact spot or a story clue without a hoe | Action button / A on the spot | 3 energy |
| Howl | P1 | Monsters within 5 tiles are stunned for 2 s; villagers nearby react | Howl key (H) / left stick click, both changeable | 10 s cooldown |
| Night eyes | P1 | Light around the player at night and in the Mines | Automatic | None |
| Villagers are surprised | P1 | A villager you walk up to or try to talk to shows a surprised emote and a little jump. You can't talk to, gift or show items to villagers while a werewolf (owner's choice). Nothing is lost: no friendship change, quests, birthdays and gift counts are untouched, and cutscenes, festivals and story events still play (as the human) | Automatic; the action button on a villager does nothing else | None |
| Eat, pick up, open doors, chests and menus, sit, sleep | P1 | As normal, with werewolf animations | As normal | None |
| Animals keep away | P2 | Farm animals and pets back off and can't be petted | Automatic | None |
| Swim | P2 | Werewolf in the bath house pool instead of showing the human | As normal | None |
| Idle fidgets | P2 | After 8 s standing still, plays a random fidget | Automatic | None |
| Tracking | P2, story | Sniff also shows a trail to the next story clue | Sniff | Story only |

**Can't:** use tools or weapons (the claws do their work), fish, ride the horse, change clothes, wear a hat (hats stay off, owner's choice), or talk to villagers. Cutscenes and festivals show the human for now.

## How the code runs it

- **Form state:** `FormState` in the player's `modData` (`werewolf@<day>`), so co-op players see each other's form; it ends at the end of the day. Built.
- **Drawing:** a Harmony prefix on `Farmer.draw` draws the werewolf instead of the farmer. A small animation player
  (`FormAnimator`, P1) picks the set and frame from what the player is doing, in this order: changing > hurt > faint >
  pounce > swipe > howl > dig > sniff > eat > hold up > sit > sleep > swim > lope > walk > idle > fidget.
- **Input:** a werewolf input handler takes the use tool and action buttons before the game does (the tool button is
  already blocked, built), so swipe, pounce, sniff and dig never reach vanilla tools.
- **Hits:** swipe and pounce damage monsters through the game's own `damageMonster`, and break objects through the
  same code a weapon uses on weeds and grass, so drops and quests work as with a sword.
- **Sockets:** a frame map (`werewolf-frame-layout.json`, from the art team) gives two points per frame: the eyes
  (night eyes glow) and the front paw (a held or picked-up item). Hats are never drawn. With no frame map the code skips
  the glow and draws held items above the cell.
- **Villagers:** a Harmony prefix on `NPC.checkAction` (talk, gift, quest item) returns early for villagers while the
  player is a werewolf and plays the surprise reaction instead; events and festivals are untouched because they show the
  human. A play test checks a villager can't be talked to or gifted, friendship is unchanged, and they talk normally the
  next day.
- **Changing:** drinking the draught plays the change-in sequence (about 2.5 s, player frozen): transform effect, then
  the shake set, then the howl set. Changing back (morning, Wolfsbane, passing out) plays the transform effect only (about
  1.5 s). Built (0.3.0), with the art team's sheets.
- **Tests:** each ability gets a play test through Mod Master's test API, like the built `alchemy:wolf-*` ones: swipe
  breaks a weed and hurts a slime, pounce moves 3 tiles and stops at a wall, dig empties an artifact spot, sniff marks one,
  howl stuns a monster, lope starts after 1.5 s in one direction, a villager can't be talked to. Render tests check every set is drawn from its sheet.

## Animation sets the code plays

The art list rows give each sheet's size and layout. Speeds are how fast the code plays them; tell us if a set needs
different timing.

| Set | Facings | Frames | Plays | Speed | Art list row |
| --- | --- | --- | --- | --- | --- |
| Stand + walk | 4 | 1 + 4 | Walk loops | 130 ms a frame | 1 (built) |
| Idle | 4 | 4 | Loops | 250 ms | 2 |
| Howl | 4 | 6 | Once, holds frame 4 for 600 ms | 120 ms | 3 |
| Sniff | 4 | 4 | Loops | 160 ms | 4 |
| Hurt | 4 | 2 | Once | 100 ms | 5 |
| Faint | down | 3 | Once, holds the last | 150 ms | 6 |
| Transform effect | - | 8 | Once | 80 ms | 7 |
| Lope | 4 | 6 | Loops | 90 ms | 60 |
| Claw swipe | 4 | 8 (4 per paw) | Once | 60 ms | 61 |
| Swipe effect | 4 | 4 | Once | 60 ms | 62 |
| Pounce | 4 | 7 (charge 2, leap 3, land 2) | Charge holds frame 2 | 80 ms | 63 |
| Landing effect | - | 5 | Once | 70 ms | 64 |
| Dig | 4 | 6 | Loops twice | 80 ms | 65 |
| Dig effect | - | 6 | Once | 70 ms | 66 |
| Sniff marker | - | 8 | Loops | 100 ms | 67 |
| Eat | down | 6 | Once | 100 ms | 68 |
| Hold up | down | 2 | Holds | - | 69 |
| Sit | 4 | 1 | Holds | - | 70 |
| Sleep | down | 2 | Loops | 600 ms | 71 |
| Shake (after changing) | down | 5 | Once | 80 ms | 74 |
| Howl effect | - | 6 | Once | 100 ms | 75 |
| Night eyes | - | 2 | Loops | 400 ms | 76 |
| Swim (P2) | 4 | 4 | Loops | 150 ms | 72 |
| Fidgets (P2) | down | 3 fidgets, 4-6 frames each | Once each | 120 ms | 73 |
| Cutscene actor | 4 + poses | 4 walk + poses | - | - | 59 (built) |

**Status (0.3.0):** every P1 row above is built, plus P2 swim and fidgets; animals keeping away and tracking are not.
The howl key is `HowlKey` in config.json ("H, LeftStick"). A tool-button tap swipes; holding it 0.25 s charges a pounce.

## Owner's answers (2026-11-30)

- Lope: automatic. It just moves faster, and after a few steps in one direction it runs.
- Villagers: surprised. No interaction with them while a werewolf, without breaking the game.
- Hats: stay off.
