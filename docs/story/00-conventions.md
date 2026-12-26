# The Hollow Moon - script conventions (engineer handoff)

Written 2026-11-30. The story outline is the [living doc](https://claude.ai/artifact/NWV6Hra7hcvAHkSCRpq2KG); these files are the
detailed script engineers build from, one file per episode. Every scene lists its trigger, cast, beats, full dialogue,
choices, flags, rewards and the play test that proves it.

| File | Episode |
| --- | --- |
| [01-prologue-and-episode-1.md](01-prologue-and-episode-1.md) | Prologue: Eyes at the Bus Stop (built) and Episode 1: Something in the Dark |
| [02-episode-2.md](02-episode-2.md) | Tracks in the Forest |
| [03-episode-3.md](03-episode-3.md) | The Warden's Pages |
| [04-episode-4.md](04-episode-4.md) | Silver and Wolfsbane |
| [05-episode-5.md](05-episode-5.md) | The Hollow Moon (climax and boss) |
| [06-episode-6.md](06-episode-6.md) | Fur and Moonlight (ending) |

## Decisions this script assumes

The outline's open questions were not all answered, so the script picks these. Each is one setting or one data value to change.

| Question | Script's choice |
| --- | --- |
| Ending tone | The Hollow Wolf is a spirit. Beating it frees it; nobody dies. |
| Full moon | **No calendar dates.** Each player has their own "Hollow Moon", counted from their own story (see below). |
| Length | About 3 to 4 in-game weeks if played steadily, in any season or year. No step has a deadline except the Episode 3-5 countdown (7 nights), which never ends the story. |
| When it starts | **When the player finds and picks up the Strange Grey Fur in Cindersap Forest** (scene P.0). Any day, any season, any year. Nothing starts before that. |
| The Witch | **Not in the main line.** The Wizard carries the lore, the brewing and the lesson. The Witch has one optional scene that plays only once the player has met her in the base game, early or late (Episode 6). The story never mentions her before then. |
| Linus | Goes missing for a few days and comes back bitten. Always undone cleanly. |
| Romance | Friendship moments with Abigail (hearts gained in choices), no new romance events. |
| Boss | Built inside Stardew Alchemy, following Stardew Baddies' world-boss rules. No dependency on Baddies. |

## Ids and flags

- Every id starts with `afterian.StardewAlchemy_`; below it is written as `SA_` for short. Engineers expand it.
- **Events** (cutscenes) are `SA_E<episode>_<name>`, for example `SA_E1_AbigailRoom`. "Seen" = the game's `eventsSeen`.
- **Letters** are `SA_L<episode>_<name>`. "Received" = `mailReceived`.
- **Progress flags** that aren't an event or a letter are mail flags `SA_F<episode>_<name>` (set with the game's
  `mailReceived` flag mechanism, never shown as mail). They are per player and saved.
- **Quests** are `SA_Q<episode>_<name>` in `Data/Quests` (type Basic unless noted), shown in the quest log.
- **Items** are `(O)SA_<Name>`.
- Each scene's **Done when** is the flag that the story tracker (`StoryLine` in Core) reads. Steps are strictly ordered:
  a later flag set early (by a command) never skips a step.

## Conventions in the dialogue

- `@` is the player's name. `$h` happy, `$s` sad, `$u` unique, `$a` angry, `$l` love portraits, as in vanilla dialogue.
- `#$b#` splits a dialogue box. `[?]` marks a question with choices; choices list their result.
- Stage directions are in italics. Cutscene commands are described in plain words; engineers turn them into event
  commands. Tiles are given where they matter and must be checked with the `alchemy:map-*` probe (like the bus stop one).
- All lines go in `i18n/default.json` under `story.<scene id>.<n>`, never hard-coded.

## Rules every scene follows

1. **Never block the base game.** Story events never start during festivals, on the player's wedding day, during
   another event, in the first 10 minutes after a vanilla heart event, or when the player is in werewolf form (they show
   the human, see [werewolf-design.md](../werewolf-design.md)) unless the scene says otherwise.
2. **Missed time windows wait.** If a scene needs night and you never go out at night, it just waits. Abigail or a letter
   nudges you after 3 days.
