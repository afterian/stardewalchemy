"""One picture per cinematic with every beat still and what it should show (after render_reel.py)."""
import json
import os
import sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "previews", "cinematics", "reels")
FONT = "C:/Windows/Fonts/segoeui.ttf" if os.name == "nt" else "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
for cid in sys.argv[1:]:
    with open(os.path.join(ROOT, "previews", "cinematics", cid + ".json"), encoding="utf-8") as fh:
        data = json.load(fh)
    ims = [(m, Image.open(os.path.join(OUT, f"{cid}-{m['Name']}.png")).resize((640, 360), Image.LANCZOS)) for m in data["marks"]]
    rows = (len(ims) + 1) // 2
    sheet = Image.new("RGB", (2 * 640 + 3 * 12, rows * 400 + 12), (18, 16, 24))
    d = ImageDraw.Draw(sheet)
    f = ImageFont.truetype(FONT, 15)
    for i, (m, im) in enumerate(ims):
        x, y = 12 + (i % 2) * 652, 12 + (i // 2) * 400
        sheet.paste(im, (x, y))
        d.text((x, y + 364), f"{m['t']:.1f} s  {m['Look']}", font=f, fill=(220, 214, 235))
    sheet.save(os.path.join(OUT, cid + "-beats.png"))
    print("wrote", cid + "-beats.png")
