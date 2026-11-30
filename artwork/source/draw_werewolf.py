"""Draws the werewolf player sheet and the test potion icon at native pixel size.

Run from the repo root:  python -B artwork/source/draw_werewolf.py
Needs Python 3 and Pillow. Writes:
  artwork/exports/werewolf.png         5 columns x 4 rows of 32x32 cells (sheet layout below)
  artwork/exports/moonlit-draught.png  16x16 item icon
  artwork/review/werewolf-preview.png  the sheet at 6x on a grass colour, for review

Sheet layout (must match WerewolfSheet in src/StardewAlchemy.Core/Forms/WerewolfSheet.cs):
  rows    = down (front view), right, up (back view), left
  columns = 0 standing, 1-4 walk cycle
  the feet sit on the bottom row of each cell, centred on x = 16
Each body part is drawn on its own layer, shaded and outlined, then stacked, so arms and
legs read against the body.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
CELL = 32
COLS, ROWS = 5, 4

OUT = (42, 30, 38, 255)
FUR_D = (82, 66, 64, 255)
FUR = (112, 92, 84, 255)
FUR_L = (146, 124, 106, 255)
BELLY = (178, 154, 128, 255)
EAR_IN = (164, 106, 106, 255)
EYE = (248, 208, 72, 255)
NOSE = (28, 22, 28, 255)
TEETH = (238, 232, 216, 255)
CLAW = (222, 216, 202, 255)
PANTS = (60, 76, 116, 255)
PANTS_D = (44, 54, 88, 255)
PANTS_L = (84, 102, 146, 255)

SHADE = {FUR: (FUR_L, FUR_D), BELLY: (BELLY, FUR_L), PANTS: (PANTS_L, PANTS_D)}


class Part:
    """One body part on its own transparent layer."""

    def __init__(self, base=FUR, shade=True, outline=True):
        self.im = Image.new("RGBA", (CELL, CELL))
        self.d = ImageDraw.Draw(self.im)
        self.base, self.shade, self.outline = base, shade, outline

    def ellipse(self, box, c=None):
        self.d.ellipse(box, fill=c or self.base)

    def rect(self, box, c=None):
        self.d.rectangle(box, fill=c or self.base)

    def poly(self, pts, c=None):
        self.d.polygon(pts, fill=c or self.base)

    def px(self, x, y, c):
        if 0 <= x < CELL and 0 <= y < CELL:
            self.im.putpixel((x, y), c)

    def finish(self):
        im = self.im
        if self.shade:
            src = im.copy()
            for y in range(CELL):
                for x in range(CELL):
                    p = src.getpixel((x, y))
                    if p[3] == 0 or p not in SHADE:
                        continue
                    light, dark = SHADE[p]
                    if not filled(src, x + 1, y) or not filled(src, x, y + 1):
                        im.putpixel((x, y), dark)
                    elif not filled(src, x - 1, y) or not filled(src, x, y - 1):
                        im.putpixel((x, y), light)
        if self.outline:
            src = im.copy()
            for y in range(CELL):
                for x in range(CELL):
                    if filled(src, x, y):
                        continue
                    if any(filled(src, x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                        im.putpixel((x, y), OUT)
        return im


def filled(im, x, y):
    return 0 <= x < CELL and 0 <= y < CELL and im.getpixel((x, y))[3] > 0


def stack(parts):
    frame = Image.new("RGBA", (CELL, CELL))
    for part in parts:
        frame.alpha_composite(part.finish())
    return frame


# ---------------------------------------------------------------- front (facing down)

def leg_front(x, lift):
    p = Part(PANTS)
    p.rect((x, 22, x + 3, 26 - lift))
    fur = Part(FUR)
    fur.rect((x, 26 - lift, x + 3, 29 - lift))
    paw = Part(FUR)
    paw.rect((x - 1, 29 - lift, x + 4, 30 - lift))
    for i in range(3):
        paw.px(x + i * 2 - 1 + (1 if i else 0), 30 - lift, CLAW)
    return [fur, paw, p]


def arm_front(x, drop, flip):
    a = Part(FUR)
    a.rect((x, 13, x + 2, 22 + drop))
    a.px(x + (2 if flip else 0), 13, (0, 0, 0, 0))
    hand = Part(FUR, shade=False)
    hand.rect((x, 22 + drop, x + 2, 24 + drop), FUR_D)
    for i in range(3):
        hand.px(x + i, 24 + drop + 1, CLAW)
    return [a, hand]


def head_front(back=False):
    ears = Part(FUR)
    ears.poly([(10, 8), (10, 0), (11, 0), (15, 5)])
    ears.poly([(22, 8), (22, 0), (21, 0), (17, 5)])
    if not back:
        for x, y in ((11, 2), (11, 3), (12, 4), (21, 2), (21, 3), (20, 4)):
            ears.px(x, y, EAR_IN)
    h = Part(FUR)
    h.ellipse((10, 3, 22, 12))
    if back:
        for x in range(12, 21, 2):
            h.px(x, 11, FUR_D)
        return [ears, h]
    muzzle = Part(BELLY)
    muzzle.rect((13, 8, 19, 12))
    muzzle.px(13, 12, (0, 0, 0, 0)); muzzle.px(19, 12, (0, 0, 0, 0))
    detail = Part(FUR, shade=False, outline=False)
    for x, y in ((12, 7), (13, 7), (19, 7), (20, 7)):
        detail.px(x, y, EYE)
    for x, y in ((11, 6), (12, 6), (13, 5), (21, 6), (20, 6), (19, 5)):
        detail.px(x, y, FUR_D)
    for x, y in ((15, 8), (16, 8), (17, 8), (16, 9)):
        detail.px(x, y, NOSE)
    detail.px(16, 10, FUR_D)
    for x in (15, 16, 17):
        detail.px(x, 11, OUT)
    detail.px(14, 11, TEETH); detail.px(18, 11, TEETH)
    return [ears, h, muzzle, detail]


def torso_front(back=False):
    t = Part(FUR)
    t.ellipse((9, 11, 23, 23))
    parts = [t]
    if not back:
        belly = Part(BELLY, shade=False, outline=False)
        belly.ellipse((12, 14, 20, 22))
        scruff = Part(FUR, shade=False, outline=False)
        for x in (12, 14, 16, 18, 20):
            scruff.px(x, 13, FUR_L)
            scruff.px(x - 1, 14, FUR_D)
        parts += [belly, scruff]
    else:
        spine = Part(FUR, shade=False, outline=False)
        for y in range(13, 22, 2):
            spine.px(16, y, FUR_D)
        parts.append(spine)
    return parts


def pants_front():
    p = Part(PANTS)
    p.rect((10, 20, 22, 23))
    belt = Part(PANTS, shade=False, outline=False)
    belt.rect((10, 20, 22, 20), PANTS_D)
    return [p, belt]


def tail_back(swing):
    t = Part(FUR)
    t.poly([(15, 20), (17, 20), (19 + swing, 27), (16 + swing, 28)])
    t.px(17 + swing, 27, FUR_L); t.px(18 + swing, 27, FUR_L)
    return [t]


def front_frame(col, back=False):
    # walk: 1 left foot up, 2 pass (body up 1), 3 right foot up, 4 pass
    lift_l = 2 if col == 1 else 0
    lift_r = 2 if col == 3 else 0
    swing = {0: 0, 1: 1, 2: 0, 3: -1, 4: 0}[col]
    arm_l_drop = {1: -1, 3: 1}.get(col, 0)
    arm_r_drop = -arm_l_drop
    parts = []
    if not back:
        parts += leg_front(11, lift_l) + leg_front(18, lift_r)
    else:
        parts += leg_front(11, lift_r) + leg_front(18, lift_l)
    parts += pants_front()
    parts += arm_front(7, arm_l_drop, False) + arm_front(23, arm_r_drop, True)
    parts += torso_front(back)
    if back:
        parts += tail_back(swing)
    parts += head_front(back)
    frame = stack(parts)
    if col in (2, 4):
        frame = bob(frame)
    return frame


# ---------------------------------------------------------------- side (facing right)

def leg_side(hip_x, foot_dx, lift, near):
    tone = PANTS if near else PANTS_D
    thigh = Part(tone, shade=near)
    thigh.rect((hip_x - 1, 21, hip_x + 2, 25))
    shin = Part(FUR if near else FUR_D, shade=near)
    knee = hip_x + foot_dx // 2
    shin.poly([(knee - 1, 25), (knee + 2, 25), (hip_x + foot_dx + 1, 29 - lift), (hip_x + foot_dx - 1, 29 - lift)])
    paw = Part(FUR if near else FUR_D, shade=near)
    fx = hip_x + foot_dx
    paw.rect((fx - 1, 29 - lift, fx + 3, 30 - lift))
    paw.px(fx + 3, 30 - lift, CLAW)
    return [shin, paw, thigh]


def arm_side(swing, near):
    a = Part(FUR if near else FUR_D, shade=near)
    a.poly([(16, 13), (19, 13), (18 + swing, 22), (15 + swing, 22)])
    hand = Part(FUR_D, shade=False)
    hand.rect((15 + swing, 22, 18 + swing, 23))
    hand.px(18 + swing, 24, CLAW); hand.px(16 + swing, 24, CLAW)
    return [a, hand]


def side_frame(col):
    # leg reach per walk frame: (far foot dx, near foot dx)
    reach = {0: (-1, 2), 1: (-4, 4), 2: (0, 0), 3: (4, -4), 4: (0, 0)}[col]
    lift = {2: (0, 2), 4: (2, 0)}.get(col, (0, 0))
    swing = {0: 0, 1: -2, 2: 0, 3: 2, 4: 0}[col]
    parts = []
    parts += arm_side(-swing, near=False)
    parts += leg_side(15, reach[0], lift[0], near=False)
    tail = Part(FUR)
    tail.poly([(11, 17), (8, 18), (3, 23), (5, 25), (11, 21)])
    tail.px(4, 23, FUR_L); tail.px(5, 24, FUR_L)
    parts.append(tail)
    torso = Part(FUR)
    torso.ellipse((10, 11, 22, 23))
    chest = Part(BELLY, shade=False, outline=False)
    chest.ellipse((17, 14, 21, 21))
    parts += [torso, chest]
    pants = Part(PANTS)
    pants.rect((11, 20, 20, 23))
    parts.append(pants)
    parts += leg_side(16, reach[1], lift[1], near=True)
    ear = Part(FUR)
    ear.poly([(15, 6), (16, 0), (20, 4)])
    ear.px(17, 3, EAR_IN)
    head = Part(FUR)
    head.ellipse((13, 3, 23, 12))
    snout = Part(FUR)
    snout.rect((21, 7, 27, 11))
    snout.px(27, 7, (0, 0, 0, 0))
    jaw = Part(BELLY, shade=False, outline=False)
    jaw.rect((20, 10, 26, 11))
    face = Part(FUR, shade=False, outline=False)
    face.px(20, 6, EYE); face.px(21, 6, EYE); face.px(20, 5, FUR_D); face.px(21, 5, FUR_D)
    face.px(27, 8, NOSE); face.px(26, 8, NOSE)
    face.px(23, 12, TEETH); face.px(25, 12, TEETH)
    parts += [ear, head, snout, jaw, face]
    parts += arm_side(swing, near=True)
    frame = stack(parts)
    if col in (2, 4):
        frame = bob(frame)
    return frame


def bob(frame):
    """Shift everything above the feet up one pixel (the passing pose)."""
    out = Image.new("RGBA", (CELL, CELL))
    out.alpha_composite(frame.crop((0, 1, CELL, 27)), (0, 0))
    out.alpha_composite(frame.crop((0, 26, CELL, CELL)), (0, 26))
    return out


def sheet():
    out = Image.new("RGBA", (CELL * COLS, CELL * ROWS))
    for col in range(COLS):
        frames = {
            0: front_frame(col),
            1: side_frame(col),
            2: front_frame(col, back=True),
        }
        frames[3] = frames[1].transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        for row in range(ROWS):
            out.alpha_composite(frames[row], (col * CELL, row * CELL))
    return out


def potion():
    """Moonlit Draught: a round bottle of silver-blue liquid with a cork and a moon mark."""
    im = Image.new("RGBA", (16, 16))
    d = ImageDraw.Draw(im)
    d.ellipse((3, 5, 12, 14), fill=(196, 216, 236, 255))
    d.ellipse((4, 8, 11, 14), fill=(92, 122, 196, 255))
    d.rectangle((6, 2, 9, 5), fill=(196, 216, 236, 255))
    d.rectangle((6, 1, 9, 2), fill=(150, 104, 66, 255))
    for x, y in ((6, 10), (7, 9), (7, 11), (8, 9)):
        im.putpixel((x, y), (236, 236, 200, 255))
    im.putpixel((5, 6), (255, 255, 255, 255))
    src = im.copy()
    for y in range(16):
        for x in range(16):
            if src.getpixel((x, y))[3]:
                continue
            if any(0 <= x + dx < 16 and 0 <= y + dy < 16 and src.getpixel((x + dx, y + dy))[3]
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                im.putpixel((x, y), OUT)
    return im


def crouch(frame, drop, lean):
    """Hunch a standing frame: everything above the hips sinks and leans forward; the legs stay put."""
    out = Image.new("RGBA", (CELL, CELL))
    out.alpha_composite(frame.crop((0, 21, CELL, CELL)), (0, 21))
    top = frame.crop((0, 0, CELL, 21 + drop))
    out.alpha_composite(top, (lean, drop))
    return out


def actor_sheet(walk):
    """The cutscene actor (an NPC sheet): 4 walk frames x rows down, right, up, left, then a row of poses:
    16-17 hunched over facing right (gnawing loop), 18 startled looking back left, 19 crouched facing left."""
    out = Image.new("RGBA", (CELL * 4, CELL * 5))
    for row in range(4):
        for col in range(4):
            out.alpha_composite(walk.crop(((col + 1) * CELL, row * CELL, (col + 2) * CELL, (row + 1) * CELL)), (col * CELL, row * CELL))
    right = walk.crop((0, CELL, CELL, 2 * CELL))
    left = walk.crop((0, 3 * CELL, CELL, 4 * CELL))
    out.alpha_composite(crouch(right, 4, 2), (0, 4 * CELL))
    out.alpha_composite(crouch(right, 5, 3), (CELL, 4 * CELL))
    out.alpha_composite(crouch(left, 2, -1), (2 * CELL, 4 * CELL))
    out.alpha_composite(crouch(left, 4, -2), (3 * CELL, 4 * CELL))
    return out


def save(im, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.frombytes("RGBA", im.size, im.tobytes()).save(path)


def main():
    s = sheet()
    save(s, ROOT / "artwork/exports/werewolf.png")
    save(potion(), ROOT / "artwork/exports/moonlit-draught.png")
    actor = actor_sheet(s)
    save(actor, ROOT / "artwork/exports/werewolf-actor.png")
    view = Image.new("RGBA", actor.size, (118, 164, 84, 255))
    view.alpha_composite(actor)
    save(view.resize((actor.width * 6, actor.height * 6), Image.Resampling.NEAREST), ROOT / "artwork/review/werewolf-actor-preview.png")
    preview = Image.new("RGBA", s.size, (118, 164, 84, 255))
    preview.alpha_composite(s)
    save(preview.resize((s.width * 6, s.height * 6), Image.Resampling.NEAREST), ROOT / "artwork/review/werewolf-preview.png")
    print("wrote werewolf.png", s.size, "moonlit-draught.png (16, 16), werewolf-preview.png")


if __name__ == "__main__":
    main()
