# Stardew Alchemy - Design plan

Draft v1, 2026-11-30, **approved by the user** (with the cauldron power idea added). Living doc: https://claude.ai/artifact/KTb8iYQdr7MdkYjWpMeuyP (this file is its summary).

Stardew Alchemy is a small, Stardew-sized take on the Minecraft mod Witchery: transformations first, then buffs, debuffs and pranks, brewed in a Witch's Cauldron and unlocked by a werewolf mystery storyline (not by friendship or mine depth). Our own names, art and text; never copy Witchery's.

## Phases

1. **Werewolf for a day (spike).** Test potion or `alchemy_wolf` turns you into a werewolf; you wake up human. Harmony patch on farmer drawing swaps in a werewolf sheet (4 directions, stand + 4 walk frames); form saved in the player's `modData` (co-op sees it); faster, no tools or weapons; ends at day end or `alchemy_human`. Tests: Core rules; play tests `alchemy:wolf-transform`, `alchemy:wolf-render` (Mod Master render API), `alchemy:wolf-new-day` (test API new day).
2. **Storyline and quest framework.** A story = steps, each with a clue (letter, diary page, cutscene, villager line), a condition (bring/ship an item, be at a place at a time, talk to a villager, answer a riddle, find a buried item) and a reward (next clue, item, recipe, unlock). Uses mail, events, the quest log and mail flags. Rules in Core. Test story (user's choice, built 0.2.0): bus stop werewolf cutscene the first time you walk from the farm to the bus stop, then Abigail's letter next morning. Play tests `alchemy:story-data`, `alchemy:story-intro`; `alchemy_story status|play|reset`.
3. **Witch's Cauldron and first potions** (Werewolf Draught, Wolfsbane). Must feel different from Stardew Thaumaturge's cauldron. **Cauldron power:** crafted witchy pieces placed around it (candles, herb racks, skulls, crystal balls, cobwebs) raise its power; stronger brews need more, so the player builds a decorated witch's room.
4. **Buffs and debuffs** (about six, using the game's buff system).
5. **Pranks** on villagers and other players (toad shower, squeaky voice, sneezing fit, hat swap, and the all-day Ultra Smelling and Super Fart Bomb); players can opt out.
6. **The lycanthrope storyline** (outline draft 2026-11-30: "The Hollow Moon", https://claude.ai/artifact/NWV6Hra7hcvAHkSCRpq2KG; prologue built, 6 episodes, Hollow Wolf boss, fur unlocks the Werewolf Draught) on the Phase 2 framework; unlocks the cauldron, the Draught, stronger forms.
7. **More forms:** Wolfman combat form for the Mines, maybe small fun forms.

**The Grimoire (guide book, user 2026-11-30):** like Stardew Thaumaturge's Almanac (`AlmanacMenu`, `Core/Almanac.cs`): chapter tabs, entries that open as you go, per-player goals, live recipes. No research currency: entries open from story progress and discoveries. Arrives with the story (giver decided with the story); `alchemy_grimoire` gives it for testing. Chapters: 1 The Mystery (clues, riddles), 2 The Werewolf (abilities, controls; opens on first change), 3 The Witch's Cauldron (brewing, known recipes), 4 The Witch's Room (decorations, cauldron power), 5 Brews, 6 Pranks, 7 Other Forms. Art: rows 78-84.

Left out for now: vampires, a separate altar (its power idea moved to the cauldron), chalk circles, the spirit world, thrown or gas brews.

## Open questions

See `docs/decisions.md`.
