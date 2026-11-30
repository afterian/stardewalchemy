# Cinematic art specs (R&D, 2026-11-30)

What the cinematic layer needs from the art team. These are requests about **sizes, layers and frames only**: how
things look stays the art team's call. Everything here is optional unless marked **needed**. Row numbers refer to
`docs/art-asset-list.md`.

## How the layer uses art (rules for any cinematic piece)

- **Canvas:** shots are composed on a 320x180 canvas, shown at 4x on the Steam Deck (1280x720 inside 1280x800) and
  scaled to fit elsewhere. Full-screen pieces are 320x180, as the art list already says.
- **Stage art** uses the game's pixel size (16 px per tile), same as sprites and maps.
- **Sheets:** frames in one row, left to right, all the same size (a grid is fine when the list says so). Keep a sheet
  at most 4096 px wide.
- **Light art** (shafts, glows, flares) is drawn additively (it brightens what's under it): draw it on transparency,
  bright where the light is. Row 94 (`moon-shaft.png`) already works this way.
- **Shadow:** the code can draw any part of a sprite darker (the Hollow Wolf half in the dark, row 150) or tint it. Draw
  sprites fully lit; don't paint the shadow in.
- **Motion:** the code moves, zooms, fades, shakes and cross-fades pictures, and runs particles (motes, dust, pebbles)
  from one small sprite. Draw the poses and the particles; the code does the travel.
- **Text** (spirit voice, boss name) is drawn by the code over the art team's frames (rows 151, 152).
- **Budget for frame-by-frame full-screen animation:** each 320x180 frame costs about 225 KB of memory in the game.
  Keep a full-screen animated loop to 12 frames or fewer; animate the part that moves (a separate sprite) rather
  than the whole picture.

## Requests

| # | File | Size | Frames | For | Why |
| --- | --- | --- | --- | --- | --- |
| C1 | `vision-frame.png` | 320x180 | 1 | Every vision card (2.2, 3.1, 3.2, 3.4) | **Needed for slow zooms.** The smoky frame on its own, with a transparent window, so the painting can drift and zoom inside it while the frame stays still. Today zooming a card crops its frame (see the prototype reel). |
| C2 | `vision-cards-bleed.png` | 352x198 per card | 6, one row | Same | The six paintings without the frame and with about 5% extra on every side, so a drift never shows an edge. |
| C3 | `vision-card-<n>-layers.png` | 352x198 per layer | 2 or 3: back, middle, front (transparent where empty) | Cards 1, 3 and 6 first | Optional, premium: split a painting into depth layers so the drift is true parallax (front moves faster than back). |
| C4 | `den-roof-crack.png` | 320x48 | 1 | 5.6 sky tilt | The den's roof with the crack open to the sky, transparent in the crack, sitting between the den wall and the sky card (row 156) as the camera tilts up. The prototype uses a dark placeholder band. |
| C5 | `spirit-font.png` + `.fnt` | bitmap font, glyph height about 12 px | 1 | The Hollow Wolf's words (5.4, 5.6) | Optional: a font for the spirit voice, if the team wants it to look different from the game's dialogue font. Upper case and `.,!?'` are enough. |
| C6 | `close-up-<name>.png` | 320x180 | 1-4 | Any key beat the team picks | Optional, premium: an illustrated close-up for a beat that deserves one (for example the eyes opening in 5.4). The layer can cut to it, push in on it and cut back. |

## Rows the direction uses that aren't in `artwork/exports` yet

The prototype used stand-ins for these: 139 `cindersap-map.png`, 143 `pinky-swear.png`, 144 `hollow-moon-sky.png`,
146 `waterfall-spray.png`, 148 `pebbles-fall.png`, 149 `dust-motes.png` (spirit motes stand in for the dust). Nothing
about their specs changes for the cinematic layer.

## Boss fight

The fight art (rows 86-93) is already right for the planned fight: windup poses, marked zones, states. The layer only
adds short in-fight beats (act changes, the Last Leap, the defeat), which reuse those sheets. No new fight art needed.
