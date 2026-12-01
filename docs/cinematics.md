# Cinematics: premium cutscene shots

Decided 2026-11-30 (user): cutscenes stay the game's own events, and the big moments play through a **cinematic layer**
inside them. Shots are made for the Steam Deck and play in a fixed internal frame: at most 1280x720, framed and
centred on bigger screens instead of scaled up.

## How it works

- A **shot** (`Cinematic`) is a set of layers, particles, tiles, text and a camera on one timeline, drawn on a 320x180
  canvas. Every number (position, zoom, alpha, brightness, frame, letterbox, fade, flash, shake) is a `Track` of eased
  keys. `Evaluator.Frame(shot, time)` is pure: the same time always gives the same draw list, so the game, the offline
  player, the reel renderer and the tests all show the same picture, and skipping or scrubbing just works.
- **In an event:** `afterian.StardewAlchemy_Cinematic <id>` plays the shot; the event waits on that command, then
  carries on. The event still owns actors, dialogue boxes, questions, the skip button and its seen flag (skipping the
  event ends the shot). `Ev.Commands` lists it, so every scene in `CutsceneCatalog` and the offline cutscene preview
  accept it.
- **On its own:** `alchemy_cine <id>` in the SMAPI console (no id lists them; Escape stops it).
- **Screen size** (`CinematicWindow`): 4x at most, which is 1280x720, the Steam Deck's own picture. On the Deck it fills
  the screen with thin bars. On anything bigger than 1280x800 (1080p, 1440p, 4K) the shot stays 1280x720 in a framed
  window over the dimmed game. Smaller screens shrink it in quarter steps. Everything is clipped to the window.
