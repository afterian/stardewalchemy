# Stardew Alchemy

A Stardew Valley SMAPI mod by afterian, inspired by the Minecraft mod Witchery: transformations (starting with a werewolf), potions from a Witch's Cauldron, buffs, debuffs and pranks, unlocked through a mystery storyline. Work in progress.

- [Handoff](docs/HANDOFF.md): status, decisions, next steps. **Start here.**
- [Design](https://claude.ai/artifact/KTb8iYQdr7MdkYjWpMeuyP) (living doc) and its [summary](docs/design-plan.md).
- [Story outline: The Hollow Moon](https://claude.ai/artifact/NWV6Hra7hcvAHkSCRpq2KG) (living doc, draft for review).
- [Story script: The Hollow Moon](docs/story/00-conventions.md), episode by episode, for the engineers.
- [Werewolf abilities and code](docs/werewolf-design.md).
- [Sound and music list](docs/sound-list.md).
- [Art brief and asset list](docs/art-asset-list.md): every sprite, frame and icon for the art team.
- [Decisions](docs/decisions.md): confirmed choices and open questions.

## Layout

- `src/StardewAlchemy/`: the SMAPI mod (`manifest.json`, `ModEntry.cs`, `ModConfig.cs`, `i18n/`).
- `src/StardewAlchemy.Core/`: game-independent logic, tested without the game.
- `tests/StardewAlchemy.Tests/`: xUnit tests (`dotnet test tests/StardewAlchemy.Tests`).
- `artwork/exports/`: final PNGs; each one is copied into the built mod.

## Build on the PC

Needs Stardew Valley 1.6+, SMAPI 4.5.2+ and the .NET 8 SDK (same as the other mods).

```
dotnet build src/StardewAlchemy/StardewAlchemy.csproj
```

ModBuildConfig copies the built mod into the game's `Mods` folder. Start the game through SMAPI and type `alchemy` in the SMAPI console to check it loaded.

## Steam Decks

The [Stardew Mod Master](https://github.com/afterian/stardewmodmaster) pack loader builds each new `main` commit on the PC and the Steam Decks install it the next time the game starts.
