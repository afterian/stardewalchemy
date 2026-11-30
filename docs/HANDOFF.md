# Stardew Alchemy - Handoff

Date: 2026-11-30. Status: **0.2.0: Phase 1 (werewolf for a day) and the story test (bus stop scene, Abigail's letter) built; all 5 play tests pass.** Story: `Story/StoryService.cs` (game side), `Core/Story/` (steps and the scene script); `alchemy_story status|play|reset`. Run the play tests with this checkout's code: `deploy\selftest.ps1` (needs the sibling stardewmodmaster folder).

Next: the werewolf abilities in `docs/werewolf-design.md` (lope, swipe, pounce, sniff, dig, howl, night eyes, villager reactions), waiting on the art team's sheets (art list batch 1). Then the user lets Claude write the story.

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
