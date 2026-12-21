// Preview the KAnim from the packaged mod, against a fixed illustrated test room.
const {createCanvas,loadImage,Path2D}=require('@napi-rs/canvas'),fs=require('fs'),{decode,draw}=require('./read.cjs')
const {spawn}=require('child_process'),{once}=require('events')
const {cos,sin,PI}=Math
const dir='build/PuddingSlimes/anim/assets/pudding_family_hug/pudding_family_hug'
const file=ext=>fs.readFileSync(dir+ext)
let W=1280,H=720,cv=createCanvas(W,H),c=cv.getContext('2d'),back=createCanvas(W,H)
const ink='#192033'
function shape(d,f,s,w=3){
 const p=new Path2D(d)
 if(f){c.fillStyle=f;c.fill(p)}
 if(s){c.lineWidth=w;c.strokeStyle=s;c.stroke(p)}
}
function box(x,y,w,h,r,f,s,l=3){
 c.beginPath();c.roundRect(x,y,w,h,r)
 if(f){c.fillStyle=f;c.fill()}if(s){c.strokeStyle=s;c.lineWidth=l;c.stroke()}
}
function oval(x,y,w,h,f,r=0){c.beginPath();c.ellipse(x,y,w,h,r,0,2*PI);c.fillStyle=f;c.fill()}
function fade(x,y,w,h,a,b){let g=c.createLinearGradient(x,y,w,h);g.addColorStop(0,a);g.addColorStop(1,b);return g}
function glow(x,y,w,f){let g=c.createRadialGradient(x,y,1,x,y,w);g.addColorStop(0,f);g.addColorStop(1,f.slice(0,7)+'00');oval(x,y,w,w,g)}
function bolt(x,y){oval(x,y,7,7,ink);oval(x,y-2,5.5,5,'#8294a2');shape('M'+(x-3)+' '+y+'l6 -4',null,'#394656',2)}
function background(){
 c=back.getContext('2d');c.lineJoin=c.lineCap='round'
 box(0,0,W,H,0,fade(0,0,0,600,'#496176','#314259'))
 for(let x=0;x<=W;x+=160){
  box(x,-5,159,652,12,'#51657b',ink,5)
  box(x+10,11,140,620,9,null,'#60788b',3)
  for(let y=20;y<610;y+=178){bolt(x+24,y);bolt(x+136,y)}
 }
 for(let x of [64,1216]){
  box(x-30,-50,60,740,14,fade(x-28,0,x+30,0,'#8b7062','#473647'),ink,5)
  box(x-21,-50,9,740,0,'#b79678')
  for(let y=40;y<600;y+=171){box(x-38,y,76,29,7,'#516372',ink,4);box(x-30,y+2,46,4,1,'#b1bac2');bolt(x+21,y+16)}
 }
 box(151,-95,978,634,88,'#243444',ink,6)
 box(163,-90,954,615,86,'#718395',ink,4)
 box(191,-80,898,577,57,'#314759',ink,5)
 box(204,-80,872,559,49,fade(0,0,100,513,'#111c3b','#4b688b'),ink,4)
 c.save();c.clip()
 glow(940,106,416,'#ab75d54b');glow(360,340,496,'#1abefa58')
 for(let i=0;i<252;i++){
  let x=200+(i*73.764)%880,y=(33+i*23.431)%484
  oval(x,y,i%3*.58+.56,i%3*.58+.56,i%3?'#d7f3fd99':'#fff1c799')
 }
 oval(1107,492,313,313,'#9ee8f6');oval(1107,498,312,312,'#6395b6')
 c.save();c.clip()
 shape('M801 111L901 279L993 301L1012 402L1127 481L1180 400L1121 182Z','#7cbbb0')
 shape('M849 169L969 295L1083 268L1026 172Z','#c8d9bf')
 for(let j=0;j<18;j++)oval(953+113*sin(j*83),227+j*16,50+32*cos(j*3.2),6+j%4,'#e5faff66',-.5)
 c.restore()
 shape('M224 383 L456 -22 L510 -22L250 440Z M265 445L541 -21L556 -21L275 454Z M985 272L1188 -33L1234 -33L1011 267Z','#b5edff0c')
 c.restore()
 for(let x of [178,1102])for(let j=0;j<5;j++)bolt(x,39+96*j)
 for(let x=238;x<1090;x+=90)bolt(x,510)
 box(138,536,1004,83,14,'#44516a',ink,5)
 for(let x=164;x<1120;x+=67)box(x,551,43,29,9,'#263549',ink,3)
 for(let x of [145,1135]){
  c.save();c.translate(x,575);if(x>640)c.scale(-1,1)
  box(-72,-136,181,146,13,'#3e5b6c',ink,5);box(-60,-121,157,107,10,'#627483',ink,3)
  for(let j=0;j<12;j++){c.save();c.translate(j*10-38,-119);c.rotate((j-6)*.121);let h=48+79*Math.abs(cos(j*4.4))
   shape('M0 0 Q-26 -54 0 -'+h+' Q35 -48 0 0Z',j%3?'#3c967e':'#83b782','#183642',3)
   shape('M1 -6L1 -'+(h*.75),null,'#b5cf9f88',2.4);c.restore()}
  box(-67,-143,175,26,7,'#a3776b',ink,4);box(-43,-92,122,48,6,'#38505d',ink)
  for(let j=0;j<7;j++)box(-32+j*15,-83,7,28,3,'#1d3444')
  c.restore()
 }
 for(let x=0;x<W;x+=160){
  box(x+1,589,158,137,9,fade(0,589,0,714,'#8f8d91','#596274'),ink,4)
  box(x+3,591,154,12,5,'#d8c3a5')
  box(x+19,622,122,75,8,'#435067',ink,4)
  bolt(x+35,637);bolt(x+125,682)
  shape('M'+(x+43)+' 687l37 -49l37 49Z',null,'#606d7d',6)
 }
 let shade=c.createRadialGradient(640,340,120,640,340,720);shade.addColorStop(0,'#10182c04');shade.addColorStop(1,'#07091b8f');box(0,0,W,H,0,shade)
 c=cv.getContext('2d')
}
async function main(){
 const actor=decode(file('_build.bytes'),file('_anim.bytes'));actor.im=await loadImage(file('_0.png'))
 const clip=actor.clips.get('embrace')
 const ff=spawn(process.env.FFMPEG,['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-video_size',W+'x'+H,'-framerate',String(clip.fps),'-i','-','-an','-c:v','libx264','-crf','15','-threads','4','-pix_fmt','yuv420p','-movflags','+faststart',process.argv[2]||'../family.mp4'],{stdio:['pipe','inherit','inherit']})
 background()
 for(let i=0;i<clip.n;i++){
  c.drawImage(back,0,0)
  oval(620,586,356,15,'#12172a68');oval(621,583,293,9,'#12132552')
  draw(c,actor,'embrace',i,651,587,1.28)
  if(i===75)fs.writeFileSync('../family-poster.png',cv.toBuffer('image/png'))
  if(!ff.stdin.write(cv.data())) await once(ff.stdin,'drain')
 }
 ff.stdin.end();process.exitCode=(await once(ff,'exit'))[0]
}
main().catch(e=>{console.error(e);process.exitCode=1})
