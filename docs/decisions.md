# Decisions

Confirmed decisions log. Status and next steps are in `docs/HANDOFF.md`.

## Confirmed

- Project name: Stardew Alchemy; mod UniqueID `afterian.StardewAlchemy`, author `afterian` (2026-11-30).
- Platform: Stardew Valley 1.6+, single C# SMAPI mod (.NET 6), same layout as the other Stardew mods.
- Working root: `E:/Projects/stardewalchemy/`; GitHub repo `afterian/stardewalchemy` (public).
- Build: mod and Core target `net6.0`; tests target `net8.0`.
- Published through the mod pack loader in afterian/stardewmodmaster.
- Concept (user brief, 2026-11-30): inspired by the Minecraft mod Witchery, heavily simplified. Transformations (lead: werewolf for a day), buffs, debuffs, pranks on villagers and players, a Witch's Cauldron for potions. Unlocked by a lycanthrope mystery storyline, not friendship or dungeon levels.
- Plan draft v1 approved by the user (2026-11-30): "what you have is pretty good"; the Witchery cuts are right.
- Cauldron power (user, 2026-11-30): no separate altar. The cauldron gets power from crafted witchy pieces placed around it; stronger brews need more power, so players build up a decorated witch's room. This is the cauldron's own progression beside the storyline.
- Werewolf for Phase 1 (read from "pretty good", the recommendations): drawn sprite first (no stand-in), upright wolf-person, 32x32 cells. Faster (+2 speed), no tools or weapons, doors/chests/menus work. Human during cutscenes, festivals, riding, swimming and sitting for now.
- Art (user, 2026-11-30): the art team designs and draws the art from `docs/art-asset-list.md`; the werewolf sheet and potion Claude drew are stand-ins. Slow down: no storyline work until the user says so.
- Sheet convention: facings top to bottom down, right, up, left (same as Thaumaturge).
- Order (user brief): first prove the werewolf transformation, then the storyline framework, then the rest. Nothing past the werewolf spike until the user reviews the plan.

## Open

- Werewolf rules for Phase 1: faster, no tools, chests and menus still work? Do villagers react?
- A full moon (e.g. the 15th of each season) for the story and forced changes, or none?
- Cauldron name: "Witcher's Cauldron" (user's words) or "Witch's Cauldron"?
- Who gives the quest: the Wizard, a new character, or a townsperson with a secret?
