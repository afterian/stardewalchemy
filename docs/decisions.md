# Decisions

Confirmed decisions log. Status and next steps are in `docs/HANDOFF.md`.

## Confirmed

- The den, redone (user, 2026-12-26, playing episode 5 on a Deck: "The cave entrance location is in a bad spot it's off the end of a cliff ... The boss itself had 999999/99999 took no damage. The camera during that fight was off and not attached to the player. Re do this sequence and make it better"). 0.8.5:
  - **Entrance:** in the south-facing cliff west of the river, by the end of the paw trail (tiles 9-10, 61-63; you stand at 10, 64), behind a waterfall (the forest's own narrow fall drawn a second time, in the season's look). The last three trail marks moved to lead there. Walking up into the opening goes in, or the action button. Weeds and wild trees on the four tiles before it are cleared.
  - **Camera:** the den's map was built with 16-pixel tiles where the game counts 64, so the game took it for a room 5 x 4 tiles big and the view stayed in its corner. It follows the farmer now.
  - **Health:** blows did count (from 0.7), but the stand-in monster said 999999/999999 all fight (what Mod Master's health label shows), the boss bar's fill was drawn behind its frame so it looked empty, and the monster's hit box was one tile under a four-tile wolf. The monster carries the real health now, the bar fills and says the numbers, and the hit box covers the body. Mod Master's boss health dial works on it.
  - **Better to play:** the wolf stalks you between attacks, the den is brighter, marked zones are filled in and slanted charges have no gaps, the bar moves out of the item bar's way, and Abigail repeats the moonlight tip after four blows in the dark. The moonlight rule itself is unchanged: half damage in the dark, full in the light.
  - Saves that met the wolf up to 0.8.4 without beating it see the confrontation again. Play tests `alchemy:story-den-way-in`, `alchemy:story-den-health`.

- Abigail's trail (scene 5.2) is easy to follow, by day or night, with no time limit (user, 2026-12-26, playing episode 5: "was not able to follow the tracks. We need more time ... the tracks need to be easier to see and find, make them every meter not every 20m. Make it not just start at night but tracking during the day should be ok"). A glowing paw print lies on every tile from both roads into Cindersap (town and farm) to the mark to look at next; the way is worked out on the map as it stands (`Core/Story/TrailRoute.cs`, `Story/AbigailsTrail.cs`), glows over trees and the dark, and runs towards the next mark. The eight marks stay, now with a sparkle over them. The trail keeps its progress from day to day (a night's end used to take it away and send the player back to Pierre's) and shows until the Hollow Wolf is beaten. Scene 5.1 plays at any time of day from the day after the promise. Saves that lost the trail get it back on loading, from the first mark. Claude's choice: since the trail can now take days, Abigail is not seen in town between her note and the den, as Linus is while he's missing. The glow is made in code from the plain prints until the art team draws row 51's glowing variant. Play tests `alchemy:story-trail`, `alchemy:story-abigail-evening`. 0.8.4.

- No quest needs the Hollow Moon (user, 2026-12-25: "Remove the hallow moon requirement from the quests. Just make it in evening or day or whatever"): scene 5.1 (Abigail is gone) plays on any evening from 8 PM, from the day after the promise (the promise can be as late as 10 PM and she says "tomorrow night"). Pierre's door, which the game locks at closing time and on Wednesdays, opens for the player while that scene waits inside (the script asked for it; it was never built). Giving up the trail lets you try again the next evening, not three nights later. The seven-night countdown, the sleeping charm letter and Caroline's 11 PM letter are no longer sent; the Wizard's wolfsbane letter still comes from the second night. The epilogue (6.6) plays on any night from 8 PM. Quest text, notebook hints and the lines that named the full moon as the date changed to match. The Hollow Moon itself stays: the icon by the clock, the Grimoire page and the lore. Saves waiting for a full moon carry on the next evening. Play test `alchemy:story-abigail-evening`. 0.8.3.

- Silver Shot loads into the slingshot (user report, 2026-12-25): the game's slingshot only accepts a fixed list of its own ammo, plus eggs, fruit and vegetables, so the shot never fitted. A postfix on `Slingshot.canThisBeAttached` lets it in. Its damage stays the game's default of 1: its job is the stagger. Play test `alchemy:story-silver-ammo`.

- Stink and fart pranks (user, 2026-12-15: "a prank of ultra smelling, where it makes the person emit gross particles throughout the day" and "the super fart bomb ... they have big fart clouds that come out of their butt all day long"): two new prank brews, used like the others (hold it and press the action button on a villager or a friend; pranks-off players are spared). **Ultra Smelling** (water + Trash, power 5): green stink wisps rise off the target, flies buzz now and then. **Super Fart Bomb** (water + a Green Bean, power 6): a big fart cloud from behind the target every 4-7 seconds (2-4 at gold), placed behind them whichever way they face, with two small trailing puffs, a low squelch and a hop. Both last until the day ends, whatever the potency; potency makes them thicker, bigger and more often. Villagers within three tiles pull a face now and then. No friendship change; nothing shows in cutscenes. Stand-in art and sounds until rows 183-185 and `sfx_fart` exist. Like the other running pranks, each machine draws its own view (the pranker and the target see it). Play test `alchemy:witch-stink-fart`.

- Clint's silver shot at his counter (user report, 2026-12-12: "he asks you for stuff but won't take the items from you"): in his shop Clint stands behind the counter, out of talking reach, so the counter only opened the shop and the iron and quartz could not be handed in. The counter (its `Blacksmith` tile action, cursor or facing tile, or clicking Clint across it) now runs his story talk while there is something to do there: the first ask, the hand-in when you carry 2 iron bars and 3 quartz, and the pick-up the next day. Otherwise it stays the shop. General hook `HollowStory.CounterTalks`; play test `alchemy:story-clint-counter`.

- Gunther's page by walk-in scene (user, 2026-12-08, after a play tester couldn't talk to Gunther: "Make it a cut scene as you walk in. Make sure it works retro for those it failed on"): Gunther stands behind the museum counter, out of the player's reach, so the story talk never fired. Walking into the museum (open 8 AM to 6 PM) after the empty tent, without page III, plays scene 3.1b (`SA_E3_GuntherPage`): Gunther calls you over, you walk up to the counter, he hands you page III with his original line. It checks only the story flags, so saves already stuck there get it on their next visit. The plain talk stays for when he can be reached. No new art. The PC play test showed Gus behind the Saloon bar has the same problem for page II, so Gus gets the same walk-in scene (3.1c, `SA_E3_GusPage`). 0.8.1.