3. **Co-op: every player has their own story.** Each player starts by picking up their own fur, sees their own scenes,
   has their own Hollow Moon and can be at a different episode from everyone else. Nothing in the story changes the shared
   world for other players:
   - **Linus missing** (episodes 2-3) is hidden **only for that player**: he isn't drawn for them and they can't talk to him,
     while other players still see him as normal.
   - **Marnie's stolen hens** are cutscene actors, never the real animals on anyone's farm or at the ranch.
   - **The den entrance** shows and opens only for players who have reached scene 5.3. The fight is that player's own
     (other players can join it, see 5.5).
   - **Story items and clue sparkles** are per player: each player sees and picks up their own copy.
   - Villagers' story lines follow the player they are talking to.
4. **Undo:** `alchemy_story reset` clears every `SA_` flag, quest, item and world change; `alchemy_story goto <scene>`
   sets everything before that scene. Every world change (Linus, the den, Marnie's animals) is driven by flags each day,
   so removing the mod or resetting puts the world back on the next day start.
5. **Skipping a cutscene** still sets its flags and gives its rewards (done in code when the event ends, not by event commands).
6. **Every scene has a play test** through Mod Master's test API (launched sessions only for ones that pass days).

## The Hollow Moon (per player, no calendar)

Stardew has no moon, and the story must not depend on the date. So the moon the story uses is the **Hollow Moon**: a
moon only people touched by the Hollow Wolf's fur can see (the Wizard explains it in scene 2.2). Each player's Hollow
Moon is their own.

- **It starts** when the player picks up the Strange Grey Fur (scene P.0). From then the player's moon cycle is
  14 days long and counted from that day, so two players who started on different days see different moons.
- **Changed 2026-12-25 (user): no quest needs the Hollow Moon. Scenes that named the full moon play on any evening; the moon is lore, the icon and the Grimoire page only. This overrides the countdowns below and in episodes 3-6.**
- **The story never waits for a cycle.** Where a scene needs "the full moon", the story sets that player's next full
  Hollow Moon a fixed number of nights ahead: scene 3.4 sets it **7 nights** after Linus returns (the countdown). After the
  fight, the cycle carries on every 14 days from the fight night (used by the epilogue and later werewolf flavour).
- **Full Hollow Moon night:** 8 PM to 2 AM on that player's full-moon day. Waxing: the 3 days before. Waning: the 3 days after.
- **The moon icon** by the clock (art list row 98) shows the player's own phase once they have the moon (scene 2.2). The
  Grimoire shows "Next Hollow Moon: in N nights".
- **Code:** `HollowMoon` (Core): given the start day and any countdown override, the phase and days left for any day
  (`Game1.Date.TotalDays`), so it never depends on season, year or weekday. Stored per player in `modData`
  (`SA_MoonStart`, `SA_MoonFull`). Tests: start in every season and in year 3, rollovers, two players on different cycles.
- **Weekday and calendar rules that remain** are only the vanilla ones a scene runs into (Pierre's is locked on
  Wednesdays, festivals block scenes); they make a scene wait a day, never miss it.

## New items in the story

| Id | Name | From | Use |
| --- | --- | --- | --- |
| `SA_StrangeFur` | Strange Grey Fur | Prologue, scene P.0 | The item that starts the story for that player |
| `SA_AbigailsNotebook` | Abigail's Notebook | Episode 1, scene 1 | Opens the Grimoire (it is the guide book) |
| `SA_GreyFurTuft` | Grey Fur Tuft | Episode 1, scene 3 | Clue, kept in the Grimoire |
| `SA_HunterPage1-3` | Torn Diary Page (I, II, III) | Episode 3, scene 1 | Clues; reading all three points to the Wizard |
| `SA_Wolfsbane` | Wolfsbane | Episode 4, scene 2 | Ingredient |
| `SA_WolfsbaneDraught` | Wolfsbane Draught | Episode 4, scene 3 | Given to Linus; later brewable |
| `SA_SilverShot` | Silver Shot | Episode 4, scene 1 | Slingshot ammo; staggers the Hollow Wolf |
| `SA_AbigailsNote` | Abigail's Note | Episode 5, scene 1 | Clue |
| `SA_HollowWolfFur` | Hollow Wolf Fur | Episode 5, boss | Key item for the Werewolf Draught |
| `SA_WerewolfDraught` | Werewolf Draught | Episode 6 | The real werewolf potion (replaces the test potion) |
