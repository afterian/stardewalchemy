# Stardew Alchemy - Art brief and asset list

For the art team. Written 2026-11-30 from [design plan v1](https://claude.ai/artifact/KTb8iYQdr7MdkYjWpMeuyP) (summary: [design-plan.md](design-plan.md)). Row numbers stay fixed so we can talk about "row 7"; new rows are added at the end of their batch.

The werewolf sheet and potion icon in `artwork/exports/` right now were drawn by Claude only to prove the code works. They are stand-ins: replace them. The game picks up a new file by its name, so dropping your PNG in place of ours is enough, as long as it keeps the size and layout below.

## The mod in one paragraph

A witchcraft mod for Stardew Valley, inspired by the Minecraft mod Witchery in its ideas only. You brew potions in a **Witch's Cauldron** that you can **transform** with, starting with turning into a **werewolf for a day**. Other brews give buffs and debuffs, or play harmless **pranks** on villagers and other players. The cauldron grows stronger from the **witchy decorations** you craft and place around it, so players end up building a cozy witch's room. Everything is unlocked by solving a **werewolf mystery** in town, told through letters, diary pages and cutscenes.

## What we need from you first: the style

1. **Style guide:** palette, outline and shading rules, and how brews and magic glow.
2. **Werewolf concept:** an upright wolf-person, about a head taller than the farmer, that still reads as "you". Front, side and back. Ripped trousers are our suggestion; it's yours to change.
3. **Cauldron concept:** the cauldron on its fire, plus three or four decoration pieces around it, so we can judge the witch's room at game scale.
4. **An in-game mock-up** of the werewolf standing next to a farmer and a door, and of a decorated cauldron corner next to vanilla furniture.

## Direction from the owner

- It should feel like Stardew: warm, cozy, a bit spooky and funny. Witchy, never gory.
- **The werewolf is the showpiece** and must be fun to walk around as.
- **The witch's room is the second showpiece.** Decorations should look good together and make people want to fill a room with them.
- Original art only: don't copy or trace Witchery or vanilla Stardew sprites.

## Technical rules (fixed by the game and our code)

| Kind | Pixels per frame | Notes |
| --- | --- | --- |
| Inventory item, potion, buff icon | 16 x 16 | |
| Player form (werewolf) | 32 x 32 | Feet centred at x = 16 on the bottom row (y = 31); the code lines that point up with the farmer's feet |
| Placeable furniture or decoration | 16 x 32 (1 tile) or 32 x 32 (2 tiles wide) | The bottom 16 rows sit on the floor tile(s); the top overhangs |
| Witch's Cauldron | 32 x 32 | Sits on 2 x 1 tiles |
| Effect | 16 x 16, 32 x 32 or 48 x 48 | As listed |
| Menu frame | 48 x 48 | Nine-slice |
| Character portrait | 64 x 64 | One per expression |
| Character walking sprite | 16 x 32 | 4 frames across x 4 facings down |

- Draw at 1x; the game shows it at 4x. Hard pixels, no anti-aliasing or blur.
- PNG with transparency, no colour profile.
- **Sheets:** frames left to right in the order listed. Where there are facings, one row per facing, top to bottom: **down, right, up, left**. Every frame in a sheet is the same size and lines up on the same feet/base point.
- "Tintable" means draw it in white and greys; the game colours it (brew colours).
- File names lower case with dashes, exactly as listed. Finished files go in `artwork/exports/`, editable originals in `artwork/source/`.
- If you need a bigger cell for the werewolf (say 32 x 48 for a taller one), tell us: it's one number in the code.

## Asset list

Batches follow the build order. Batch 1 is needed first; batch 2 is small. Batches 5 and later may change as the design firms up.

### Batch 1: Werewolf for a day (Phase 1, needed first)

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 1 | `werewolf.png` | 32x32 | 5 across (stand, walk 1-4) x 4 facings | **In use now.** Standing pose and a 4-frame walk cycle. The game plays the walk at about 8 frames a second, faster than the farmer's |
| 2 | `werewolf-idle.png` | 32x32 | 4 across x 4 facings | Standing still: breathing, ear twitch, tail sway. Loops |
| 3 | `werewolf-howl.png` | 32x32 | 6, facing down | Head back, howl, settle. Plays once when you change, and later as an emote |
| 4 | `werewolf-sniff.png` | 32x32 | 4 across x 4 facings | Nose down, sniffing. Later used for digging up buried clues |
| 5 | `werewolf-hurt.png` | 32x32 | 1 x 4 facings | Flinch when hit |
| 6 | `werewolf-faint.png` | 32x32 | 3, facing down | Slumps and lies down: passing out at 2 AM or at zero health |
| 7 | `transform-burst.png` | 48x48 | 8 | A swirl of silver mist and fur tufts that hides the farmer while they change (and back). Drawn over the player, centred on their feet. Must work for any farmer look, so it fully covers a 16 x 32 farmer at its peak (frames 3-5) |
| 8 | `moonlit-draught.png` | 16x16 | 1 | **In use now.** The test potion that turns you into a werewolf. Later replaced by the Werewolf Draught (row 36) |
| 9 | `buff-werewolf.png` | 16x16 | 1 | Buff bar icon while you're a werewolf: a paw or a wolf head |
| 10 | `werewolf-portrait.png` | 16x32 | 1 | The werewolf as the inventory menu shows the player (the menu's farmer picture) |

### Batch 2: Story framework test (Phase 2)

The test story the owner chose: the first time you walk from the farm to the bus stop, a cutscene shows a werewolf hunched over on the path. It sees you and runs off toward town. The next morning Abigail writes: "I know you saw it too."

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 11 | `letter-moonlit.png` | 320x180 | 1 | Letter paper for the mystery's letters: old, a little torn, a paw print or moon in a corner. Same size and text area as the game's letter backgrounds |
| 12 | `diary-page.png` | 16x16 | 1 | A torn diary page (a clue item) |
| 13 | `clue-sparkle.png` | 16x16 | 6 | Faint glint on the ground where a clue can be found. Loops |
| 14 | `quest-mystery.png` | 16x16 | 1 | Small moon-and-question-mark icon for mystery quests |
| 59 | `werewolf-actor.png` | 32x32 | 4 across x 5 rows | **In use now (stand-in).** The werewolf as a cutscene character, laid out like a villager sheet: rows 1-4 are the 4-frame walk facing down, right, up, left; row 5 is poses: 2 frames hunched over something on the ground facing right (loops), 1 frame startled looking back over its shoulder to the left, 1 frame crouched facing left. First used in the bus stop scene, where it runs off to the right |

### Batch 3: Witch's Cauldron and the witch's room (Phase 3)

The cauldron draws power from the decorations placed near it. More and better pieces raise its power, shown on the cauldron menu's power gauge. Each piece should glow faintly when the cauldron counts it.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 15 | `witchs-cauldron.png` | 32x32 | empty, idle x 4, brewing x 6, ready x 4 | Iron cauldron on a small fire. Idle: embers. Brewing: bubbles rise and pop. Ready: a curl of steam. The first frame doubles as the icon |
| 16 | `cauldron-brew.png` | 32x32 | 6 | The liquid surface, drawn over row 15 inside the rim. Tintable (each brew has its colour) |
| 17 | `cauldron-fire.png` | 32x16 | 4 | Flames under the pot while brewing. Loops |
| 18 | `cauldron-bottle.png` | 32x32 | 6 | Bottling: a little splash and a vial popping out |
| 19 | `cauldron-menu.png` | 48x48 | 1 | Nine-slice frame for the cauldron menu: dark wood, iron rivets, a few herbs |
| 20 | `cauldron-slots.png` | 18x18 | base, main, add-in, empty | Ingredient slot frames for the menu |
| 21 | `power-gauge.png` | 16x64 | frame, fill | Vertical power gauge on the menu: a tall candle or a glass tube. Fill is tintable |
| 22 | `power-aura.png` | 16x16 | 6 | Faint glow on a decoration when the cauldron counts it |

Decorations that power the cauldron (furniture, placeable; one frame unless noted). Three tiers so power grows as you craft better ones:

| # | File | Size | Frames | Tier | What it is |
| --- | --- | --- | --- | --- | --- |
| 23 | `candle-cluster.png` | 16x32 | 4 | 1 | A cluster of dripping candles. Flames flicker |
| 24 | `herb-rack.png` | 32x32 | 1 | 1 | Wall rack of drying herbs and garlic |
| 25 | `cobweb-corner.png` | 16x16 | 1 | 1 | Wall-corner cobweb, left and right versions side by side (32x16 file) |
| 26 | `mortar-pestle.png` | 16x32 | 1 | 1 | Stone mortar and pestle on a stool |
| 27 | `skull-candle.png` | 16x32 | 4 | 2 | A friendly animal skull with a candle on top. Flame flickers |
| 28 | `potion-shelf.png` | 32x32 | 1 | 2 | A shelf of odd bottles |
| 29 | `mandrake-pot.png` | 16x32 | 4 | 2 | A potted mandrake that wiggles and grumbles now and then |
| 30 | `black-cat-statue.png` | 16x32 | 1 | 2 | A carved black cat |
| 31 | `crystal-ball.png` | 16x32 | 6 | 3 | Crystal ball on a stand. Mist swirls inside |
| 32 | `rune-rug.png` | 32x32 | 1 | 3 | A round rug with a moon-and-rune pattern (floor, 2 x 2 tiles) |
| 33 | `spellbook-lectern.png` | 16x32 | 4 | 3 | Lectern with an open spellbook. Pages turn on their own |
| 34 | `moon-mirror.png` | 16x32 | 6 | 3 | Wall mirror that shows a moon. Shimmers |

Ingredients and the first brews:

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 35 | `empty-vial.png` | 16x16 | 1 | The bottle every brew goes into |
| 36 | `werewolf-draught.png` | 16x16 | 1 | Replaces row 8: the real werewolf potion |
| 37 | `wolfsbane-brew.png` | 16x16 | 1 | Turns you human early |
| 38 | `wolfsbane.png` | 16x16 | 1 | Wolfsbane flower (ingredient) |
| 39 | `mandrake-root.png` | 16x16 | 1 | Mandrake root with a tiny grumpy face (ingredient) |
| 40 | `moonpetal.png` | 16x16 | 1 | A pale flower that only opens at night (ingredient) |
| 41 | `wolf-fur.png` | 16x16 | 1 | A tuft of werewolf fur (ingredient you shed as a werewolf) |
| 42 | `crops-witch.png` | 16x32 | 6 stages + 1 harvest-ready x 3 crops | Growing sheets for wolfsbane, mandrake and moonpetal, one row per crop, same layout as a vanilla crop |

### Batch 4: Buffs and debuffs (Phase 4)

About six brews. Each needs a bottle and a buff bar icon. Names are working names.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 43 | `brews-buffs.png` | 16x16 | 6 | Bottles: Owl's Eye (night vision in the Mines), Lucky Clover (luck), Feather Step (speed), Iron Skin (defence), Magnet Tonic (pick up from further away), Sleepy Syrup (a slowing debuff to prank with) |
| 44 | `buff-icons.png` | 16x16 | 6 | Buff bar icons for the six brews, same order |

### Batch 5: Pranks (Phase 5, may change)

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 45 | `prank-items.png` | 16x16 | 4 | Toad in a Jar, Squeaky Powder, Sneezing Snuff, Hat Swap Charm |
| 46 | `toad.png` | 16x16 | hop x 4, land x 2 | Small toads that rain around a villager or player and hop away |
| 47 | `toad-cloud.png` | 48x32 | 4 | The little rain cloud that drops the toads |
| 48 | `sneeze-puff.png` | 16x16 | 4 | Sneeze cloud from a pranked villager |
| 49 | `squeak-notes.png` | 16x16 | 4 | Squeaky little notes over someone with a squeaky voice |

### Batch 6: The werewolf mystery (Phase 6, later, may change)

The real storyline. Who gives the quest is still open (the Wizard, a new character, or a townsperson with a secret), so these rows wait for that choice.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 50 | `clue-items.png` | 16x16 | about 6 | Story clue items (torn collar, silver bullet, old photo, map scrap, paw-print cast, locket) |
| 51 | `paw-prints.png` | 16x16 | 4 | Paw-print trail on the ground to follow at night |
| 52 | `wolf-shrine.png` | 32x48 | 4 | An old shrine in the woods where the mystery ends. Moonlight shimmer |
| 53 | New character (if chosen) | 64x64 portraits; 16x32 walking sheet | about 6 expressions; 4 x 4 | Only if the quest giver is a new character |

### Batch 7: More forms (Phase 7, later, may change)

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 54 | `wolfman.png` | 32x48 | stand + walk 1-4 x 4 facings | Bigger combat werewolf for the Mines |
| 55 | `wolfman-attack.png` | 48x48 | 5 across x 4 facings | Claw swipe |
| 56 | `forms-small.png` | 16x16 | stand + walk 1-4 x 4 facings, per form | Small fun forms: cat, crow, toad (one file each: `form-cat.png`, `form-crow.png`, `form-toad.png`) |

### Promotion

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 57 | `mod-icon.png` | 64x64 | 1 | Wolf head over a bubbling cauldron |
| 58 | `nexus-banner.png` | 480x120 | 1 | Night scene: a werewolf farmer outside a glowing witch's cottage, with the title |