- Claws as tools (user, 2026-12-02, after a Deck play test: "in wolf form I can't mine rocks or chop trees"; then "Not boulders or the hard wood. Just basic stuff and copper nodes. T1"): the swipe and pounce break weeds, grass, grown trees and stumps, twigs, plain stones, copper nodes and Mines barrels through the game's own tool code (drops and XP as with the tools), at copper-tool strength at every wolf level (no scaling). Ore past copper, gem and other special nodes, boulders, large stumps and hardwood logs need real tools. Phase 1's "no tools" was a deliberate cut to keep the first werewolf small. Saplings, fruit trees, tapped trees, bushes, giant crops and placed things are left alone so a fight can't wreck the farm. Details in docs/wolf-levels.md.

- One werewolf look everywhere (user, 2026-12-02, after a Steam Deck report that the wolf changed in the caves): the Wolfman art (rows 54-55) is switched off (`WerewolfRenderer.ShowWolfmanArt`), so the werewolf draws from the same sheets in the Mines and the Volcano. The double swipe damage underground stays. `wolfman.png`, `wolfman-attack.png` and the drawing code stay in the repo, maybe for a rage form later. Damage that scales with late-game content is still to be designed.

- Grimoire and Abigail's notebook fit the screen (user report from the Steam Deck, 2026-12-02): the book is laid out from the screen size in UI pixels (window and UI zoom), leaving room above it for the chapter tabs and the close button; the left page shows as many page rows as fit (the rest scroll), and the What to do next page shrinks its writing to fit. Play test `alchemy:witch-grimoire-deck` checks it at 1280x800 at UI zoom 100% and 125%; screenshots in `artwork/review/deck-fit/`.

- Every episode open (user, 2026-12-04: "Un gate the story episodes so all are available"): `ModConfig.ReleasedEpisodes` is 6, so the whole Hollow Moon story plays. A config.json still saying 1 or 2 is moved on once (`ConfigVersion` 3). The gate code stays, so `StoryEpisodes` can still stop a test build early. A save that stopped at the empty tent gets the Episode 3 Linus quest as soon as it loads. 0.8.0.

