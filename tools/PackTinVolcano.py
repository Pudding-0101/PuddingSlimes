# Pack the supplied transparent art unchanged. KAnim UV and pivot use ONI's 256 units per tile.
from pathlib import Path
from struct import pack
from math import sin,pi
import shutil,sys
def u(*v):return pack('<'+'I'*len(v),*v)
def f(*v):return pack('<'+'f'*len(v),*v)
def h(s):
 v=0
 for c in s.lower():v=(v*65599+ord(c))&0xffffffff
 return v
def st(s):return u(len(s))+s.encode()
def table(names):return u(len(names))+b''.join(u(h(s))+st(s) for s in names)
name='pudding_tin_volcano'
dest=Path(sys.argv[1])/'mod/anim/assets'/name
dest.mkdir(parents=True,exist_ok=True)
shutil.copyfile(sys.argv[2],dest/(name+'_0.png'))
assert h('geotracker_target')==2534177737
art='tin_vent'
marker='geotracker_target'
bounds=(105,76,1162,1184)
symbols={art:(714,748,bounds),'ui':(208,218,bounds),marker:(4,4,(1,1,5,5))}
build=b'BILD'+u(10,len(symbols),len(symbols))+st(name)
for s,(w,ht,uv) in symbols.items():
 build+=u(h(s),h(s),0,0,1,0,1,0)+f(0,0,w,ht,*(a/1254 for a in uv))
(dest/(name+'_build.bytes')).write_bytes(build+table(symbols))
def layer(s,x,y,glow=0):
 # KGlobalAnimParser uses alpha * red, and requires all three multipliers to match.
 shade=1-glow*.20
 return u(h(s),0,h(s),0)+f(1,shade,shade,shade,1,0,0,1,x,y,0)
clips={'inactive':10,'shake':40,'erupt':60,'erupt_water':60,'ui':5}
data=b'';elements=0
for clip,n in clips.items():
 data+=st(clip)+u(h('creature'))+f(30)+u(n)
 for i in range(n):
  t=2*pi*i/n
  if clip=='ui':
   data+=f(0,-109,208,218)+u(1)+layer('ui',0,-109);elements+=1
  else:
   active=clip.startswith('erupt')
   dx=0 if clip=='inactive' else (4 if active else 2)*sin(7*t)
   dy=-246-(3*abs(sin(5*t)) if active else 0)
   data+=f(0,-250,740,770)+u(2)+layer(marker,160,-284)+layer(art,dx,dy,.5+.5*sin(3*t) if active else 0);elements+=2
(dest/(name+'_anim.bytes')).write_bytes(b'ANIM'+u(5,elements,sum(clips.values()),len(clips))+data+u(2)+table(['creature',*symbols]))
