import json, hashlib
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
P=Path(__file__).parent
D=json.loads((P/'compact-source.json').read_text(encoding='utf-8-sig'))
pal=[(0,0,0,0)]+[tuple(c)+(255,) for c in D['pal']]
abc='0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz'
assets=D['assets']
meta={}
rows=[]
for name,a in assets.items():
 w,h=a['size']; clips=[]
 for src in a['sources']:
  clip=Image.new('RGBA',(w,h));clip.putdata([pal[abc.index(x)] for x in src['pix']])
  assert len(src['pix'])==w*h and clip.getbbox()
  clips.append(clip)
 assert len(set(x.tobytes() for x in clips))==len(clips)
 sheet=Image.new('RGBA',(w*len(clips),h))
 for i,c in enumerate(clips): sheet.paste(c,(i*w,0))
 path=P/name;sheet.save(path)
 with Image.open(path) as im:
  assert im.mode=='RGBA' and im.size==(w*len(clips),h)
  assert set(im.getchannel('A').getdata())=={0,255}
  assert 'icc_profile' not in im.info
 meta[name]={'row':a['row'],'frame_px':[w,h],'frames':len(clips),'sheet_px':list(sheet.size),'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'sequence':a['sequence'],'source_group':a['group']}
 rows.append((name,a,clips))
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',12)
large=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',27)
back=(30,24,38,255); tile=(51,42,62,255)
heights=[max(94,4*a['size'][1]+22) for n,a,c in rows];W=1090
out=Image.new('RGBA',(W,82+sum(heights)+14),back)
d=ImageDraw.Draw(out);d.text((25,16),'Stardew Alchemy / Pranks & Moonlit Mystery',font=large,fill='#ffe0bc')
d.text((25,53),'Original witchcraft sprites  |  game-size on left, 4x on right  |  authentic pixels, no smoothing',font=font,fill='#cbbbd0')
y=82
for (name,a,clips),rh in zip(rows,heights):
 d.rounded_rectangle((12,y,W-12,y+rh-5),radius=8,fill=tile)
 d.text((25,y+10),f"{a['row']}   {name}",font=font,fill='#f5cbac')
 w,h=a['size']
 for i,c in enumerate(clips):
  out.alpha_composite(c,(25+i*(w+5),y+36)); out.alpha_composite(c.resize((w*4,h*4),Image.Resampling.NEAREST),(254+i*(w*4+8),y+7))
 y+=rh
out.convert('RGB').save(P/'Pranks-Mystery-review.png')
parts=[(n,a,c) for n,a,c in rows if n!='prank-items.png' and n!='clue-items.png']
frames=[]
for k in range(24):
 im=Image.new('RGBA',(780,226),back);dr=ImageDraw.Draw(im);dr.text((20,12),'Pranks & Mystery / animation proof',font=large,fill='#ffe0bc')
 for i,(n,a,c) in enumerate(parts):
  w,h=a['size'];x=64+118*i;dr.text((x-44,183),n.replace('.png',''),font=small,fill='#f5cbac')
  q=c[(k//(2 if n=='wolf-shrine.png' else 1))%len(c)].resize((w*3,h*3),Image.Resampling.NEAREST)
  im.alpha_composite(q,(x-w*3//2,176-h*3))
 frames.append(im.convert('RGB'))
frames[0].save(P/'Pranks-Mystery-motion.gif',save_all=True,append_images=frames[1:],duration=120,loop=0,disposal=2)
(P/'validation.json').write_text(json.dumps(meta,indent=2))
(P/'README.md').write_text("""# Rows 45-52: Pranks and werewolf mystery props
Bespoke built-in ImageGen drawings per sheet or per family, hand-selected and registered at native size. No vanilla art or motion sliced from a single pose. The extraction records and exact prompts are in compact-source.json. Validation includes dimensions, nonblank and distinct frames, binary RGBA alpha, and SHA-256. Files here are staged only.
 
Row 53: not produced. Abigail recruits the player and starts the main quest in docs/story/01-prologue-and-episode-1.md. The Witch is named separately through the Wizard; neither source confirms an original new quest giver replacing Abigail. No invented NPC.
""")
print('Validated',len(meta),'assets and',sum(a['frames'] for a in meta.values()),'frames.')
