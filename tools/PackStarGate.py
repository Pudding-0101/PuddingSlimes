"""Original vector art and ONI animation banks. Run with Python, cairosvg and Pillow."""
from pathlib import Path
from struct import pack
from math import sin,cos,pi
from io import BytesIO
import random
import cairosvg
from PIL import Image
def u(*v):return pack('<'+'I'*len(v),*v)
def f(*v):return pack('<'+'f'*len(v),*v)
def h(s):
 v=0
 for c in s.lower():v=(v*65599+ord(c))&0xffffffff
 return v
def st(s):return u(len(s))+s.encode()
def table(names):return u(len(names))+b''.join(u(h(s))+st(s) for s in names)
ink='#241f38'
gold='#ecad58'
cream='#f6e6c2'
steel='#656681'
dark='#393651'
def art(freight,mode,t):
 H=300 if freight else 400
 cy=H/2-5
 r=112 if freight else 163
 hot=mode=='transit'
 off=mode=='idle'
 line=mode=='place'
 p=0.5+0.5*sin(t)
 c='#74fffa' if freight else '#ffca69'
 b='#198ee7' if freight else '#f66a4a'
 glow='#655e89' if off else c
 s=[f'<svg xmlns="http://www.w3.org/2000/svg" width="500" height="{H}" stroke-linejoin="round" stroke-linecap="round">']
 def emit(x):s.append(x)
 def style(col,w,stroke):
  if line:return 'fill="none" stroke="white" stroke-width="4"' if w else 'fill="none" stroke="none"'
  return f'fill="{col}" stroke="{stroke}" stroke-width="{w}"'
 def box(x,y,w,h,col,rad=6,l=4):emit(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rad}" {style(col,l,ink)}/>')
 def disk(x,y,r,col,l=4,stroke=ink):emit(f'<circle cx="{x}" cy="{y}" r="{r}" {style(col,l,stroke)}/>')
 def path(d,col='none',l=4,stroke=ink):emit(f'<path d="{d}" {style(col,l,stroke)}/>')
 def group(tr):emit(f'<g transform="{tr}">')
 def end():emit('</g>')
 def bolt(x,y):
  disk(x,y,5,'#c5b9b5',2)
  path(f'M{x-2} {y+2}l4 -4','none',1.5)
 def panel(x,y,w,h,col):
  box(x,y,w,h,col,9)
  box(x+4,y+4,w-8,5,'#fff9dd',2,0)
  box(x+4,y+h-11,w-8,7,'#00000044',2,0)
 if line:
  # The blueprint omits fasteners, cables and every occluded edge.
  for side in [0,1]:
   group('translate(500 0) scale(-1 1)' if side else 'translate(0 0)')
   if freight:
    for y in [50,150,245]:
     box(10,y-31,98,62,cream)
     disk(60,y,20,cream)
    path('M30 82V119 M30 181V214 M108 52H150 M108 150H116')
   else:
    box(22,243,66,93,cream)
    path('M42 263H69 M42 281H69 M42 299H69 M52 243V188H64 M58 336V365')
   end()
  group(f'translate(250 {cy})')
  disk(0,0,r+20,cream)
  disk(0,0,r-10,cream)
  disk(0,0,(r-23)*.51,cream)
  group('rotate(-11)')
  path(f'M{-r+16} 0 Q0 -22 {r-16} 0 Q0 22 {-r+16} 0')
  end()
  for j in range(12):
   group(f'rotate({30*j})')
   path(f'M0 {-r-20}v30')
   end()
  end()
  box(16,H-29,468,25,cream)
  emit('</svg>')
  return Image.open(BytesIO(cairosvg.svg2png(bytestring=''.join(s).encode()))).convert('RGBA')
 # Side couplers, bundled cables and heavy feet.
 for side in [0,1]:
  group('translate(500 0) scale(-1 1)' if side else 'translate(0 0)')
  path(f'M60 {H-53}V{cy}Q60 {cy-40} 139 {cy-44}','none',29)
  path(f'M60 {H-53}V{cy}Q60 {cy-40} 139 {cy-44}','none',18,gold)
  path(f'M60 {H-53}V{cy}Q60 {cy-40} 139 {cy-44}','none',6,cream)
  if freight:
   panel(27,27,105,240,steel)
   for y in [50,150,245]:
    panel(10,y-34,114,68,'#99a2ab')
    box(14,y-23,15,46,gold,4)
    disk(66,y,27,dark)
    disk(66,y,19,'#101b32',2)
    path(f'M56 {y-8}l10 8 -10 8 M68 {y-8}l10 8 -10 8' if not side else f'M76 {y-8}l-10 8 10 8 M64 {y-8}l-10 8 10 8','none',5,glow)
    bolt(108,y-17);bolt(108,y+17)
  else:
   panel(34,220,60,146,steel)
   panel(22,241,84,99,cream)
   box(34,254,60,55,dark)
   for j in range(3):box(42,261+j*15,44,9,glow if not off and j<=p*3 else steel,3,1)
   for j in range(3):box(36+j*19,318,13,8,gold,2,2)
   disk(65,220,21,gold)
   disk(65,220,11,glow,3)
  panel(16,H-35,153,31,steel)
  box(29,H-27,125,12,dark,4,2)
  for j in range(6):path(f'M{34+j*20} {H-17}l6 -8','none',4,gold)
  end()
 group(f'translate(250 {cy})')
 disk(0,0,r+22,steel,6)
 disk(0,0,r+11,dark)
 # Segmented ceramic casing.
 for j in range(12):
  group(f'rotate({j*30})')
  q=r+5
  path(f'M{-q*.21} {-q-11}l6 -10 h{q*.42-12}l6 10 -6 24 h{-q*.42+12}z',cream if j%3 else gold)
  path(f'M{-q*.21+9} {-q-14}h{q*.42-18}','none',4,'#fff8db')
  if not line:
   bolt(-q*.21+11,-q-2);bolt(q*.21-11,-q-2)
  if j%3==0:box(-11,-q-9,22,14,glow,4,2)
  end()
 disk(0,0,r-10,ink)
 disk(0,0,r-16,glow,2)
 R=r-23
 disk(0,0,R,'#110d26',3)
 if line:
  disk(0,0,R*.48,'none')
  path(f'M{-R} 13 Q0 -18 {R} -13 Q0 18 {-R} 13')
 else:
  rnd=random.Random(7)
  for k in range(53):
   a=rnd.random()*6.28;d=rnd.uniform(.53,.95)*R
   disk(d*cos(a),d*sin(a),rnd.choice([1,1,1.5,2]),'#7775a0' if off else '#f8d6ff',0)
  group('rotate(-11)')
  for j in range(4):
   rad=R*(.92-j*.095)
   emit(f'<circle r="{rad}" fill="none" stroke="#614da0" stroke-width="3" stroke-dasharray="21 14 7 57" transform="rotate({t*57*(j+1)})"/>')
  scale=.32 if off else (.51 if not hot else .58+.08*p)
  hole=R*scale
  for rad,col in [(1.29,'#493b72'),(1.17,'#8871bc'),(1.1,b),(1.04,c),(1,'#fff5de'),(.94,'#060413')]:
   disk(0,0,hole*rad,col if not off or rad<1 else dark,0)
  if not off:
   for mul,col in [(1,b),(.75,c),(.35,'#fffdea')]:
    a=R*1.09;v=(.14+.05*p)*R*mul
    path(f'M{-a} 0 Q0 {-v} {a} 0 Q0 {v*2} {-a} 0',col,0)
   for j in range(8):
    a=t+j*pi/4
    x=R*.93*cos(a);y=R*.09*sin(a)
    disk(x,y,2+(j%3),'#fffdee',0)
   for j in range(5):
    a=t+j*2*pi/5;d=R*(.84 if not hot else .75+.18*cos(t))
    x=d*cos(a);y=d*sin(a);v=(6 if not hot else 13)
    path(f'M{x-v} {y}l{.8*v} {-v*.22} {v*.2} {-v} {v*.2} {v} {.8*v} {v*.22}l{-v*.8} {v*.22} {-.2*v} {v} {-.2*v} {-v}z','#fffde5',0)
  end()
 end()
 panel(94,H-39,312,35,steel)
 panel(149,H-56,202,44,cream)
 box(165,H-46,170,24,dark)
 for j in range(9):box(172+18*j,H-41,12,14,glow if mode!='charging' or j<=p*9 else steel,3,1)
 for x in [115,385]:bolt(x,H-22)
 emit('</svg>')
 return Image.open(BytesIO(cairosvg.svg2png(bytestring=''.join(s).encode()))).convert('RGBA')
