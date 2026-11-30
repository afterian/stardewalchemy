# Stardew Alchemy - Handoff

Date: 2026-11-30. Status: **scaffold only.** A hello-world SMAPI mod (`src/StardewAlchemy/`) that loads, logs its version and adds a `alchemy` console command; a game-independent `StardewAlchemy.Core` library; xUnit tests and CI.

## Read these, in order

1. `docs/HANDOFF.md`: this file.
2. `docs/design-plan.md`: the design, once agreed.
3. `docs/decisions.md`: confirmed decisions and open questions.

## Open items

- [x] **Concept:** briefed 2026-11-30; draft plan in `docs/design-plan.md`.
- [ ] **Plan review:** the user reviews the phases and open questions before work goes past the werewolf spike.
- [ ] **First in-game load:** on a Steam Deck (or the PC), check SMAPI lists Stardew Alchemy.

## Next steps

1. Get the user's answers on the plan; then Phase 1 (werewolf for a day).
2. Put rules that don't need the game in `StardewAlchemy.Core`, with tests.
3. Build the game side in `src/StardewAlchemy/`.