- **Staged and world shots:** a staged shot draws its own stage (the den from row 95's tiles until the real map exists).
  A world shot (`WorldMode = true`, not used yet) draws over the live event and moves the game's viewport, so the real
  map and actors show. Boxes in the offline pictures are actors the game draws itself.
- **Multiplayer:** shots draw only on the screen of the player watching (split-screen safe). Nothing is synced and the
  shared world never changes. In the co-op boss fight, act-change beats must not take control away from other players
  who are still fighting.
- **Missing art:** a shot whose sheets aren't in the mod is skipped with a warning, and the event goes on.
- **Sounds:** cue names from `docs/sound-list.md`; ones the game doesn't have yet are skipped.

| File | What |
| --- | --- |
| `src/StardewAlchemy.Core/Cinematics/` | `Timeline.cs` (eases, tracks), `Cinematic.cs` (layers, camera, particles, text), `Evaluator.cs`, `CinematicWindow.cs`, `HollowCinematics.cs` (the shots) |
| `src/StardewAlchemy/Cinematics/CinematicPlayer.cs` | The event command, `alchemy_cine`, timing, cues and drawing |
| `tests/StardewAlchemy.Tests/CinematicTests.cs` | Eases, tracks, same time gives same frame, cues fire once, frames inside their sheets, light window, particles, the Deck window |
| `tools/CinematicPreview/` | Offline player pages and reels (below) |

## The shots, and where each one plays

Scenes play a shot with `HollowCinematics.Command("<id>")` in their event script. Shots marked *async* play on top
while the event goes on. Episodes 1-3 use their shots now (titles, pin map, notebook, the three visions); after the
last diary page, `Episode3.cs` plays `vision-warden` on its own (`CinematicPlayer.Play`), with the still card if its art
is missing. The title shots read the episode names from `story.episode.<n>`.

| Id | Scene and beat | Replaces in the scene script | What it does | Length |
| --- | --- | --- | --- | --- |
| `title-1` ... `title-6` | First scene of each episode (1.1, 2.2, 3.2, 4.1, 5.1, 6.1) | `Ev.EpisodeTitle(n)` | *Async overlay:* the episode card (row 104) rises and fades in with its name, then fades | 3.4 s |
| `pin-map` | 1.1 beat 4, "Every pin on that map" | `Ev.ShowCard("pin-map-closeup", 0, 3000)` | A slow pan across the pinned map close-up | 3.8 s |
| `notebook` | 1.1 beat 6 | `Ev.ShowCard("notebook-cover", 0, 2000)` | Push in on the cover, Abigail's name on its plate | 2.8 s |
| `vision-old-valley` | 2.2 beat 4 | the three `Ev.ShowCard("vision-cards", 0/1/2, 2500)` | Three cards drifting inside their still frame, cross-fades, fog and motes, one distant howl | 9.6 s |
| `vision-warden` | 3.1, after page III | the card 4 vision (3 in code) | The warden at the waterfall, slow push | 3.2 s |
| `vision-charm` | 3.2 beat 3, "I was young once. Briefly." | `Ev.ShowCard("vision-cards", 4, 2500)` | The young Wizard's charm, slow push | 3.7 s |
| `vision-carried` | 3.4 beat 3, "Like a mother wolf picks up a pup" | `Ev.ShowCard("vision-cards", 5, 2000)` | Carried into the falling water, slow push | 3.4 s |
| `cindersap-glide` | 4.4 beat 5, "Cindersap. Where the river runs under the cliffs" | (not built yet) | A glide across the illustrated map to the waterfall; the den marker pops in | 5 s |
| `pinky-swear` | 4.5 beat 5 | (not built yet) | The pinky swear close-up with a soft sparkle | 2.8 s |
| `den-reveal` | 5.4 beats 1-5, before the question | (not built yet) | Push in, pan across the hens to Abigail, tilt up to the eyes, the Hollow Wolf stepping into the light paws first, shake, spirit text | 30 s |
| `den-howl` | 5.4 beat 6, after the question | (not built yet) | The howl, white flash, red edges, falling pebbles, the name bar sliding in | 6 s |
| `far-pack` | 5.6 beat 5 | (not built yet) | One camera tilt from the den to the sky card, the pack running along the ridge | 9 s |
| `notebook-ours` | 6.5 beat 2 | (not built yet) | The cover with both names (Abigail and the player) | 2.8 s |

Still to come, once their scenes or the map exist: the bus stop reveal (P.1) and the stakeout flashlight sweep (1.5) as
world-mode shots over the real maps; the boss fight's act changes, Last Leap and killing blow (5.5, 5.6); the defeat
turning to light (5.6, row 90); the epilogue's pull back over the farm (6.6).

Lines use `t(key, english)`; they show in English until their `cine.*` keys are added to `i18n/default.json`. "@" is
the player's name.

## Previews without the game

```powershell
dotnet run --project tools/CinematicPreview
python tools/CinematicPreview/render_reel.py den-reveal
python tools/CinematicPreview/contact_sheet.py den-reveal
```

The first writes `previews/cinematics/<id>.html` (play, scrub, 0.25x-2x, jump to each beat) and fails if a shot uses a
sheet that isn't in `artwork/exports`. The second draws that shot's beat stills and a GIF into
`previews/cinematics/reels/` (convert with `ffmpeg -i x.gif -pix_fmt yuv420p x.mp4`). The third puts the beats on one
sheet. Text uses system fonts as stand-ins for the game's.

## Art for cinematics

Requests are about sizes, layers and frames only; how things look stays the art team's call.

**Rules for any cinematic piece:**

- Full-screen pieces are 320x180 (shown at 4x on the Deck). Stage art uses the game's pixels (16 per tile).
- Frames in one row, left to right, all the same size. At most 4096 px wide.
- Light pieces (shafts, glows, flares) are drawn additively: draw them on transparency, bright where the light is.
- Draw sprites fully lit; the code darkens the part in shadow (the Hollow Wolf half in the dark) and tints.
- The code moves, zooms, fades, shakes and cross-fades pictures and runs particles from one small sprite: draw the
  poses and the particle, not the travel.
- A full-screen frame-by-frame loop costs about 225 KB of memory per frame: 12 frames or fewer. Animate the part
  that moves as its own sprite instead.

| # | File | Size | Frames | For | Why |
| --- | --- | --- | --- | --- | --- |
| C1 | `vision-frame.png` | 320x180 | 1 | Every vision card (2.2, 3.1, 3.2, 3.4) | **Needed for slow zooms.** The smoky frame on its own with a transparent window, so the painting can drift inside it. Today a zoom crops the frame. |
| C2 | `vision-cards-bleed.png` | 352x198 per card | 6, one row | Same | The six paintings without the frame, with about 5% extra on every side. |
| C3 | `vision-card-<n>-layers.png` | 352x198 per layer | 2-3: back, middle, front | Cards 1, 3 and 6 first | Optional: depth layers for true parallax. |
| C4 | `den-roof-crack.png` | 320x48 | 1 | 5.6 sky tilt | The roof with the crack open to the sky, transparent in the crack, between the den and the sky card. A dark band stands in. |
| C5 | `spirit-font.png` + `.fnt` | bitmap font, about 12 px glyphs | 1 | The Hollow Wolf's words | Optional: if the spirit voice should look different from the game's dialogue font. |
| C6 | `close-up-<name>.png` | 320x180 | 1-4 | Beats the team picks | Optional: illustrated close-ups to cut to. |
| C7 | `cinematic-window.png` | 48x48 nine-slice (16 px corners) | 1 | The window on screens bigger than the Deck | The frame around the 1280x720 window, drawn at 4x. A plain grey edge stands in until it exists. |

The boss fight needs no new art for the layer: rows 86-93 hold every pose its beats use.
