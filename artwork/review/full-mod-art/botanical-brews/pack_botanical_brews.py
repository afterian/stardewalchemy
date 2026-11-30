from pathlib import Path
from PIL import Image,ImageDraw
import base64,json,sys
d=Path(__file__).parent
outputs = {
 "ing": ['empty-vial','wolfsbane-brew','wolfsbane','mandrake-root','moonpetal'],
 "brews": ['brews-buffs'],
 "buff": ['buff-icons']
}
names=['ing','brews','buff','wolfsbane','mandrake','moonpetal']
rows={}
for kind in names:
 if not (d/'source'/f'{kind}.json').exists(): continue
 data=json.loads((d/'source'/f'{kind}.json').read_text(encoding='utf-8-sig'))
 cells=[]
 for cd in data['cells']:
  w,h,p,raw=cd
  palette=[x.to_bytes(4,'big') for x in p]
  sprite=Image.frombytes('RGBA',(w,h),b''.join(palette[i] for i in base64.b64decode(raw)))
  cells.append(sprite)
 assert len(cells)==(5 if kind=='ing' else 6 if kind in ('brews','buff') else 7)
 cw,ch=cells[0].size
 assert all(c.getbbox() and c.size==(cw,ch) and c.getchannel('A').getextrema()==(0,255) for c in cells)
 rows[kind]=cells
 sheet=Image.new('RGBA',(cw*len(cells),ch))
 for i,c in enumerate(cells): sheet.alpha_composite(c,(cw*i,0))
 sheet.save(d/'source'/f'{kind}-registered-proof.png')
 if kind=='ing':
  for name,im in zip(outputs[kind],cells): im.save(d/f'{name}.png')
 if kind in ('brews','buff'):
  sheet.save(d/f'{outputs[kind][0]}.png')
if all(n in rows for n in names[3:]):
 sheet=Image.new('RGBA',(112,96))
 for y,n in enumerate(names[3:]):
  for x,frame in enumerate(rows[n]): sheet.alpha_composite(frame,(16*x,32*y))
 sheet.save(d/'crops-witch.png')
if rows:
 evidence=Image.new('RGBA',(962,1068),(34,26,40,255))
 p=ImageDraw.Draw(evidence)
 p.text((24,21),'STARDEW ALCHEMY  /  BOTANICALS & BREWING',fill='#f2c98d')
 p.text((24,42),'Registered game sprites • reference scale 1x and proof scale 4x',fill='#e2ccb6')
 for k,kind in enumerate(names):
  if kind not in rows: continue
  a=rows[kind]
  y=81+158*k
  p.rounded_rectangle((20,y,943,y+148),radius=9,fill=('#614850' if k%2==0 else '#473f50'))
  p.text((32,y+9),{'ing':'Gathered items','brews':'Functional brews','buff':'Buff bar','wolfsbane':'Wolfsbane growth','mandrake':'Mandrake growth','moonpetal':'Moonpetal growth'}[kind],fill='#f3d8a2')
  label={'ing':('Empty vial','Wolfsbane brew','Wolfsbane','Mandrake root','Moonpetal'),
  'brews':("Owl's Eye",'Lucky Clover','Feather Step','Iron Skin','Magnet Tonic','Sleepy Syrup'),
  'buff':("Owl's Eye",'Lucky Clover','Feather Step','Iron Skin','Magnet Tonic','Sleepy Syrup')}.get(kind,('Seed','Sprout','Two-leaf','Juvenile','Precursor','Mature','Harvest-ready'))
  for i,s in enumerate(a):
   x=164+i*108
   fac=4 if s.height==16 else 3
   b=s.resize((16*fac,s.height*fac),Image.Resampling.NEAREST)
   evidence.alpha_composite(b,(x,y+29))
   evidence.alpha_composite(s,(x+69,y+62))
   p.text((x,y+128),label[i],fill='#ead4b5')
 evidence.convert('RGB').save(d/'Botanicals-And-Brews-Preview.png')
