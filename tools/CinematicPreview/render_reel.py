"""Draw a baked cinematic (previews/cinematics/<id>.json) to PNG stills and a GIF, without a browser or the game.

It draws the same frame lists as the HTML player and the game side. Text uses system fonts as stand-ins for the
game's fonts.

Usage: python tools/CinematicPreview/render_reel.py <id> [--scale 2] [--gif-fps 15] [--stills beats|all|none] [--from S --to S]
Writes previews/cinematics/reels/<id>.gif and <id>-<beat>.png.
"""
import argparse
import json
import math
import os
from PIL import Image, ImageDraw, ImageFont
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ART = os.path.join(ROOT, "artwork", "exports")
OUT = os.path.join(ROOT, "previews", "cinematics")
FONTS = "C:/Windows/Fonts/" if os.name == "nt" else "/usr/share/fonts/truetype/dejavu/"

_sheets, _tinted, _maps = {}, {}, {}


def font(name, size):
    try:
        return ImageFont.truetype(FONTS + name, size)
    except OSError:
        return ImageFont.load_default()


def sheet(name):
    if name not in _sheets:
        _sheets[name] = Image.open(os.path.join(ART, name + ".png")).convert("RGBA")
    return _sheets[name]


def tinted(name, color):
    key = (name, color)
    if key not in _tinted:
        im = sheet(name)
        if color != 0xFFFFFF:
            a = np.asarray(im).astype(np.float32)
            mul = np.array([(color >> 16 & 255) / 255, (color >> 8 & 255) / 255, (color & 255) / 255, 1], np.float32)
            im = Image.fromarray(np.clip(a * mul, 0, 255).astype(np.uint8), "RGBA")
        _tinted[key] = im
    return _tinted[key]


def composite(canvas, src, x, y, alpha, additive):
    """canvas: float32 HxWx3 array. src: RGBA image placed with its top-left at (x, y)."""
    h, w = canvas.shape[:2]
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(w, x + src.width), min(h, y + src.height)
    if x1 <= x0 or y1 <= y0:
        return
    s = np.asarray(src.crop((x0 - x, y0 - y, x1 - x, y1 - y))).astype(np.float32)
    a = s[..., 3:4] / 255 * alpha
    region = canvas[y0:y1, x0:x1]
    if additive:
        region += s[..., :3] * a
        np.minimum(region, 255, out=region)
    else:
        region *= 1 - a
        region += s[..., :3] * a


