"""Hand-drawn photobioreactor paths and sprite bank. Python, Pillow and CairoSVG."""
from PackStarGate import u, f, h, st, table, Path, Image, BytesIO, cairosvg, sin, cos, pi
from random import Random

def art(mode,t):
 line=mode=='place'
 run=mode in ('photo','nitrogen')
 blue=mode=='nitrogen'
 ink='#19131b'
 gold='#daa052'
 copper='#ac6951'
 shell='#c9b7ab'
 milk='#ffedcb'
 glass='#acc3c0'
 steel='#84989c'
 shale='#635662'
 dark='#443945'
 light=('#acf4ee' if blue else '#d8ed83') if run else '#6e6963' if mode=='off' else '#aca27e'
 s=['<svg xmlns="http://www.w3.org/2000/svg" width="800" height="600" viewBox="0 0 400 300" stroke-linecap="round" stroke-linejoin="round">']
 def draw(d,c,w,edge=ink):
  if line and (w<1.6 or edge!=ink):return
  if len(c)==9 and c.startswith('#'):d+=' fill-opacity="0.14"';c=c[:7]
  s.append(f'<{d} fill="{"none" if line else c}" stroke="{"white" if line else edge}" stroke-width="{3 if line else w}"/>')
 def path(d,c='none',w=2.8,e=ink):draw(f'path d="{d}"',c,w,e)
 def pen(d,w=1,c=ink):path(d,'none',w,c)
 def disc(x,y,r,c,w=2):draw(f'circle cx="{x}" cy="{y}" r="{r}"',c,w)
 def box(x,y,w,h,c,r=4,z=2.6):draw(f'rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}"',c,z)
 def bolt(x,y,r=4):
  disc(x,y,r,'#ac9590',1.65)
  pen(f'M{x-r*.65} {y+r*.63}l{r*1.25} {-r*1.31}',1.2)
 def hatch(x,y,n=4):
  if line:return
  for j in range(n):
   pen(f'M{x+j*2.7:.1f} {y+1.1*cos(j):.1f}l{2.3+sin(j)} {-3.6-j%3}',.62,'#33232d99')
 def tube(d):
  for z,c in [(21,ink),(16,copper),(9,'#d99360')]:
   if not line or c==ink:pen(d,z,c)
  pen(d,1.4,'#ffdda1')
 for x in [36,297]:
  path(f'M{x} 266h61l4 28 -69 1Z',shale)
  box(x-7,288,74,9,dark,2)
  pen(f'M{x+7} 282h38',1.5,shell)
 tube('M209 56V35Q209 19 228 19L317 20Q346 19 346 44V85')
 tube('M51 89H30Q14 89 14 106L15 186Q15 207 38 207H68')
 box(2,129,25,19,shell)
 box(272,5,20,28,shale)
 box(276,9,6,20,shell,2,0)
 box(237,181,128,79,shale,10)
 # The narrow foam column, wrap-around brass bands and the sump.
 path('M313 67L311 202Q314 225 346 230Q380 222 379 191L377 67Z',glass)
 box(321,81,43,124,'#808e88',11,0)
 for i in range(12):
  x=330+10*(i%3)+3*sin(i);y=87+9*i
  disc(x,y,5+i%5,'#d3e3cf',.8)
  disc(x-2,y-2,2,milk,0)
 for j in range(4):
  y=109+29*j
  path(f'M309 {y}q23 -14 68 -25q12 3 3 12q-46 10 -68 24q-11 0 -3 -11Z',gold,2.2)
  pen(f'M317 {y-2}l45 -17',1,milk)
 for y in [56,210]:
  box(301,y,87,21,shell,5)
  bolt(310,y+10);bolt(378,y+10)
  hatch(348,y+17,6)
 # Main vessel. Independent wobbled paths for gasket, glass, meniscus and glints.
 path('M43 66Q27 71 31 116L32 193Q34 224 58 228L254 227Q277 225 279 199L278 96Q278 67 254 65Z',glass,3.6)
 path('M39 110Q37 85 59 78H250Q273 80 269 109L265 175H47Z','#cfe1d5',0)
 wave=sin(t)*4
 path(f'M37 116q21 {-11+wave} 57 -3t63 -1t53 0t63 {-wave}l-1 78q1 29 -23 30H59Q37 222 37 193Z','#568889' if blue else '#809c58',1.3)
 path(f'M39 123q36 {-11+wave} 65 -1t60 -1t52 0t53 {-wave}v49q-37 13 -90 2t-81 3t-59 -1Z','#76b5b1' if blue else '#a9c767',0)
 path('M38 196q36 -12 66 2t73 3t94 -8v23H39Z','#49685a',0)
 if not line:
  rng=Random(71)
  for j in range(57):
   x=rng.uniform(55,252);y=rng.uniform(186,215)
   path(f'M{x} {y}q-6 -5 4 -6q3 6 -4 6Z','#395643',0)
  for i in range(35):
   a=(rng.random()+(t/(2*pi) if run else 0))%1
   x=rng.choice([79,164,217])+rng.uniform(-16,16)+4*sin(t+i)
   y=193-76*a
   r=rng.uniform(1.5,5.1)*(.5+.65*a)
   disc(x,y,r,'#c6edda' if blue else '#dce496',.65)
   disc(x-1,y-1,r*.35,'#fff5d7',0)
  for x in [50,59,123,171,224,248]:
   disc(x,111+3*cos(x+t),3+x%4,'#dee9ba',.6)
 path('M47 92q1 -9 9 -8l-5 72 -5 -2Z','#fffae7',0)
 pen('M48 165l-1 12M61 91l-2 24',2.4,'#fffae7')
 path('M217 85l25 1 -73 87 -30 1Z','#ffffff24',0)
 path('M250 85l11 5 -68 84 -10 -2Z','#ffffff24',0)
 for j in range(11):
  y=86+10*j
  pen(f'M269 {y}l{-9 if j%2 else -16} .4',1.1)
 for x,y in [(69,95),(178,168),(238,209),(87,196),(242,101)]:hatch(x,y)
 path('M52 56L65 22Q69 14 84 14L165 13Q181 14 184 22L196 55Z',steel)
 for i in range(8):
  x=81+i*13
  path(f'M{x} 42l3 -16q2 -5 4 0l-1 16Z',dark,1.5)
 hatch(172,47)
 pen('M62 39L68 23Q71 17 85 17L164 16',1.1,milk)
 for y in [47,211]:
  path(f'M28 {y+4}Q31 {y-2} 39 {y}L277 {y+1}Q285 {y} 285 {y+7}L284 {y+24}L30 {y+25}Z',shell,3)
  pen(f'M36 {y+4}l231 1',1.8,milk)
  pen(f'M33 {y+20}l249 -.6',2.1,'#92797a')
  for x in [43,264]:bolt(x,y+12,6)
  for x in [60,199,242]:hatch(x,y+18)
 # Hinged lid, dark enamel leaf badge and slotted control panel.
 box(86,42,83,36,shale,11)
 box(93,48,69,23,light,8,1.6)
 path('M120 66q-10 -1 -13 -13q14 -1 16 11q3 -14 21 -13q-5 15 -20 15Z','#5b8948',1.7)
 pen('M114 57l10 9 13 -11',.9)
 path('M18 239L378 238Q394 238 394 248L392 276L14 278L12 248Q12 241 18 239Z',steel,3.4)
 path('M18 243L387 242L384 251L20 252Z','#a4b6b3',0)
 for x in [28,380]:bolt(x,258,6)
 for x in [55,79,309,343]:hatch(x,272,6)
 for i in range(5):pen(f'M{50+i*11} 261l5 -12',4)
 box(121,237,146,37,shale,5)
 for i in range(6):
  box(133+i*21,244,15,21,light if run and cos(t-i)>.04 else '#a28170',3,1.8)
  pen(f'M{136+i*21} 249l8 -.4',1,milk)
 disc(296,234,35,shale,3)
 disc(296,234,30,gold,2)
 disc(296,234,25,milk,1.8)
 for j in range(11):
  a=j*.39-1.95
  pen(f'M{296+21*sin(a)} {234-21*cos(a)}l{-4*sin(a)} {4*cos(a)}',1)
 a=.47+.25*sin(t) if run else -1.75
 pen(f'M296 234l{19*sin(a)} {-19*cos(a)}',2.5,'#a33a30')
 disc(296,234,3,shale,1)
 pen('M287 247h17',1)
 s.append('</svg>')
 return Image.open(BytesIO(cairosvg.svg2png(bytestring=''.join(s).encode()))).convert('RGBA').resize((400,300),Image.Resampling.LANCZOS)
