# Stardew Alchemy - Handoff

Date: 2026-12-02. Status: **The werewolf looks the same in the Mines and the Volcano now: the Wolfman art is switched off (`WerewolfRenderer.ShowWolfmanArt`, kept for a possible rage form), the double swipe damage underground stays. Late-game damage scaling is being designed with the user.** **0.7.1: play-testers can play through Episode 2 (the gate stops after it; old config files move on), and Mod Master's settings have a "Fight the Hollow Wolf (practice)" button in the Combat lab (Debug tools on; also `alchemy_den`) that jumps straight into the den fight without touching the story (`Story/DenPractice.cs`, play test `alchemy:den-practice`).** **The cauldron now comes after the stakeout, the Werewolf Draught is an early brew (water and fur), and drinking it before the story ends gives the secret bite (`Story/Bitten.cs`; decisions 2026-12-01).** **The den fight works and reads in the dark (the boss could only be hit once, and the den was near black; see decisions 2026-12-01). Episodes 2-6 and the Witch are photographed and polished (docs/reviews/2026-11-30-keyframes.md, last section).** **0.7.0: the whole Hollow Moon story is built, Episodes 1-6 plus the optional Witch scene, with the art team's batch 6b art (`Core/Story/Episode*Scenes.cs` scripts, `Story/Episode*.cs` triggers, `Story/HollowDen.cs` the den map from the art layout, `Story/HollowWolfFight.cs` the boss on Baddies' rules with no Baddies code). Custom event commands are in `Core/Story/Ev.cs`. Known gaps: no hens shown back at Marnie's, losing the fight wakes you outside the waterfall at once (not at 6 AM), the music and sounds use base-game stand-ins, and seed packets have no art.** 0.6.0: the story starts for real: the Strange Grey Fur in Cindersap (P.0) starts each player's Hollow Moon, the bus stop waits for it, and Episode 1 is built (Abigail's room, the three witnesses, the fur tuft, the plan, the stakeout, the Wizard letter). Story runtime: `Story/HollowStory.cs` (clues, scenes, talks, quests), `Story/Episode1.cs`, scripts in `Core/Story/Episode1Scenes.cs`; tests `alchemy:story-*`, `alchemy:scene-*`, keyframes reviewed. Episodes 2-6 next.** 0.5.0: the Grimoire guide book (`Core/Witchcraft/Grimoire.cs` pages and goals, `Witchcraft/GrimoireMenu.cs`; opens from the Grimoire item or `alchemy_grimoire`; pages open from story flags, the first change, brews made and room tiers).** 0.4.0: the Witch's Cauldron, the witch's room (12 decorations that give it power), witch crops, 12 brews (Werewolf and Wolfsbane draughts, 6 buffs, 4 pranks) are in (`Core/Witchcraft/`, `Witchcraft/`, play tests `alchemy:witch-*`; 21/21 pass). Players reach it through the story (episode 6, not built yet); `alchemy_unlock` (add `all` for every piece) gives it now.** 0.3.0: the art team's werewolf art is wired in, with the P1 werewolf abilities (lope, claw swipe, pounce, sniff, dig, howl, night eyes, surprised villagers, the change sequence, inventory portrait, buff icon); all 15 play tests pass (254 checks).** Before that, 0.2.0: Phase 1 (werewolf for a day) and the story test (bus stop scene, Abigail's letter). Story: `Story/StoryService.cs` (game side), `Core/Story/` (steps and the scene script); `alchemy_story status|play|reset`. Run the play tests with this checkout's code: `deploy\selftest.ps1` (needs the sibling stardewmodmaster folder).

Werewolf code: `Core/Forms/WerewolfSets.cs` (every sheet and clip from the art list), `FormAnimator.cs` (which clip plays, in the design's priority order), `WerewolfFrameMap.cs` (the art team's eyes/paw points); game side `Forms/WerewolfAbilities.cs`, `WolfActors.cs` (per-player state, shared in co-op through modData), `WerewolfRenderer.cs`, `WerewolfArt.cs`. Play tests `alchemy:wolf-*` in `Testing/WerewolfPlayTests.cs`; review shots in `artwork/review/werewolf-ingame/`. The delivered sheets matched the art list exactly, so no layout changes were needed; P2 swim and fidgets came for free and are in too. Not built yet: animals keeping away (P2), the Werewolf Draught item (row 36) and wolf fur (row 41) are delivered but wait for the cauldron and story.

Next: the story (docs/story), then the cauldron. The art team has started delivering the other batches into `artwork/exports/` (cauldron, Grimoire, pranks); they are not wired in yet.

Phase 1: `alchemy_wolf` / `alchemy_human` / `alchemy_potion` console commands, the Moonlit Draught test potion, werewolf drawing (Harmony prefix on `Farmer.draw`), speed buff, tools blocked (`Game1.pressUseToolButton` prefix), back to human at day end. Play tests `alchemy:wolf-transform`, `alchemy:wolf-render`, `alchemy:wolf-new-day` through Mod Master's test API (`alchemy_test` in the SMAPI console).

Art: `artwork/source/draw_werewolf.py` draws `werewolf.png` (layout in `WerewolfSheet.cs`) and `moonlit-draught.png`; preview in `artwork/review/`. Claude's stand-ins, only to prove the code: the art team draws the real art from `docs/art-asset-list.md` (user, 2026-11-30). Hold Phase 2 until the user says so.

## Read these, in order

1. `docs/HANDOFF.md`: this file.
2. `docs/design-plan.md`: the design, once agreed.
3. `docs/decisions.md`: confirmed decisions and open questions.

## Open items

- [x] **Concept:** briefed 2026-11-30; draft plan in `docs/design-plan.md`.
- [x] **Plan review:** approved 2026-11-30 (cauldron power from its surroundings added).
- [ ] **Werewolf in game:** run the play tests, then the user walks around as one on the PC and a Deck.
- [ ] **First in-game load:** on a Steam Deck (or the PC), check SMAPI lists Stardew Alchemy.

## Next steps

1. Finish Phase 1 (werewolf for a day): play tests green, user's feel check.
1. Phase 2: storyline and quest framework with a three-step test story.
2. Put rules that don't need the game in `StardewAlchemy.Core`, with tests.
3. Build the game side in `src/StardewAlchemy/`.