def tilemap_image(m, color):
    key = (id(m), color)
    if key not in _maps:
        src = tinted(m["Sheet"], color)
        t = m["Tile"]
        im = Image.new("RGBA", (m["Width"] * t, m["Height"] * t))
        for i, n in enumerate(m["Tiles"]):
            x, y = i % m["Width"], i // m["Width"]
            im.alpha_composite(src.crop(((n % m["Columns"]) * t, (n // m["Columns"]) * t, (n % m["Columns"] + 1) * t, (n // m["Columns"] + 1) * t)), (x * t, y * t))
        _maps[key] = im
    return _maps[key]


def nine(img, x, y, w, h, S):
    box = sheet("spirit-textbox")
    k = 16
    xs, ws = [0, k, 48 - k], [k, 48 - 2 * k, k]
    dxs, dws = [x, x + k * S, x + w - k * S], [k * S, w - 2 * k * S, k * S]
    dys, dhs = [y, y + k * S, y + h - k * S], [k * S, h - 2 * k * S, k * S]
    for a in range(3):
        for b in range(3):
            piece = box.crop((xs[a], xs[b], xs[a] + ws[a], xs[b] + ws[b])).resize((max(1, int(dws[a])), max(1, int(dhs[b]))), Image.NEAREST)
            img.alpha_composite(piece, (int(dxs[a]), int(dys[b])))


def layout(draw, full, f, max_w):
    """Wrap the FULL line, so words never jump as letters appear."""
    lines, cur = [], ""
    for word in full.split(" "):
        t = (cur + " " + word) if cur else word
        if draw.textlength(t, font=f) > max_w and cur:
            lines.append(cur)
            cur = word
        else:
            cur = t
    if cur:
        lines.append(cur)
    return lines


def reveal(draw, lines, n, f, x0, y0, lh, center, each):
    """Show the first n letters, each placed by the width of everything before it on its line."""
    left = n
    for li, line in enumerate(lines):
        w = draw.textlength(line, font=f)
        lx = x0 - w / 2 if center else x0
        for i, ch in enumerate(line):
            if left <= 0:
                return
            each(ch, lx + draw.textlength(line[:i], font=f), y0 + li * lh, li * 100 + i)
            left -= 1
        left -= 1


def draw_text(img, x, S):
    shown, style, X, Y, shake, age = x[:6]
    full = x[6] if len(x) > 6 else shown
    n = len(shown)
    d = ImageDraw.Draw(img)
    if style == "spirit":
        w, h, left, top = 280 * S, 40 * S, (X - 140) * S, Y * S
        nine(img, left, top, w, h, S)
        f = font("georgiab.ttf", int(8 * S))
        lines = layout(d, full, f, w - 24 * S)
        lh = 11 * S
        y0 = top + (h - len(lines) * lh) / 2

        def put(ch, cx, cy, i):
            j = shake * S * math.sin(age * 31 + i * 1.7)
            k = shake * S * math.cos(age * 27 + i * 2.3)
            d.text((cx + j + S * 0.5, cy + k + S * 0.5), ch, font=f, fill=(70, 40, 160, 255))
            d.text((cx + j, cy + k), ch, font=f, fill=(216, 204, 255, 255))
        reveal(d, lines, n, f, left + 12 * S, y0, lh, False, put)
        return
    if style in ("bossname", "title", "plate"):
        size = 9 if style == "title" else 6
        ink = (74, 42, 26, 255) if style == "plate" else (246, 234, 208, 255) if style == "title" else (239, 230, 255, 255)
        f = font("georgiab.ttf", int(size * S))
        lines = layout(d, full, f, 300 * S)
        lh = size * 1.2 * S
        y0 = Y * S - len(lines) * lh / 2

        def put(ch, cx, cy, i):
            if style != "plate":
                d.text((cx + S, cy + S), ch, font=f, fill=(0, 0, 0, 255))
            d.text((cx, cy), ch, font=f, fill=ink)
        reveal(d, lines, n, f, X * S, y0, lh, True, put)
        return
    f = font("segoeui.ttf", int(6 * S))
    lines = layout(d, full, f, 250 * S)
    h = (len(lines) * 8 + 8) * S
    overlay = Image.new("RGBA", img.size)
    od = ImageDraw.Draw(overlay)
    od.rectangle(((X - 132) * S, Y * S, (X + 132) * S, Y * S + h), fill=(20, 14, 28, 210), outline=(107, 90, 142, 255), width=max(1, int(S)))
    img.alpha_composite(overlay)
    reveal(d, lines, n, f, (X - 126) * S, Y * S + 3 * S, 8 * S, False, lambda ch, cx, cy, i: d.text((cx, cy), ch, font=f, fill=(242, 236, 255, 255)))


def render(data, frame, S):
    W, H = int(320 * S), int(180 * S)
    canvas = np.zeros((H, W, 3), np.float32)
    boxes = []
    for o in frame["o"]:
        kind, name, sx, sy, sw, sh, dx, dy, sc, rot, px, py, a, color, add, flip = o
        a = max(0.0, min(1.0, a))
        if kind == "box":
            boxes.append(o)
            continue
        if kind == "tiles":
            m = data["maps"][name]
            im = tilemap_image(m, color)
            size = (max(1, round(im.width * sc * S)), max(1, round(im.height * sc * S)))
            composite(canvas, im.resize(size, Image.NEAREST), round(dx * S), round(dy * S), a, False)
            continue
        src = tinted(name, color).crop((sx, sy, sx + sw, sy + sh))
        if flip:
            src = src.transpose(Image.FLIP_LEFT_RIGHT)
        size = (max(1, round(sw * sc * S)), max(1, round(sh * sc * S)))
        src = src.resize(size, Image.NEAREST)
        composite(canvas, src, round(dx * S), round(dy * S), a, bool(add))
    img = Image.fromarray(np.clip(canvas, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img)
    for o in boxes:
        _, label, _, _, sw, sh, dx, dy, sc, *_rest = o
        color = o[13]
        r = (dx * S, dy * S, (dx + sw * sc) * S, (dy + sh * sc) * S)
        d.rectangle(r, fill=(color >> 16 & 255, color >> 8 & 255, color & 255, 255), outline=(255, 211, 107, 255), width=max(1, int(S / 2)))
        d.text((r[0] + 2, r[1] - 6 * S), label, font=font("segoeui.ttf", int(4 * S)), fill=(255, 211, 107, 255))
    if frame["w"] > 0:
        img.alpha_composite(Image.new("RGBA", img.size, (255, 255, 255, int(255 * frame["w"]))))
    if frame["l"] > 0:
        lb = int(frame["l"] * S)
        d = ImageDraw.Draw(img)
        d.rectangle((0, 0, W, lb), fill=(0, 0, 0, 255))
        d.rectangle((0, H - lb, W, H), fill=(0, 0, 0, 255))
    for x in frame["x"]:
        draw_text(img, x, S)
    if frame["f"] > 0:
        img.alpha_composite(Image.new("RGBA", img.size, (0, 0, 0, int(255 * min(1, frame["f"])))))
    return img.convert("RGB")


def main():
    p = argparse.ArgumentParser()
    p.add_argument("id")
    p.add_argument("--scale", type=float, default=2)
    p.add_argument("--still-scale", type=float, default=4)
    p.add_argument("--gif-fps", type=int, default=15)
    p.add_argument("--stills", default="beats")
    p.add_argument("--no-gif", action="store_true")
    a = p.parse_args()
    with open(os.path.join(OUT, a.id + ".json"), encoding="utf-8") as fh:
        data = json.load(fh)
    reels = os.path.join(OUT, "reels")
    os.makedirs(reels, exist_ok=True)
    fps = data["fps"]
    if a.stills == "beats":
        for m in data["marks"]:
            f = data["frames"][min(len(data["frames"]) - 1, round(m["t"] * fps))]
            render(data, f, a.still_scale).save(os.path.join(reels, f"{a.id}-{m['Name']}.png"))
    if not a.no_gif:
        step = max(1, round(fps / a.gif_fps))
        frames = [render(data, f, a.scale) for f in data["frames"][::step]]
        pal = [im.quantize(colors=255, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for im in frames]
        pal[0].save(os.path.join(reels, a.id + ".gif"), save_all=True, append_images=pal[1:], duration=int(1000 * step / fps), loop=0, optimize=False)
    print("wrote", reels)


if __name__ == "__main__":
    main()