def bank():
 name='pudding_algae_reactor'
 out=Path(__file__).resolve().parents[1]/'mod/anim/assets'/name
 out.mkdir(exist_ok=True,parents=True)
 H=300
 clips={'idle':1,'place':1,'off':1,'photo':16,'nitrogen':16,'ui':1}
 atlas=Image.new('RGBA',(2448,(H+8)*6))
 symbols={};frames=0;anim=b''
 for label,n in clips.items():
  anim+=st(label)+u(h('building'))+f(8)+u(n)
  for j in range(n):
   ui=label=='ui';x=frames%6*408+4;y=frames//6*(H+8)+4
   pic=art('photo' if ui else label,2*pi*j/n)
   atlas.paste(pic,(x,y))
   w,ht=(200,150) if ui else (800,H*2)
   sym=label if not j else label+str(j)
   symbols[sym]=(w,ht,x,y)
   dy=0 if ui else -ht/2
   anim+=f(0,dy,w,ht)+u(1)+u(h(sym),0,h(sym),0)+f(1,1,1,1,1,0,0,1,0,dy,0)
   frames+=1
 build=b'BILD'+u(10,frames,frames)+st(name)
 for sym,(w,ht,x,y) in symbols.items():
  build+=u(h(sym),h(sym),0,0,1,0,1,0)+f(0,0,w,ht,x/atlas.width,y/atlas.height,(x+400)/atlas.width,(y+H)/atlas.height)
 (out/(name+'_build.bytes')).write_bytes(build+table(symbols))
 (out/(name+'_anim.bytes')).write_bytes(b'ANIM'+u(5,frames,frames,len(clips))+anim+u(1)+table(['building',*symbols]))
 atlas.save(out/(name+'_0.png'))

if __name__=='__main__':bank()
