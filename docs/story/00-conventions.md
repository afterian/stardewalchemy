# The Hollow Moon - script conventions (engineer handoff)

Written 2026-11-30. The story outline is the [living doc](https://claude.ai/artifact/NWV6Hra7hcvAHkSCRpq2KG); these files are the
detailed script engineers build from, one file per episode. Every scene lists its trigger, cast, beats, full dialogue,
choices, flags, rewards and the play test that proves it.

| File | Episode |
| --- | --- |
| [01-prologue-and-episode-1.md](01-prologue-and-episode-1.md) | Prologue: Eyes at the Bus Stop (built) and Episode 1: Something in the Dark |
| [02-episode-2.md](02-episode-2.md) | Tracks in the Forest |
| [03-episode-3.md](03-episode-3.md) | The Witch of the Swamp |
| [04-episode-4.md](04-episode-4.md) | Silver and Wolfsbane |
| [05-episode-5.md](05-episode-5.md) | The Full Moon (climax and boss) |
| [06-episode-6.md](06-episode-6.md) | Fur and Moonlight (ending) |

## Decisions this script assumes

The outline's open questions were not all answered, so the script picks these. Each is one setting or one data value to change.

| Question | Script's choice |
| --- | --- |
| Ending tone | The Hollow Wolf is a spirit. Beating it frees it; nobody dies. |
| Full moon | Twice a season: the night of the **14th** and the **28th**, 8 PM to 2 AM. |
| Length | About one season if played steadily. No step has a deadline except the Episode 3-5 countdown, which always gives at least 5 days. |
| When it starts | The prologue needs Spring 3, Year 1 or later (so it never collides with the first days' events). |
| The Witch | Becomes a character you can talk to in her hut, reached through the Wizard. |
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
3. **Co-op:** story progress is per player. Each player sees their own scenes. Shared world changes (Linus missing,
   Marnie's animals, the Hollow Den open) follow the **host's** progress; a farmhand's story still runs, with lines that
   say "Did you hear? Linus is gone" where the host has already reached that point.
4. **Undo:** `alchemy_story reset` clears every `SA_` flag, quest, item and world change; `alchemy_story goto <scene>`
   sets everything before that scene. Every world change (Linus, the den, Marnie's animals) is driven by flags each day,
   so removing the mod or resetting puts the world back on the next day start.
5. **Skipping a cutscene** still sets its flags and gives its rewards (done in code when the event ends, not by event commands).
6. **Every scene has a play test** through Mod Master's test API (launched sessions only for ones that pass days).

## Moon calendar (new system)

- Full moon: the night of the 14th and the 28th of every season, 8 PM to 2 AM. Waxing: the 3 days before. Waning: the 3 days after.
- A small moon icon by the clock shows the phase (art list, story rows). The Grimoire shows the calendar from Episode 2.
- `MoonCalendar` (Core): phase for any date, days until the next full moon, tests for season and year rollover.
- The Episode 3-5 countdown targets the next full moon at least 5 days away.

## New items in the story

| Id | Name | From | Use |
| --- | --- | --- | --- |
| `SA_AbigailsNotebook` | Abigail's Notebook | Episode 1, scene 1 | Opens the Grimoire (it is the guide book) |
| `SA_GreyFurTuft` | Grey Fur Tuft | Episode 1, scene 3 | Clue, kept in the Grimoire |
| `SA_HunterPage1-3` | Torn Diary Page (I, II, III) | Episode 3, scene 1 | Clues; reading all three points to the swamp |
| `SA_Wolfsbane` | Wolfsbane | Episode 4, scene 2 | Ingredient |
| `SA_WolfsbaneDraught` | Wolfsbane Draught | Episode 4, scene 3 | Given to Linus; later brewable |
| `SA_SilverShot` | Silver Shot | Episode 4, scene 1 | Slingshot ammo; staggers the Hollow Wolf |
| `SA_AbigailsNote` | Abigail's Note | Episode 5, scene 1 | Clue |
| `SA_HollowWolfFur` | Hollow Wolf Fur | Episode 5, boss | Key item for the Werewolf Draught |
| `SA_WerewolfDraught` | Werewolf Draught | Episode 6 | The real werewolf potion (replaces the test potion) |