- Episode 2 open, and a den practice fight (user, 2026-12-02): play-test builds now play to the end of Episode 2 (`ModConfig.ReleasedEpisodes` 2; a config.json still saying 1 is moved on once, `ConfigVersion` 2). A save that met the gate at the empty tent gets the Episode 3 Linus quest when the gate opens later. The den launcher is modelled on Mod Master's Combat lab "Fight the chosen boss": a "Fight the Hollow Wolf (practice)" button in Mod Master's settings (Debug tools on, Combat lab; Mod Master test API 5 `AddTool`) and the console command `alchemy_den`. It heals you and starts the fight at any point in the story with no scene, flag or reward; win, lose or walk out and you are back where you were. Host or single player only.

- Story build (2026-11-30, scripts approved by the user): the scenes follow docs/story with base-game sounds (user) and the art team's batch 6b art. Engineering choices: the boss is a tagged vanilla monster whose AI and drawing are Alchemy's (half damage outside the moonlight, poise 20 with silver shot 8, mane and claws breakable, adds); difficulty is config `BossDifficulty` (Relaxed by default). Linus missing and Linus changing are drawn only for that player (asset swaps are per machine). The Witch scene gives Owl's Eye as her "lantern brew" because no separate art or brew exists.

- Witchcraft (2026-11-30, Claude's design within the approved plan): the cauldron is 2 x 1 furniture. Fill it with a watering can or milk, add one main ingredient and up to two add-ins (Moonpetal, Mandrake Root and Honey raise potency, which is the bottle's quality star; Sap makes one more bottle), Brew, wait in game time, then Bottle into Empty Vials (crafted from Refined Quartz). Recipes are found by trying ingredients; only the Werewolf and Wolfsbane draughts must be taught (story episode 6). Power = the tier of each decoration within 7 tiles, two of a kind at most (max 48); decoration recipes open by tier after 0, 3 and 10 brews. Krobus sells the witch seeds once you have the cauldron. Pranks are used on a villager (action button) or a player (config `PranksOnMe` to opt out); no friendship change. Seed packets have no art yet (they show the plant).

- Werewolf art (2026-11-30): the art team's batch 1 sheets are wired in as delivered (no changes to the art). Tool button: tap = claw swipe, hold 0.25 s = pounce charge. Howl on H / left stick click (config `HowlKey`). The howl ring is drawn world-scaled to the 5-tile stun radius, as the art handoff asks.

- Project name: Stardew Alchemy; mod UniqueID `afterian.StardewAlchemy`, author `afterian` (2026-11-30).
- Platform: Stardew Valley 1.6+, single C# SMAPI mod (.NET 6), same layout as the other Stardew mods.
- Working root: `E:/Projects/stardewalchemy/`; GitHub repo `afterian/stardewalchemy` (public).
- Build: mod and Core target `net6.0`; tests target `net8.0`.
- Published through the mod pack loader in afterian/stardewmodmaster.
- Concept (user brief, 2026-11-30): inspired by the Minecraft mod Witchery, heavily simplified. Transformations (lead: werewolf for a day), buffs, debuffs, pranks on villagers and players, a Witch's Cauldron for potions. Unlocked by a lycanthrope mystery storyline, not friendship or dungeon levels.
- Plan draft v1 approved by the user (2026-11-30): "what you have is pretty good"; the Witchery cuts are right.
- Cauldron power (user, 2026-11-30): no separate altar. The cauldron gets power from crafted witchy pieces placed around it; stronger brews need more power, so players build up a decorated witch's room. This is the cauldron's own progression beside the storyline.
- Werewolf for Phase 1 (read from "pretty good", the recommendations): upright wolf-person, 32x32 cells (sprite: see Art below). Faster (+2 speed), no tools or weapons, doors/chests/menus work. Human during cutscenes, festivals, riding, swimming and sitting for now.
- Art (user, 2026-11-30): the art team designs and draws the art from `docs/art-asset-list.md`; the werewolf sheet and potion Claude drew are stand-ins. Slow down: no storyline work until the user says so.
- Story test (user, 2026-11-30): the first time you walk from the farm to the bus stop, the game takes control; a werewolf hunched over on the path sees you and runs off right. Next morning, a letter from Abigail: "I know you saw it too. Come see me." Stand-in werewolf art is fine for this test. Built in 0.2.0; "go see Abigail" is not built yet.
- Art team owns the look (user, 2026-11-30): Claude designs the code and abilities and asks for assets in the art list (sizes, frames, facings, timing, purpose), no visual direction, and draws nothing new. Werewolf abilities: `docs/werewolf-design.md`.
- Werewolf (user, 2026-11-30): lope is automatic after a few steps in one direction; villagers are surprised and can't be talked to, gifted or shown items while you're a werewolf, without breaking quests, festivals or story events; hats stay off.
- Guide book (user, 2026-11-30): yes, like Thaumaturge's Almanac. Working name "the Grimoire"; entries open from story progress and discoveries, no research currency. Art rows 78-84.
- Story is per player and calendar-free (user, 2026-11-30): it starts when a player picks up the Strange Grey Fur in Cindersap Forest, any day, any season; each co-op player has their own story and their own Hollow Moon (14-day cycle from their own start; the climax countdown is 7 nights); story changes to Linus, the hens and the den are per player, never the shared world.
- The Witch (user, 2026-11-30): not in the main line and never mentioned before the player meets her in vanilla; the Wizard carries the lore, brewing and the lesson. One optional scene, "The Witch remembers", plays once the player has met her, during or after the story.
- Sheet convention: facings top to bottom down, right, up, left (same as Thaumaturge).
- Order (user brief): first prove the werewolf transformation, then the storyline framework, then the rest. Nothing past the werewolf spike until the user reviews the plan.

