# Cinematic layer (R&D prototype)

A timeline-driven cinematic layer for premium cutscenes: keyframed sprites, camera push-ins and pans, parallax,
screen shake, letterbox, fades and flashes, cross-faded illustrated panels, deterministic particles, light windows
(part of a sprite lit, the rest in shadow) and the spirit text, all on a 320x180 canvas the game scales to the screen.

It is hosted **inside the game's own events**: an event command plays a cinematic and the event waits for it, so the
event keeps owning actors, dialogue boxes, questions, skipping and its "seen" flag. Nothing here is wired into the
mod yet: it lives in `rnd/` so no file in `src/` changed.

| Folder | What |
| --- | --- |
| `Cinematics.Core/` | The timeline (`Track`, `Layer`, `Camera`, `Emitter`, `Cinematic`) and the pure `Evaluator` (time in, draw list out). No game references. `HollowCinematics.cs`: the four prototype shots. |
| `Cinematics.Game/` | `CinematicPlayer`: the event command `afterian.StardewAlchemy_Cinematic <id>`, the console command `alchemy_cine <id>`, and the SpriteBatch drawing. Compiles against the game. |
| `CinematicPreview/` | Bakes each shot to `out/<id>.html` (a player: play, scrub, speed, jump to beats) and `out/<id>.json`. |
| `render_reel.py`, `contact_sheet.py` | Draw the baked frames to `out/reels/` (stills per beat, GIF; MP4 with ffmpeg) without a browser or the game. |
| `Cinematics.Tests/` | 11 tests: eases, tracks, the same time gives the same frame, cues fire once, every sheet is delivered art and every frame is inside it, the light window, particles. |
| `art-specs.md` | What the layer asks of the art team. |

## Commands

```powershell
dotnet test rnd/cinematics/Cinematics.Tests
dotnet run --project rnd/cinematics/CinematicPreview
dotnet build rnd/cinematics/Cinematics.Game
```

Then, for pictures: `python rnd/cinematics/render_reel.py den-reveal` and `python rnd/cinematics/contact_sheet.py den-reveal`.
Open `rnd/cinematics/out/index.html` in a browser for the players (the art is read from `artwork/exports`).

## Promoting it into the mod

1. Move `Cinematics.Core/*.cs` to `src/StardewAlchemy.Core/Cinematics/` and `Cinematics.Game/CinematicPlayer.cs` to
   `src/StardewAlchemy/Cinematics/` (namespaces already match).
2. `CinematicPlayer.Register(helper, Monitor);` in `ModEntry.Entry`.
3. Move the `cine.*` lines in `HollowCinematics.cs` into `i18n/default.json`.
4. In a scene's event script, add `afterian.StardewAlchemy_Cinematic den-reveal` where the shot plays, and add that
   command to the scene's `ExtraCommands` in `CutsceneCatalog` so the offline previewer accepts it.
5. In game: `alchemy_cine den-reveal` in the SMAPI console plays a shot on its own (Escape stops it).

Staged shots draw their own backdrop (the den is built from row 95's tiles until the real map exists). World-mode shots
(`WorldMode = true`) draw over the live event and drive the game's viewport, so real actors and maps show.
