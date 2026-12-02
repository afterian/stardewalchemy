# Stardew Alchemy: tester guide (0.7.0)

Thanks for testing. This first slice has the Hollow Moon prologue and Episode 1, the werewolf (twice as strong underground), the cat,
crow and toad forms, the Witch's Cauldron, brews, pranks and the Grimoire. Sounds are the game's own for now. The later
episodes are in the build but switched off. They open in later updates as each one is polished.

## Getting it

- **Steam Deck:** press Play in Steam as usual. The mod pack updates itself on launch.
- **Windows:** if you ran the mod pack's setup file once, press Play in Steam. Otherwise ask afterian for the setup file.
- Check you have it: open the SMAPI console and type `alchemy`. It should say version 0.7.0.

Use a save you don't mind changing, or a new farm. The story writes to your save as you play.

## Starting the story

1. Go south from your farm into Cindersap Forest. Look for a sparkle just below the farm path: a tuft of strange fur.
   Pick it up.
2. Go back to your farm, then walk out to the bus stop. The prologue plays there.
3. From then on, letters arrive in your mailbox and your quest log tells you where to go next. Most story scenes start
   when you walk into the right place at the right time of day (the quest says when).
4. Episode 1 ends with a night stakeout at Marnie's. When you read the Wizard's letter the next day, a note says the
   story continues in a later update, and the Wizard sends you his old cauldron and the Grimoire. From there you can
   craft decorations, plant the five of each witch seed he sends (Krobus sells more, once you can reach him) and brew.

Scenes don't start during festivals, while you're a werewolf, or while riding your horse.

## Things to try

- **Werewolf:** drink a Werewolf Draught (the story gives you one later, or use `alchemy_potion`). You're faster and
  can't use tools. Tool button: claw swipe (hold for a pounce). Action button: dig or sniff. H or the left stick: howl.
  You change back the next morning, or with a Wolfsbane Draught.
- **Underground:** go into the Mines or the Volcano as a werewolf. You look the same, and your claws hit twice as hard.
- **Small forms:** brew Cat's Whisker Tonic (milk and a sardine), Crow's Wing Tonic (water and corn) or Toad's Tonic
  (water and seaweed). Each lasts a few hours. Tool button: meow at villagers, caw (sometimes a shiny thing turns up),
  or a big toad hop. Faster in the rain as a toad.
- **Cauldron and brews:** the cauldron arrives at the end of Episode 1. To try it sooner, use `alchemy_unlock`.
- **The Grimoire:** your guide book. It fills in as you go. `alchemy_grimoire` gives you one.
- **The boss (later update):** the Hollow Wolf fight in Episode 5. Stand in the moonlight to hit it harder, and step out of the red
  zones before they strike. If you lose, you wake outside with Abigail, and the den stays open so you can go back in.

## Settings

These are in `Mods/StardewAlchemy/config.json`. Start the game once to create the file.

- `BossDifficulty`: `Relaxed` (the default), `Normal` or `Souls`.
- `StoryEpisodes`: how far the story goes, from 1 to 6. It's 1 for this slice: please leave it there unless afterian
  asks you to test further.
- `PranksOnMe`: set it to `false` and other players can't prank you.

## Debug commands (type them in the SMAPI console)

| Command | What it does |
| --- | --- |
| `alchemy` | The version and the mod's status |
| `alchemy_story status` | Where you are in the story |
| `alchemy_story play` | Plays the bus stop scene now |
| `alchemy_story reset` | Forgets the story so far (to replay it) |
| `alchemy_wolf` / `alchemy_human` | Become a werewolf / turn back |
| `alchemy_form cat` (or `crow`, `toad`) | Become a small form |
| `alchemy_potion` | A werewolf test potion |
| `alchemy_grimoire` | The Grimoire |
| `alchemy_unlock` (add `all`) | The cauldron and its recipes (`all`: every decoration, ingredient and brew too) |
| `alchemy_cine` | Lists the cinematic shots; `alchemy_cine <id>` plays one |

## Reporting a problem

Say what you were doing, the in-game day and time, and where you were. Include the SMAPI log from smapi.io/log, or on
a Deck, use the Debug tools in the Mod Master settings menu to write a debug report.

## Known issues

- Sounds are the game's own sounds for now. Custom sounds come later.
- The tonics for the cat, crow and toad don't have bottle art yet. Each one shows its animal for now.
- After the stakeout, the hens aren't shown back at Marnie's.
- If you lose the boss fight, you're moved outside the waterfall straight away, instead of waking there at 6 AM.
- The Witch's lantern brew is a placeholder (Owl's Eye).
- The automated fight bot still takes some hits in the boss fight, so tell us whether the warnings feel fair to you.
