# Story testing and cutscene previews

Three ways to check a story scene, from fastest to most exact. All need Stardew Mod Master's test API version 4
(Mod Master 0.2.0 or later) for the in-game parts.

| Way | Runs | Takes | Shows |
| --- | --- | --- | --- |
| Offline preview | Anywhere, no game (`dotnet`) | Seconds | Who walks where and when, lines, emotes, sounds, fades, problems; placeholder actors on the walkable grid |
| Cutscene lab | The open game (`mm_cutscene`) | Instant replay on save | The real scene, editable |
| Scene play tests and recordings | The game, launched by Mod Master (`alchemy:scene-*`, `alchemy:cutscene-*`) | Minutes | Pass or fail on the flags each scene sets, plus a flipbook to watch |

## Adding a scene

Two entries per cutscene, both small:

1. **`src/StardewAlchemy.Core/Story/Cutscenes/CutsceneCatalog.cs`**: one `Cutscene` with its id, title, location,
   event id and a script builder that gets the i18n lookup (`t => MyScene.Script(t("story.my-scene.1"), ...)`). Add
   `Answers` if it asks questions and `ExtraCommands` if it uses event commands the mod registers. The Core tests
   then check it simulates without errors, every i18n key it uses exists, and the lab file holds the whole script.
2. **`src/StardewAlchemy/Testing/StoryScenes.cs`**: one `SceneTest`. `Prepare` marks the earlier steps done (and
   calls `t.Skip` when the scene can't run today), `Trigger` does what the player does, and `Expect` is the
   `ExpectProgress` list among the mod's own keys (`{mod}` is `afterian.StardewAlchemy`). Example:
   `Expect: "+event {mod}_E1_AbigailRoom, +item (O){mod}_AbigailsNotebook, +quest {mod}_Q1_Witnesses, friendship Abigail >= +10"`.

That gives two play tests: `alchemy:scene-<id>` plays it through (answering from `Answers`) and checks `Expect`,
that it finished, and that triggering it again doesn't replay it; `alchemy:scene-<id>-skip` skips it with the game's
skip button and checks the same flags (story rule 5). Progress, date and villagers are put back afterwards, so the
non-launched ones are safe on a real save.

Non-cutscene steps (letters, item pickups, talks) are tested with Mod Master's API directly in a scenario of their own
(`Talk`, `NewDay`, `ExpectProgress`).

## Offline preview

```powershell
dotnet run --project tools/CutscenePreview
```

It writes `previews/index.html` and, per scene, `previews/<id>.html` (open it in a browser: play, scrub, 0.5x to 4x,
click a command to jump) and `previews/<id>.txt` (the cutscene lab file). It prints the length and any problems, and
exits with 1 on an error. Errors: unknown commands, actors used before they're added, no `end`, answers that match no
choice, missing i18n lines. Warnings: walking through blocked tiles, actors placed on blocked tiles.

Timing is approximate (walking at the game's default 2 pixels a tick, `speed` respected, reading pauses as Mod Master's
slow runs). `question` forks and code that runs when the event ends aren't followed; the in-game test covers them.

**Maps.** Without a map export the preview draws a plain grid with tile numbers. With `cutscenes/maps/<location>.map.json`
it draws walkable, blocked, water, warp and door tiles and checks paths. Get the exports from the game: run
`alchemy:map-export` (it exports every catalog location, plus `locations=A,B`), or `mm_export_map <Location>` in the
SMAPI console, then copy the `.map.json` files into `cutscenes/maps/`. Never commit the `.map.png` pictures: they are
the game's art (`.gitignore` blocks them).

## Cutscene lab

Each time the game starts, the mod writes every catalog scene to `Mods/StardewAlchemy/cutscenes/<id>.txt`.
`alchemy_cutscenes` in the SMAPI console rewrites them and lists the commands, such as:

```
mm_cutscene StardewAlchemy/cutscenes/bus-stop.txt
```

Edit the file and save it: the scene plays again. `mm_cutscene <file> 12 4` starts at command 12 at 4x. The files are
rewritten from the code at every start, so copy changes you keep into the scene's code.

## Keyframe review (pictures of the key moments)

`alchemy:keyframes-<id>` (only when named) plays a scene in the game and photographs its key moments, so someone
(Claude included) can look at each one against the script: blocking, light, costumes and whether the beat lands.

- **Which moments:** `src/StardewAlchemy.Core/Story/Cutscenes/Keyframes.cs`. A scene can list its own keyframes
  (`At`: `start`, `end`, `cmd:12`, or text of the command such as `emote Werewolf 16`; `Look`: what should be seen;
  `Checks`), as the bus stop does. Otherwise they come from the script: the start, every line, emote, jump and fade,
  and the end (at most 24). A scene's `SceneLook` adds checks for every moment, such as `night` for the stakeout and
  `outfit Abigail default` (her normal sprite, no seasonal outfit or hat).
- **Checks the game makes at each moment:** `night` / `day` (the game's dark-out time and the picture's
  brightness), `outfit <npc> default`, `at <actor> <x> <y>`, `facing <actor> <0-3>`, `visible` / `hidden <actor>`,
  `line <text>`, `place <location>`. Each is a check in the run's result.
- **Real conditions:** a scene with a `SceneTest` is prepared and triggered the way its play test does, so the
  stakeout plays at night. Those runs need a launched session.
- **What it writes** in `files/alchemy_keyframes-<id>/`: `k01-<name>.png`... (960 wide), `keyframes.html` (every
  picture with its beat, the line on screen, what should be seen and the check results), `review.md` (a checklist to
  fill in per picture: blocking, light, costumes, beat) and `keyframes.json`.
- **Reviewing:** read each picture next to its `review.md` entry and the scene's direction in `docs/story/`, tick the
  boxes, and write what's wrong under Notes. Keep the filled review with the run, or paste the problems into the
  scene's thread.

The offline preview lists the same key moments (click one to jump to it).

## In-game recordings and play tests

- `alchemy:cutscene-<id>` (only when named) goes to the scene's place, plays it and records
  `files/alchemy_cutscene-<id>/<id>.flipbook.html`, which you can watch on a phone. Args: `every=3` for more frames,
  `answers=2`.
- `alchemy:cutscenes-load` checks every scene in the game: the script reads, every `playSound` and music is one of
  the game's own sounds (story sounds use in-game sounds for now), every temporary actor's sprite loads, every
  villager exists.
- `alchemy:scene-<id>` and `-skip` as above. Add `record=1` to also record the played run.

From a cloud session, ask the PC with a play-test issue in afterian/stardewmodmaster (it runs while the game is closed):

```bash
gh api repos/afterian/stardewmodmaster/issues -f title="Play-test: Alchemy story" -f 'labels[]=play-test' \
  -f body='{ "only": "alchemy:scene-*,alchemy:cutscenes-load,alchemy:keyframes-bus-stop,alchemy:map-export", "minutes": 20, "pack": true }'
```