def bank(freight):
 name='pudding_star_freight' if freight else 'pudding_star_gate'
 out=Path(__file__).resolve().parents[1]/'mod/anim/assets'/name
 out.mkdir(exist_ok=True,parents=True)
 H=300 if freight else 400
 clips={'idle':1,'place':1,'open':16,'charging':12,'transit':10,'ui':1}
 atlas=Image.new('RGBA',(3072,(H+8)*7))
 symbols={};frames=0;anim=b''
 for label,n in clips.items():
  anim+=st(label)+u(h('building'))+f(dict(open=8,transit=15).get(label,12))+u(n)
  for j in range(n):
   ui=label=='ui';x=frames%6*512+6;y=frames//6*(H+8)+4
   pic=art(freight,'open' if ui else label,2*pi*j/n)
   atlas.paste(pic,(x,y))
   w,ht=(200,H*.4) if ui else (1000,H*2)
   sym=label if not j else label+str(j)
   symbols[sym]=(w,ht,x,y)
   dy=0 if ui else -ht/2
   anim+=f(0,dy,w,ht)+u(1)+u(h(sym),0,h(sym),0)+f(1,1,1,1,1,0,0,1,0,dy,0)
   frames+=1
 build=b'BILD'+u(10,frames,frames)+st(name)
 for sym,(w,ht,x,y) in symbols.items():
  build+=u(h(sym),h(sym),0,0,1,0,1,0)+f(0,0,w,ht,x/atlas.width,y/atlas.height,(x+500)/atlas.width,(y+H)/atlas.height)
 (out/(name+'_build.bytes')).write_bytes(build+table(symbols))
 (out/(name+'_anim.bytes')).write_bytes(b'ANIM'+u(5,frames,frames,len(clips))+anim+u(1)+table(['building',*symbols]))
 atlas.save(out/(name+'_0.png'))
if __name__=='__main__':
 for cargo in [False,True]:bank(cargo)

