# Stardew Alchemy - Art brief and asset list

For the art team. Written 2026-11-30 from [design plan v1](https://claude.ai/artifact/KTb8iYQdr7MdkYjWpMeuyP) (summary: [design-plan.md](design-plan.md)). Row numbers stay fixed so we can talk about "row 7"; new rows are added at the end of their batch.

The werewolf sheet and potion icon in `artwork/exports/` right now were drawn by Claude only to prove the code works. They are stand-ins: replace them. The game picks up a new file by its name, so dropping your PNG in place of ours is enough, as long as it keeps the size and layout below.

## The mod in one paragraph

A witchcraft mod for Stardew Valley, inspired by the Minecraft mod Witchery in its ideas only. You brew potions in a **Witch's Cauldron** that you can **transform** with, starting with turning into a **werewolf for a day**. Other brews give buffs and debuffs, or play harmless **pranks** on villagers and other players. The cauldron grows stronger from the **witchy decorations** you craft and place around it, so players end up building a cozy witch's room. Everything is unlocked by solving a **werewolf mystery** in town, told through letters, diary pages and cutscenes.

## How to read this list

The art team owns the look of everything. Each row says only what the code needs: the file name, the cell size, the frames and facings, and what the asset is for in the game. Anything about appearance is yours to decide. Original art only: don't copy Witchery or vanilla Stardew sprites.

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
- If a set needs a bigger cell than listed (a taller werewolf, a longer leap), tell us: it's one number in the code.
- Speeds in the werewolf rows are how fast the code plays a set; tell us if your animation needs other timing.

## Asset list

Batches follow the build order. Batch 1 is needed first; batch 2 is small. Batches 5 and later may change as the design firms up.

### Batch 1: Werewolf form (needed first)

What each set is used for and when it plays is in [werewolf-design.md](werewolf-design.md). All werewolf body sheets: one row per facing (down, right, up, left) unless it says "down only"; feet on the bottom row, body centred (x = 16 in 32-wide cells, x = 24 in 48-wide cells), the same registration in every sheet so the code can switch sets mid-move.

| # | File | Size | Frames | Speed | Used for |
| --- | --- | --- | --- | --- | --- |
| 1 | `werewolf.png` | 32x32 | 5 across (stand, walk 1-4) x 4 facings | walk 130 ms | **In use now (stand-in).** Standing and walking |
| 2 | `werewolf-idle.png` | 32x32 | 4 x 4 facings, loops | 250 ms | Standing still |
| 3 | `werewolf-howl.png` | 32x32 | 6 x 4 facings, holds frame 4 | 120 ms, hold 600 ms | Howl ability; end of changing into a werewolf |
| 4 | `werewolf-sniff.png` | 32x32 | 4 x 4 facings, loops | 160 ms | Sniff ability |
| 5 | `werewolf-hurt.png` | 32x32 | 2 x 4 facings | 100 ms | Hit by a monster |
| 6 | `werewolf-faint.png` | 32x32 | 3, down only, holds the last | 150 ms | Passing out at 2 AM or at zero health |
| 7 | `transform-burst.png` | 48x48 | 8 | 80 ms | Effect drawn over the player, centred on the feet, while they change either way. Frames 3-5 must fully hide a 16 x 32 farmer and the 32 x 32 werewolf (the swap happens behind it) |
| 8 | `moonlit-draught.png` | 16x16 | 1 | - | **In use now (stand-in).** Test potion item. Later replaced by row 36 |
| 9 | `buff-werewolf.png` | 16x16 | 1 | - | Buff bar icon while in werewolf form |
| 10 | `werewolf-portrait.png` | 16x32 | 1 | - | The player picture in the inventory menu while in werewolf form |
| 60 | `werewolf-lope.png` | 48x32 | 6 x 4 facings, loops | 90 ms | Lope: the run it breaks into after a few steps in one direction |
| 61 | `werewolf-swipe.png` | 48x48 | 8 across (4 first hit, 4 second hit) x 4 facings | 60 ms | Claw swipe: the hit lands on frames 3 and 7. Reach covers the tile in front of the feet |
| 62 | `swipe-slash.png` | 32x32 | 4 x 4 facings | 60 ms | Hit effect drawn on the tile in front |
| 63 | `werewolf-pounce.png` | 48x48 | 7 across (charge 2, leap 3, land 2) x 4 facings | 80 ms; charge holds frame 2 | Pounce. The code moves the player along the leap; draw the leap in place |
| 64 | `pounce-land.png` | 32x16 | 5 | 70 ms | Effect where a pounce lands |
| 65 | `werewolf-dig.png` | 32x32 | 6 x 4 facings, loops twice | 80 ms | Dig ability |
| 66 | `dig-dirt.png` | 16x16 | 6 | 70 ms | Effect on the dug tile |
| 67 | `sniff-marker.png` | 16x16 | 8, loops | 100 ms | Marker over each thing Sniff finds |
| 68 | `werewolf-eat.png` | 32x32 | 6, down only | 100 ms | Eating or drinking |
| 69 | `werewolf-hold-up.png` | 32x32 | 2, down only, holds | - | Holding a picked-up item for the "you got" moment; the item is drawn at the frame map's paw point |
| 70 | `werewolf-sit.png` | 32x32 | 1 x 4 facings | - | Sitting on chairs and benches |
| 71 | `werewolf-sleep.png` | 32x32 | 2, down only, loops | 600 ms | In bed; asleep after passing out |
| 72 | `werewolf-swim.png` | 32x32 | 4 x 4 facings, loops | 150 ms | P2: in the bath house pool |
| 73 | `werewolf-fidget.png` | 32x32 | 3 rows, down only: fidget A 6, fidget B 5, fidget C 4 | 120 ms | P2: random idle fidgets after 8 s still |
| 74 | `werewolf-shake.png` | 32x32 | 5, down only | 80 ms | Right after changing into a werewolf, before the howl |
| 75 | `howl-effect.png` | 48x48 | 6 | 100 ms | Effect around the player while howling (shows the stun area, 5 tiles) |
| 76 | `night-eyes.png` | 8x8 | 2, loops | 400 ms | Glow drawn at the frame map's eye point at night and in the Mines |
| 77 | `werewolf-frame-layout.json` | - | - | - | For every frame of every werewolf body sheet: `eyes` (glow point) and `paw` (held item point), in cell pixels. No hat point: hats stay off. Same shape as Stardew Meow's `jon-snow-frame-layout.json` |

### Batch 2: Story framework test (Phase 2)

The test story the owner chose: the first time you walk from the farm to the bus stop, a cutscene shows a werewolf hunched over on the path. It sees you and runs off toward town. The next morning Abigail writes: "I know you saw it too."

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 11 | `letter-moonlit.png` | 320x180 | 5 papers: story, Abigail, Abigail with a doodle in a corner, Hester's diary page (with room for a pressed flower on page III), the Wizard | Letter backgrounds for the story's letters and diary pages. Same size and text area as the game's letter backgrounds |
| 12 | `diary-page.png` | 16x16 | 1 | A torn diary page (a clue item) |
| 13 | `clue-sparkle.png` | 16x16 | 6, loops | Glint on the ground or a fence where a clue can be picked up. Must read at night too (the code pulses it faster when you're close) |
| 14 | `quest-mystery.png` | 16x16 | 1 | Small moon-and-question-mark icon for mystery quests |
| 59 | `werewolf-actor.png` | 32x32 | 4 across x 5 rows | **In use now (stand-in).** The werewolf as a cutscene character, laid out like a villager sheet: rows 1-4 are the 4-frame walk facing down, right, up, left; row 5 is poses: 2 frames hunched over something on the ground facing right (loops), 1 frame startled looking back over its shoulder to the left, 1 frame crouched facing left. First used in the bus stop scene, where it runs off to the right |

### Batch 2b: The Grimoire (guide book)

The in-game guide book, built like Stardew Thaumaturge's Almanac: a two-page book menu with chapter tabs along the top, a list of entries on the left page and the chosen entry on the right. Entries show item icons that already exist, so the book itself needs only these.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 78 | `grimoire.png` | 16x16 | 1 | The book as an item (opens the menu when used) |
| 79 | `grimoire-frame.png` | 48x48 | 1 | Nine-slice border for the open-book menu. The two pages and the gutter are the stretched middle; text is drawn on it, so it must keep dark text readable |
| 80 | `grimoire-chapters.png` | 16x16 | 7 | Chapter tab icons, in order: The Mystery, The Werewolf, The Witch's Cauldron, The Witch's Room, Brews, Pranks, Other Forms |
| 81 | `grimoire-tab.png` | 24x24 | 3 | The tab each chapter icon sits on: normal, selected, locked |
| 82 | `grimoire-goal.png` | 9x9 | 2 | Goal checkbox: open, ticked |
| 83 | `grimoire-locked.png` | 16x16 | 1 | Shown in place of an entry's icon until it opens |
| 84 | `grimoire-headers.png` | 128x32 | 7 | Optional (the book works without them): a header picture at the top of each chapter's first page, same order as row 80 |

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
| 42 | `crops-witch.png` | 16x32 | 6 stages + 1 harvest-ready x 3 crops, plus 1 night-glow overlay for wolfsbane's last stage | Growing sheets for wolfsbane, mandrake and moonpetal, one row per crop, same layout as a vanilla crop |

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

### Batch 6: The Hollow Moon story

From the story script in [docs/story/](story/00-conventions.md). Each row says where it is used; the look is yours.

| # | File | Size | Frames | Used for |
| --- | --- | --- | --- | --- |
| 50 | `clue-items.png` | 16x16 | 7: Strange Grey Fur, Grey Fur Tuft, Torn Diary Page, Silver Shot, Hollow Wolf Fur, Abigail's Note, Abigail's Lure | Story items (the Strange Grey Fur starts the story; episodes 1, 3, 4, 5) |
| 51 | `paw-prints.png` | 16x16 | 4 facings (down, right, up, left), plus the same 4 as a glowing variant | The trails in scenes 2.3 and 5.2; the glowing variant is the one you can inspect at night. **Still to draw (2026-12-26): the file has only the 4 plain prints. In scene 5.2 the glowing ones now lie on every tile, by day too, so they must stand out on grass, dirt and in the dark; code lights up the plain ones until then** |
| 52 | `hester-seal.png` | 16x16 | 3: whole, broken on the ground, a broken shard as an item | The broken seal at the den entrance (scene 5.3) |
| 53 | `witch.png` | 16x32 | 4 x 4 facings | Optional: the Witch in her hut, only for players who have met her in the base game (story scene "The Witch remembers"). Lower priority than the rest of this batch |
| 85 | `witch-portraits.png` | 64x64 | 6: neutral, happy, sad, annoyed, sly, surprised | Optional: the Witch's dialogue portraits for the same scene (vanilla portrait sheet layout, 2 across) |
| 86 | `hollow-wolf.png` | 64x64 | stand + walk 4 x 4 facings | The boss moving (scene 5.5). Feet on the bottom row, centred |
| 87 | `hollow-wolf-attacks.png` | 64x64 | per attack, 4 facings: lunge (windup 2, strike 3, recover 2), swipe (windup 2, strike 2, recover 1), leap (crouch 2, air 2, land 2), howl (4), last leap (climb 3, hold 1, land 2) | The boss's attacks; each windup pose must read as that attack (the telegraph). **Wanted (2026-12-26):** the eyes in the yellow of row 86 (239, 208, 120) in every facing that shows them; the code lights up that colour in the dark, and these frames have dim eyes |
| 88 | `hollow-wolf-states.png` | 64x64 | stagger 2, pant (tired) 2 loop, stunned 2 loop, defeat lie-down 3 | Stagger, Act 3 rests, the stun after the Last Leap, the defeat |
| 89 | `hollow-wolf-eyes.png` | 32x16 | 4 (blink, look left, look right, glare), tintable | Eyes in the dark: the boss outside moonlight, sightings in episodes 1-5 (the code tints them red for the epilogue's other creature) |
| 90 | `hollow-wolf-spirit.png` | 64x64 | 8 | The defeat turning into a spirit and fading (scene 5.6) |
| 91 | `hollow-wolf-parts.png` | 32x32 | mane intact/broken, claws intact/broken (4) | Overlays showing the two breakable parts |
| 92 | `shadow-wolf.png` | 32x32 | walk 4 x 4 facings, bite 3 x 4 facings, fade 4 | The small adds (scenes 5.2, 5.5) |
| 93 | `telegraph-zones.png` | 16x16 | line, circle, half circle, cone edge (tintable) | Marked attack zones on the ground. Alchemy draws its own (no Baddies art) |
| 94 | `moon-shaft.png` | 48x48 | 4, loops | A shaft of moonlight in the den |
| 95 | `hollow-den.png` | tilesheet, 16x16 tiles | as needed | The Hollow Den map (about 20 x 16 tiles): cave floor, walls, roof cracks, grass nests |
| 96 | `den-crack.png` | 32x48 | 2: hidden, open | The crack behind the waterfall in Cindersap. **Needs a new version (2026-12-26):** the den moved to the brown cliff west of the river (tiles 9-10, 61-63), and the delivered art is a square of blue river rock. Wanted: a dark opening about 20 x 30 pixels, feet on the bottom row, in the forest cliff's browns, transparent all around it. The code draws a stand-in until then |
| 97 | `claw-marks.png` | 16x32 | 1 | On the tree by Linus's tent (scene 2.6) |
| 98 | `moon-phases.png` | 12x12 | 4: new, waxing, full, waning | The player's own Hollow Moon icon by the clock and in the Grimoire |
| 99 | `linus-changing.png` | 64x64 portraits (4) and 16x32 sprite | portraits: shaken, growling, scared, relieved; sprite: walk 4 x 4 facings (unsteady), sitting wrapped in a blanket (2, shaking loop), hand over mouth (1), sitting back (1), eye-flash overlay (2) | Linus while he is changing (scenes 3.4, 4.4) |
| 100 | `abigail-slingshot.png` | 16x32 | aim 2, shoot 3, trembling aim 2 x 4 facings | Abigail practising (4.5), cornered in the den (5.4) and fighting beside you (5.5) |

### Batch 6b: Cutscene direction for The Hollow Moon

Everything the directed cutscenes in [docs/story](story/00-conventions.md) use that the rows above don't cover. Each
row names the scene it is for. Character pose rows are extra frames for vanilla villagers (16x32, the game's villager
cell, feet on the bottom row): draw them to sit alongside the vanilla sprites. Full-screen cards are 320x180 (the
game shows them scaled to the screen) and leave the bottom 48 pixels quiet, because a text box may sit over them.

| # | File | Size | Frames | Used for |
| --- | --- | --- | --- | --- |
| 101 | `birds-flock.png` | 16x16 | take off 6 | Crows and birds lifting off a fence or trees (P.1, 2.3) |
| 102 | `werewolf-actor-extra.png` | 32x32 | ears up 1, dropping a bone 1 (facing right) | The bus stop reveal (P.1); same layout rules as row 59 |
| 103 | `story-bone.png` | 16x16 | 1 | What the creature drops at the bus stop (P.1) |
| 104 | `episode-cards.png` | 160x48 | 6 | Episode title cards, shown at the start of each episode. The code draws the episode name as text, so each card is the backing only (or include the name if you prefer: tell us) |
| 105 | `light-glow.png` | 32x32 | 1, tintable | A soft warm light glow for a desk lamp or a hung lantern (1.1, 1.5) |
| 106 | `pin-map.png` | 32x32 on the wall, plus one 320x180 close-up | wall: pinned, all crossed out; close-up: 1 | Abigail's sighting map: on her wall (1.1, 6.5) and the close-up pan (1.1) |
| 107 | `abigail-desk-props.png` | 16x16 | 3: book stack, snack packet, mug | Abigail's desk (1.1) |
| 108 | `abigail-notebook-pose.png` | 16x32 | holding the notebook out, facing down 1 | Giving you the notebook (1.1, 6.5) |
| 109 | `notebook-cover.png` | 320x180 | 2: Abigail's cover, the cover with a space for a second name | The notebook close-up (1.1, 6.5); names are drawn as text by the code |
| 110 | `notebook-pop.png` | 16x16 | 1 | Pops over the player when a clue goes in the notebook (1.2) |
| 111 | `fur-wisps.png` | 8x8 | 4 | Fur drifting off on the wind (1.3) |
| 112 | `fog.png` | 128x64, tiles seamlessly left to right | 4, loops | Fog over the ground at night and in the morning (1.5, 3.4, 5.2, 5.3) |
| 113 | `abigail-story-poses.png` | 16x32 | crouch 1, crouch grabbing a sleeve 1, kneel 1, each facing left, right and down | The stakeout (1.5), the lake (2.5), the tent (2.6), Linus (3.4) |
| 114 | `fireflies.png` | 4x4 | 4, loops | Fireflies at night (1.5) |
| 115 | `coop-door.png` | 16x32 | 2: bent open, broken | Marnie's coop door after the break-in (1.5 and 3 days after); sized to the coop's door on the Forest map |
| 116 | `feathers.png` | 16x16 | 6 | Feathers bursting out of the coop (1.5) |
| 117 | `werewolf-actor-carry.png` | 32x32 | crouched holding a hen 1; running holding a hen 4 x right and left | The stakeout (1.5); same layout rules as row 59 |
| 118 | `flashlight.png` | 64x32 | 1, drawn see-through | Abigail's flashlight cone sweeping the treeline (1.5) |
| 119 | `biting-stool.png` | 16x16 | 4 (still, hop) | The Wizard's stool that bites (2.2) |
| 120 | `smoke-puff.png` | 32x32 | 8, tintable | Cauldron smoke, magic smoke, the cauldron rising (2.2, 3.2, 4.3, 6.3) |
| 121 | `vision-cards.png` | 320x180 | 6 | Story vision cards in a frame that reads as "a vision": 1 grey wolves running through an old forest; 2 lanterns at the treeline and the pack crossing a mountain pass; 3 one wolf shape left behind, looking back; 4 a woman with a lantern at a waterfall, seen from behind; 5 a young wizard handing her a charm; 6 a wolf shape carrying a small figure into falling water (2.2, 3.1, 3.2, 3.4) |
| 122 | `silver-aura.png` | 32x48 | 6 | A silver shimmer running over a person (2.2), and a ring of it leaving Linus (4.4) |
| 123 | `moon-spirit.png` | 24x24 | 6 | The small moon that rises from the cauldron and flies to the clock (2.2) |
| 124 | `water-stars.png` | 8x8 | 4, loops | Stars reflected on the lake (2.5) |
| 125 | `meteor.png` | 64x16 | small 6, big 6 | Meteors over the lake (2.5) |
| 126 | `telescope.png` | 16x32 | 1 | Sam's telescope on the dock (2.5) |
| 127 | `countdown-bubbles.png` | 16x16 | 3: "3", "2", "1" | Abigail's silent countdown (2.5) |
| 128 | `sebastian-startled.png` | 16x32 | startled 1, fallen on his back 1, getting up 1 (facing down) | The lake (2.5) |
| 129 | `linus-tent-torn.png` | sized to Linus's tent on the Mountain map | 1 | Linus's tent ripped open (2.6, this player only) |
| 130 | `campfire-cold.png` | 16x16 | 1 | Linus's cold, scattered campfire (2.6) |
| 131 | `snagged-blanket.png` | 16x16 | 1 | Linus's blanket caught on a bush (2.6) |
| 132 | `wolf-charm.png` | 16x16 | 2: whole, cracked | The Wizard's twin of the seal (3.2) |
| 133 | `smoke-wolf.png` | 64x64 | 6 | The Hollow Wolf's shape forming in the Wizard's smoke (3.2) |
| 134 | `vignette.png` | 320x180 | 2: dark, dark red | Screen edges darkening for fear moments (3.4, 5.2) |
| 135 | `silver-shot-pile.png` | 16x16 | 4 (glint) | Clint's finished shot on the anvil (4.1) |
| 136 | `cauldron-splash.png` | 16x16 | 5, tintable | Something dropped into a cauldron (4.3, Witch scene) |
| 137 | `wizard-hat-askew.png` | 64x64 | 1 | A Wizard portrait with his hat knocked crooked (4.3) |
| 138 | `potion-glow.png` | 16x16 | 6, tintable | A brew or the fur glowing for a moment (4.3, 5.6, 6.3) |
| 139 | `cindersap-map.png` | 320x180 | 1 | An illustrated map of Cindersap Forest for the camera glide (4.4) |
| 140 | `map-marker.png` | 16x16 | 4, loops | The den marker on that map and in the Grimoire (4.4) |
| 141 | `tin-can.png` | 16x16 | 2: standing, knocked over | Abigail's practice cans (4.5, 5.2) |
| 142 | `abigail-sitting.png` | 16x32 | on a wall 1, on a wall with knees up 1, on the ground 1, on her bed 1 (facing down) | The promise (4.5), after the fight (5.6), the notebook (6.5) |
| 143 | `pinky-swear.png` | 320x180 | 1 | Close-up card of two hands making a pinky swear (4.5) |
| 144 | `hollow-moon-sky.png` | 64x64 | 4 (shimmer), loops | The big full Hollow Moon drawn in the sky on a player's full-moon night (5.1-5.6, 6.6) |
| 145 | `caroline-hands.png` | 16x32 | 1 (facing right) | Caroline holding the farmer's hands (5.1) |
| 146 | `waterfall-spray.png` | 64x64 | 4, loops | Spray at the waterfall and while walking through it (5.2, 5.3) |
| 147 | `drips.png` | 8x16 | 4 | Water dripping behind the waterfall (5.3) |
| 148 | `pebbles-fall.png` | 8x8 | 4 | Small stones falling when the howl shakes the cave (5.3) |
| 149 | `dust-motes.png` | 16x16 | 6, loops | Dust in the den's moonlight shafts (5.4) |
| 150 | `hollow-wolf-reveal.png` | 64x64 | 8 (facing down) | The Hollow Wolf stepping out of the dark into the light (5.4). The code draws the part still in shadow darker, so the frames show the whole body |
| 151 | `spirit-textbox.png` | 48x48 | 1 | Nine-slice frame for the Hollow Wolf's spoken lines (5.4, 5.6) |
| 152 | `boss-bar.png` | 160x16 frame, 12x12 icons | frame 1, fill 1, mood icons 3 (Calm, Enraged, Exhausted) | The boss name and health bar (5.5) |
| 153 | `moon-pool.png` | 64x64 | 4, loops | The pool of moonlight in the den's middle in act 3 (5.5, 5.6) |
| 154 | `shadow-puff.png` | 16x16 | 5 | A hit on the wolf in the dark (5.5) |
| 155 | `shout-bubble.png` | 24x24 | 1 | Nine-slice bubble for Abigail's callouts in the fight (5.5) |
| 156 | `night-sky-mountains.png` | 320x180 | 1 | The sky over the mountains when the far pack howls (5.6) |
| 157 | `distant-pack.png` | 16x8 per wolf | run 8 | Wolf silhouettes running along the ridge (5.6) |
| 158 | `spirit-motes.png` | 8x8 | 6 | Motes of light rising as the Hollow Wolf fades (5.6) |
| 159 | `abigail-hens.png` | 16x32 | 1 (facing down) | Abigail carrying a hen under each arm (5.6) |
| 160 | `sunbeams.png` | 64x128 | 2, loops | Morning sunbeams (6.2, 6.5) |
| 161 | `linus-cooking.png` | 16x32 | crouched turning a fish 2, stretching 1 | Linus at his fire (6.2) |
| 162 | `little-bird.png` | 8x8 | land 2, sit 1, hop 1 | A bird on Linus's shoulder (6.2) |
| 163 | `silver-flare.png` | 32x96 | 8 | The column of light from the Wizard's cauldron (6.3) |
| 164 | `spirit-wolf-run.png` | 32x32 | 6 x 4 facings, tintable | A see-through wolf circling the room (6.3) |
| 165 | `trapdoor.png` | 16x16 | 2: closed, open | The Wizard's cellar trapdoor (6.3) |
| 166 | `bunting.png` | 64x16, tiles left to right | 2 (sway) | Party bunting in the Saloon (6.4) |
| 167 | `saloon-banner.png` | 96x16 | 1, with a blank middle | The banner over the bar; the names are drawn as text by the code (6.4) |
| 168 | `confetti.png` | 32x32 | 6 | Confetti when you walk in (6.4) |
| 169 | `lewis-chair.png` | 16x32 | standing on a chair 1, wobbling 1 | Lewis's speech (6.4) |
| 170 | `pam-elbow.png` | 16x32 | 1 (facing left) | Pam elbowing Shane (6.4) |
| 171 | `raised-glass.png` | 8x8 | 1 | A glass held up by each villager for the toast (6.4) |
| 172 | `photo.png` | 8x8 | 1 | A photo pinned on Abigail's map (6.5) |
| 173 | `eyes-other.png` | 32x16 | 4 (blink, glare) | The other creature's eyes in the epilogue (6.6), different from row 89 |
| 174 | `witch-poses.png` | 16x32 | sniff 2, pulling a bottle from her sleeve 1 | Optional, with rows 53 and 85: the Witch scene |

### Batch 8: The secret bite (user, 2026-12-01)

Drinking the Werewolf Draught before the story ends bites the farmer; Abigail never finds out. It plays with stand-ins
(the farmer's own sprite and emotes, base-game sounds) until these exist.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 175 | `farmer-moon-gaze.png` | 16x32 overlay | 2 (head tilted up, ears hint) | The farmer staring at the moon at night (now: faces up) |
| 176 | `farmer-sniff.png` | 16x32 overlay | 2 (crouch, sniff) | The farmer sniffing the ground in the day (now: an emote) |
| 177 | `bite-mark.png` | 16x16 | 1 | A small bite mark for the inventory/Grimoire "secret" line (optional) |
| 178 | `wolfsbane-draught-cure.png` | 32x32 | 6 | A short purple shimmer when the bite is cured (optional; now: the change-back puff) |

### Batch 9: Wolf levels (docs/wolf-levels.md, 2026-12-02)

The wolf levels work with stand-ins (text on the Grimoire page, the howl ring tinted blue for Moonfang, the game's
damage numbers for healing) until these exist. All optional; the code names each file once it's drawn.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 179 | `wolf-level-badge.png` | 16x16 | 11 (levels 0-10) | A wolf head badge for the Grimoire's Wolf level page and the level-up message, getting fiercer each level |
| 180 | `wolf-perks.png` | 16x16 | 10 across | One icon per perk (Thick Fur, Keen Nose, Fleet Paws, Savage Pounce, Moon Blood, Dread Howl, Rending Claws, Blood Frenzy, Alpha Lope, Moonfang) for the page's perk list |
| 181 | `moonfang-shockwave.png` | 64x64 | 6 | Moonfang's landing: a pale blue crescent shockwave spreading 2 tiles each way (drawn at 4x over 5x5 tiles; now: the howl ring tinted blue) |
| 182 | `wolf-levelup.png` | 32x32 | 6 | A short moonlight flare over the wolf on a level up (now: none) |

### Batch 10: Stink and fart pranks (user, 2026-12-15)

Two prank brews that last all day (until the pranked villager or player goes to bed). They work with stand-ins until these
exist: the game's Trash and Cherry Bomb icons for the bottles, the sneeze puff tinted green for the stink, and the
cauldron smoke (row 120) tinted murky green-brown for the farts. Drop a file in and the code uses it.

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 183 | `prank-items-2.png` | 16x16 | 2 | Ultra Smelling (a stink brew), Super Fart Bomb (a fart bomb) |
| 184 | `stink-lines.png` | 16x16 | 4 (one rise, played twice) | Gross stink wisps that rise off a pranked villager or player all day, drawn at 4x, fading as they rise; flies welcome |
| 185 | `fart-cloud.png` | 32x32 | 6 (puff out, billow, thin) | A big fart cloud that comes out from behind a villager or player every few seconds, drawn at 4x to 6x and growing as it drifts away; also used small for the two trailing puffs. One look works for every facing (the code places it behind them and flips it at random) |

### Batch 7: More forms (Phase 7, later, may change)

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 54 | `wolfman.png` | 32x48 | stand + walk 1-4 x 4 facings | Bigger combat werewolf for the Mines |
| 55 | `wolfman-attack.png` | 48x48 | 5 across x 4 facings | Claw swipe |
| 56 | `forms-small.png` | 16x16 | stand + walk 1-4 x 4 facings, per form | Small fun forms: cat, crow, toad (one file each: `form-cat.png`, `form-crow.png`, `form-toad.png`) |

### Promotion

| # | File | Size | Frames | What it is |
| --- | --- | --- | --- | --- |
| 57 | `mod-icon.png` | 64x64 | 1 | Mod icon (Nexus, mod managers) |
| 58 | `nexus-banner.png` | 480x120 | 1 | Nexus page banner with the title |
