// Two existing royal rigs, one shared timeline. No changes to picture's delivery.
const {load,decode,draw}=require('./read.cjs'),{Bank}=require('./kanim.cjs')
const fs=require('fs'),path=require('path'),{createCanvas,Path2D,loadImage}=require('@napi-rs/canvas')
const b=new Bank(),id='pudding_family_hug',folder='mod/family',fps=30,n=144
const {cos,sin,PI}=Math, clamp=x=>Math.max(0,Math.min(1,x)),smooth=x=>clamp(x)**2*(3-2*clamp(x))
const cache=new Map()
function buildPart(r,part){
 const {s,name}=part
 if(cache.has(s))return cache.get(s)
 const {width:W,height:H}=r.im
 const w=Math.round((s.r-s.l)*W),h=Math.round((s.d-s.t)*H)
 const token=b.art((r.id.includes('queen')?'mum_':'kid_')+name,w,h,c=>{
   c.drawImage(r.im,Math.round(s.l*W),Math.round(s.t*H),w,h,-w/2,-h/2,w,h)
 },1)
 Object.assign(token,{cx:s.x,cy:s.y,w:s.w,h:s.h})
 cache.set(s,token);return token
}
function shape(c,d,fill,stroke,width=3){
 const a=new Path2D(d)
 if(fill){c.fillStyle=fill;c.fill(a)}
 if(stroke){c.strokeStyle=stroke;c.lineWidth=width;c.stroke(a)}
}
const edge='#391532'
const heart=b.art('family_heart',58,56,c=>{
 shape(c,'M0 23 Q-33 3 -23 -15 Q-13 -28 0 -14 Q14 -28 24 -13 Q32 3 0 23Z','#ff537e',edge,3.2)
 shape(c,'M-19 -6 Q-19 -16 -10 -14 Q-6 -13 -12 -10 Q-18 -2 -19 -6Z','#fff5ce')
 shape(c,'M-5 14Q14 5 21 -6Q15 8 0 19Z','#d52267')
},2)
const star=b.art('family_spark',45,55,c=>shape(c,'M0 -25 Q3 -3 20 0 Q3 2 0 25 Q-4 2 -20 0 Q-3 -4 0 -25','#ffef97','#e67e43',2),2)
const glimmer=b.art('family_glow',240,240,c=>{
 let g=c.createRadialGradient(0,0,0,0,0,120)
 g.addColorStop(0,'#ffefb0ba');g.addColorStop(.54,'#ff9b8140');g.addColorStop(1,'#ff866900')
 c.fillStyle=g;c.fillRect(-120,-120,240,240)
},1)
const mark=b.art('callout',60,56,c=>shape(c,'M-19 18L-23 -19L-12 -22L-11 18Z M-5 17L6 -25L18 -18L1 20Z M10 22L22 2L28 11L14 24Z','#ffe48c',edge,3),2)
function pose(q,k,j,distance){
 let t=j/fps,side=[],rise=(a,d)=>smooth((t-a)/d),span=(a,b,d)=>rise(a,d)*(1-rise(b,d))
 const emit=(s,x,y,sx=1,sy=sx,r=0,alpha=1)=>{
  if(alpha>.002)side.push({s,m:[cos(r)*sx,sin(r)*sx,-sin(r)*sy,cos(r)*sy,x,y],alpha:clamp(alpha)})
 }
 const touch=span(.72,3.71,.68), cuddle=span(1.23,3.45,.55),snug=span(1.49,3.55,.35)
 const jolt=sin(PI*clamp((t-1.36)/.29)),breathe=sin((t-1.59)*6.8)*snug
 const apart=span(.10,3.87,.65)
 const gap=distance+(302-distance)*apart,mid=-17*apart
 const qm=mid-gap/2+(gap/2-56)*touch,km=mid+gap/2+(144-gap/2)*touch-12*cuddle+3*breathe
 const start=clamp((t-.65)/.74),end=clamp((t-3.74)/.7)
 const poseT=t<1.42?(.48*start):t<3.74?.48+.32*clamp((t-1.42)/2.32):.80+end*.20
 const i=Math.round(poseT*41)
 const hop=Math.sin(PI*start)**2,exit=Math.sin(PI*end)**2
 let pressure=span(.43,.66,.12)
 emit(glimmer,0,-144,2.51,2.4,0,.45*snug+.4*jolt)
 function member(r,queen){
  let X=queen?qm:km, Y=queen?-15*exit:-21*hop-44*exit-27*sin(PI*rise(1.18,.81))
  const sid=queen?1:-1
  let sy=1-.079*pressure+.029*breathe-.066*jolt-(queen?.043:0)*cuddle+(queen?0:.13*hop+.114*cuddle)
  let sx=(1+(queen?.027:-.017)*cuddle+.062*pressure-.023*breathe+.043*jolt)*sid
  let clip=t<.48 || t>=4.57?'idle_loop':'reunion'
  let idx=clip==='idle_loop'?j:i
  for(let part of r.frame(clip,idx)){
   if(part.name==='heart')continue
   let [a,b1,c,d,x,y]=part.m,alpha=part.alpha
   if(part.name==='scepter')alpha*=1-span(.46,4.06,.34)
   if(part.name==='eye'||part.name==='mouth'){
     x-=queen?cuddle*44:cuddle*1;y+=queen?16*touch:-2*touch
   }
   let shear=queen?-.041*cuddle:.16*cuddle
   if(alpha>.002)side.push({s:buildPart(r,part),m:[sx*a+shear*b1,sy*b1,sx*c+shear*d,sy*d,X+sx*x+shear*y,Y+sy*y],alpha})
  }
 }
 member(q,true);member(k,false)
 for(let s of [-1,1])emit(mark,s*46,-236+(s*55)-6*rise(.2,.3),s*.78,.8,s*.31,span(.12,.53,.15))
 for(let m=0;m<24;m++){
  let f=(t-1.34-((m*13)%24)*.084)/1.31
  if(f<=0||f>=1)continue
  let a=m*2.39996,dx=cos(a)*(138+148*f),h=(.53+.22*sin(m*2.5))*sin(f*PI)**.6
  const x=dx+14*sin(f*7+a),y=-225-156*f-56*(1+sin(a))*.65+29*cos(a)
  emit(m%4===0?star:heart,x,y,h,h,.23*sin(7*f+a),sin(f*PI)**.4)
 }
 let big=span(1.44,3.56,.36)*(1+.1*cos(t*9))
 if(big>.01){emit(glimmer,70,-316-10*breathe,.81,.8,0,big*.77);emit(heart,70,-316-10*breathe,1.13*big,1.13*big,-.16)}
 return side
}
async function run(){
 const [q,k]=await Promise.all(['queen','princess'].map(x=>load('pudding_'+x+'_slime')))
 b.clip('embrace',n,fps,j=>pose(q,k,j,272))
 b.clip('embrace_near',n,fps,j=>pose(q,k,j,112))
 b.clip('ui',1,1,()=>pose(q,k,67,272))
 console.log(b.write(folder,id))
 const file=s=>fs.readFileSync(path.join(folder,id,id+s))
 const actor=decode(file('_build.bytes'),file('_anim.bytes'));actor.im=await loadImage(file('_0.png'))
 let shots=createCanvas(1080,816),c=shots.getContext('2d')
 c.fillStyle='#42556a';c.fillRect(0,0,1080,816)
 ;[0,13,28,40,49,65,82,101,111,120,132,143].forEach((f,i)=>draw(c,actor,'embrace',f,i%3*360+180,Math.floor(i/3)*204+195,.439))
 fs.writeFileSync('../family.png',shots.toBuffer('image/png'))
}
run().catch(e=>{console.error(e);process.exitCode=1})