## Open

- Werewolf rules for Phase 1: faster, no tools, chests and menus still work? Do villagers react?
- A full moon (e.g. the 15th of each season) for the story and forced changes, or none?
- Cauldron name: "Witcher's Cauldron" (user's words) or "Witch's Cauldron"?
- Who gives the quest: the Wizard, a new character, or a townsperson with a secret?

## 2026-11-30: first test slice, extra forms

- **Release gate:** `StoryEpisodes` in config.json (default 1 for the first test slice). Scenes, letters, quests and
  clues from a later episode wait (the episode comes from the id's tag, `E4_`, `Q2_` and so on). The first time the
  story reaches the gate, a note says the next episode comes later, and the Wizard sends the cauldron, the Grimoire and
  five of each witch seed, so testers can brew and plant. Mod Master's play tests run with the gate open.
- **Wolfman:** (art switched off 2026-12-02, see above) not a separate form. The werewolf stands up as the Wolfman in the Mines and the Volcano (rows 54-55),
  and its swipe does twice the damage there.
- **Small forms:** cat, crow and toad (row 56), one tonic each, a few hours long. The tool button is the form's trick:
  the cat's meow (villagers melt, a little friendship once a day), the crow's caw (up to three shiny things a day) and
  the toad's hop (quicker in the rain). The tonics show their animal until bottle art exists.
- **Boss fight:** the clock stops in the den, and the boss publishes its state in the shared boss-fight keys so fight
  bots can read it. The Dodger bot no longer takes telegraphed hits but deals too little damage to win in 5 minutes.
  That's to tune before Episode 5 opens.

## 2026-12-01: the den fight, fixed and readable

- **Boss could only be hit once:** the den skips the game's own monster update (our controller moves the boss), and
  that update is what counts down the short invincibility after a hit. The boss and the shadow wolves now count it
  down themselves. Mod Master's fight bot also never swung a sword: `Game1.pressUseToolButton` only swings a melee
  weapon on a real click, so the den test swings the way a click does. The Dodger bot now wins act 2 to the end in
  about 25 s with the Galaxy Sword, with no telegraphed hits (the bot fix belongs in Mod Master's `FightBot`).
- **Light (user, 2026-12-01: "extremely dark, you can't see anything"):** moody but readable. The den's darkness is
  `150 145 85` (was `230 230 180`, near black), with a soft glow on the farmer, the wolf and each marked zone while it
  holds. Outside the moonlight the wolf is a dark blue shape with glowing eyes, not only eyes; in the moonlight it is
  fully lit and takes full damage. Before and after: `artwork/review/den-fight-light-before-after.png`.

## 2026-12-01: Episode 1 play-test fixes (user)

- **Abigail's room starts the same day** her letter is read (user: "that's what I would do"), 9 AM to 9 PM in
  Pierre's shop, whether or not her schedule has her home (the scene brings her to her room). The letter says to come
  to her room at the back of the shop in the daytime, and talking to her anywhere before the scene says the same.
- **Abigail's notebook opens the book:** hold it and press the action button (right-click, A); it opens at the
  Mystery chapter. Before this it did nothing.
- **What to do next (user: "I got kind of lost"):** the notebook and the Grimoire open on the Mystery chapter with a
  "What to do next" page on the right: who, where and when for the next step, listing only the witnesses or diary
  pages still to do, through all six episodes, and "coming in a later update" at the release gate (`Core/Story/StoryNext.cs`).
- **The fence clue:** back to Abigail with the three witnesses but no fur tuft, she says to look along the fence by
  Marnie's coop, and the quest's objective says the same. The 6.5 notebook scene no longer waits for Abigail to be home.

## 2026-12-01: the early draught and the secret bite (user)

- **The cauldron comes the morning after the stakeout** (end of Episode 1), with the Grimoire and a few witch seeds,
  for every player, not only at the release gate. The Wizard's note hints: water and a little fur make a strong brew.
- **The Werewolf Draught is the first brew:** water plus any fur (the strange grey fur, the tuft from Marnie's fence,
  wolf fur or the Hollow Wolf's fur), no cauldron power, 2 hours.
- **The secret bite:** drinking it before the story ends bites the farmer (flag `Bitten`, never held by the gate).
  Abigail is never told and never finds out. A bitten farmer now and then stares at the moon (night) or sniffs the
  ground (day), at most once a day, and eight scenes end with a private thought (the stakeout, the Wizard's lore, the
  lake, Linus's return, the Wizard brewing, the promise, the victory, the notebook). The notebook keeps a secret line
  under "What to do next".
- **The cure is the Wolfsbane Draught,** learned by watching the Wizard brew it in Episode 4 (no longer handed out
  with the early cauldron). Drinking one cures the bite. New art rows 175-178 (stand-ins until then).

## 2026-12-02: wolf levels (user)

- **The werewolf levels up** (user chose a wolf XP and level system, approved the table: "Yah"): levels 0-10 from
  combat XP (full as a wolf, half as a human) and farming XP (a quarter, at most 75 wolf XP a day). Each level raises
  claw damage and unlocks one perk; level 10 hits like the Galaxy Sword above ground and the Infinity Blade underground.
  Full table and balance notes: `docs/wolf-levels.md`.
- **Existing saves** start from the farmer's XP (half combat, a quarter farming), at most level 5.
- **The underground bonus fades** from x2 at level 0 to x1.25 at level 10 (a flat x2 would pass every weapon). Rings
  and buffs now boost the claws like a sword. The farming cap was 150 in the first table shared, cut to 75 after the
  pacing test showed farming alone maxing the wolf in about two months.
- **Wolf form sheds fur** (user: "occasionally drop a fur so you can keep making the" potions): already 4% each 10 game
  minutes (about 4-5 a full wolf day); now with a rustle so it's noticed, and a play test.
- The Wolfman rage form stays off; it may become a high-level unlock later (ask first).

## 2026-12-02: brewing the Werewolf Draught on the Steam Deck (play test)

- The user could not make the Werewolf Draught on the Deck. Three causes, all fixed:
  - **Controller:** the cauldron menu's slot and button ids clashed with the backpack's (0-35), so the stick jumped
    to the wrong places and could not go up from the backpack to Brew. They now use 9001+ and the stick moves
    slots -> buttons -> backpack and back.
  - **Water:** the only way in was holding the watering can and pressing the action button on the pot. Now the
    Base slot in the menu (or picking the watering can in the backpack there) pours water from the can, no holding.
  - **Vials:** bottling needs Empty Vials (Refined Quartz), which an early farm rarely has. The cauldron now comes
    with 6 Empty Vials, once; saves that already have the cauldron get them the next morning (`F_StarterVials`).
- The Grimoire's Werewolf Draught page, the Brewing page, the cauldron arrival note and the menu hints spell out the
  steps. "Water" is the watering can (with water in it), never an item.

## 2026-12-11: the paw prints lead to the pond's pier (user)

- Episode 2's five Tracks-by-moonlight prints (scene 2.3) moved from the forest's west edge to the pond: along its north
  bank, (26,15), (30,16), (33,17), then out onto the wooden pier, (34,21) and (34,25) at its end over the water (the
  user asked for "the bridge by the lake"; the pond has no bridge, only this pier). The eyes and birds after the 5th
  print show on the far bank (50,23). Lines say pond, not river.
- Play test notes: the first print at night reads as a faint smudge, partly under a grass tuft; making it glow is for the
  art team (row 51 glow variant). `story-tracks` now clicks through a 9 PM dialogue that blocked its warps.
