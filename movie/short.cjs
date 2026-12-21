// Original cinematic, authored at 1280x720 and rasterized at 1920x1080.
const {createCanvas,Path2D,GlobalFonts}=require('@napi-rs/canvas'),fs=require('fs'),{load,draw}=require('./read.cjs');
const {spawn}=require('child_process'),{once}=require('events');
const test=process.argv[2]=='test',K=test?.625:1.5,W=1280*K,H=720*K,cv=createCanvas(W,H),c=cv.getContext('2d');
GlobalFonts.registerFromPath('C:/Windows/Fonts/msyhbd.ttc','Hei');
GlobalFonts.registerFromPath('C:/Windows/Fonts/msyh.ttc','Song');
const PI=Math.PI,T=2*PI,{cos,sin,pow,sqrt}=Math,ink='#15172e',white='#fff9da';
let seed=1489,rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296),rig;
function clamp(a){return Math.max(0,Math.min(1,a))}
function sm(x){x=clamp(x);return x*x*(3-2*x)}
function grad(g,a){a.forEach((k,i)=>g.addColorStop(i/(a.length-1),k));return g}
function rad(x,y,r,...a){return grad(c.createRadialGradient(x,y,0,x,y,r),a)}
function lin(x,y,u,v,...a){return grad(c.createLinearGradient(x,y,u,v),a)}
function paint(f,s,w=3){if(f){c.fillStyle=f;c.fill()}if(s){c.strokeStyle=s;c.lineWidth=w;c.stroke()}}
function el(x,y,a,b,f,s,w,r=0){c.beginPath();c.ellipse(x,y,a,b,r,0,T);paint(f,s,w)}
function p(d,f,s,w=3){let a=new Path2D(d);if(f){c.fillStyle=f;c.fill(a)}if(s){c.strokeStyle=s;c.lineWidth=w;c.stroke(a)}}
function at(x,y,z,r,fn){c.save();c.translate(x,y);c.rotate(r);c.scale(z,z);fn();c.restore()}
function fade(v,fn){if(v<=0)return;c.save();c.globalAlpha*=clamp(v);fn();c.restore()}
function rect(f,x=0,y=0,w=1280,h=720){c.fillStyle=f;c.fillRect(x,y,w,h)}
function halo(x,y,r,f){el(x,y,r,r,rad(x,y,r,f,f.slice(0,7)+'00'))}
function spark(x,y,z,col){at(x,y,z,0,()=>p('M0 -1 Q.08 -.08 .78 0 Q.08 .08 0 1 Q-.08 .08 -.78 0 Q-.08 -.08 0 -1',col))}
const stars=Array.from({length:540},()=>[rand()*1560,rand()*780,rand(),rand()*T]);
const dust=Array.from({length:108},()=>[rand()*T,rand(),rand(),rand()]);
function sky(t,dx,streak=0){
 rect(lin(0,0,400,720,'#090e29','#252047','#141334'));
 halo(310,390,740,'#275cac98');halo(1040,200,580,'#77367b77');
 for(let i=0;i<40;i++){
  let x=i*41-120-dx*.05,y=450-190*sin(i*.156-1);
  el(x,y,80+42*cos(i*6.8),35+18*sin(i*9),'#81b7ff07',null,0,-.36);
 }
 for(let [u,v,s,q] of stars){
  let x=(u+15600-dx*(.15+s))%1560-130,y=v-32+5*sin(q+t),a=.66+.3*sin(t*2+q);
  fade(a,()=>{if(s>.971){spark(x,y,4+5*a,'#ffeaad');halo(x,y,14,'#ffecca54')}
    else if(streak>.1&&s>.48){p('M'+x+' '+y+' l'+streak*s+' '+(-streak*s*.16),null,'#a6cfffa0',s*1.6)}
    else el(x,y,.3+s*1.5,.3+s*1.5,s>.69?'#adebf7':'#ffdfde')})
 }
}
function stone(x,y,z,r){at(x,y,z,r,()=>{
 p('M-48 -8L-24 -39L17 -46L44 -15L39 17L3 37L-39 26Z','#413e67',ink,4);
 p('M-46 -9L-23 -36L15 -43L40 -15L12 -12L-10 -22Z','#8484ab');
 p('M-39 23L-12 3L20 9L43 -14L37 16L2 34Z','#24213e');
 el(-17,-7,11,7,'#2a2849','#615480',2,-.5);el(13,12,7,4,'#161b37');
 p('M-46 -10L-24 -37L16 -44',null,'#8fd3e8',3)
})}
function tear(t,z){
 at(620,347,z,-.29,()=>{
  c.scale(1,.73);
  halo(0,0,660,'#3868ffc9');
  for(let i=0;i<6;i++){
   let b=305-i*40;
   c.beginPath();
   for(let j=0;j<180;j++){
    let a=T*j/180,r=b*(1+.079*sin(a*3-t*2.3+i*.54)+.043*cos(5*a-t*3+i*.4)+.016*cos(11*a+t*2));
    c.lineTo(cos(a)*r,sin(a)*r)
   }
   c.closePath();paint(['#362566','#6042a0','#576ce1','#1faace','#69ece3','#d8ffff'][i]);
  }
  for(let i=0;i<35;i++){let a=i*2.4+t*(.3+(i%7)*.13),r=115+(i*93)%270;
   c.beginPath();for(let j=0;j<35;j++){let f=j*.028,b=a+f*(.18+i%4*.22),h=r-38*f*f;c.lineTo(cos(b)*h,sin(b)*h)}
   paint(null,['#e2c4ff96','#8beefdaa','#eca9e5ad','#ffffff75'][i%4],1+i%6)
  }
  for(let [a,b,k,j] of dust){let u=a+t*(.6+k),r=115+((b*500-t*65+5000)%500);spark(cos(u)*r,sin(u)*r,1+5*j,'#adffff')}
  halo(0,0,195,'#e5ffff');el(0,0,77+9*sin(t*4),70,'#fcffff');
 })
}
function pod(x,y,z,r,t,clip,frame,jet,scan=0){
 at(x,y,z,r,()=>{
 if(jet>0) at(0,150,1,0,()=>{
  c.scale(.81,jet*(1+.06*sin(61*t)));
  halo(0,75,194,'#ff9b54c0');p('M-52 7Q-62 87 -30 140L-23 116L0 228L29 105L36 125Q65 68 49 7Z','#fa6a56',ink,4);
  p('M-33 10Q-47 70 1 167Q45 70 33 10Z','#ffd473');el(0,37,24,52,white)
 });
 const red=lin(-100,0,80,0,'#ff9665','#f65456','#a53452'),steel=lin(-115,0,120,0,'#667695','#e6e4d8','#9da9b9','#53627a');
 p('M-45 129L-59 173Q0 189 59 173L45 129Z',steel,ink,6);
 p('M-54 154Q0 169 54 154',null,ink,4);
 for(let i of [-1,1]){c.save();c.scale(i,1);
  p('M88 14 Q145 29 166 85L166 148 Q140 149 89 98Z',red,ink,6);
  p('M119 56L150 82L164 122L164 140L137 117Z','#7f3154');
  p('M136 67L154 86L156 95',null,'#ffbd7e',4);
  p('M56 -118L104 -170L123 -164L121 -86L96 -45Z',red,ink,5);
  p('M79 -112L109 -148L107 -117',null,'#ffb569',4);c.restore()}
 p('M0 -137L0 -195',null,ink,9);el(0,-193,13,13,'#ff675a',ink,5);
 let blink=pow(.5+.5*cos(T*t*1.25),5);halo(0,-193,30+blink*35,'#ff7866cc');el(0,-193,6+blink*4,6+blink*4,white);
 p('M-115 -56C-100 -183 100 -183 115 -56L120 55Q118 136 53 145Q0 156 -53 145Q-118 136 -120 55Z',
  lin(-120,-15,115,10,'#ffeda8','#fff3d7','#dfc8ab','#99859d'),ink,7);
 p('M-117 46Q0 95 117 46L114 82Q0 133 -114 82Z',red,ink,4);
 el(0,-7,114,115,steel,ink,6);el(0,-7,100,100,'#23334b',ink,5);
 for(let i=0;i<12;i++){let a=i*PI/6;el(107*cos(a),-7+107*sin(a),3.5,3.5,'#232139')}
 c.save();el(0,-7,93,93,rad(-10,19,128,'#539eac','#203455','#12122a'));c.clip();
 for(let i=-2;i<3;i++){p('M'+(i*45)+' -96l-20 186',null,'#11192980',3)}
 el(0,71,89,30,'#24314d');
 draw(c,rig,clip,frame,4,62,.81,true);
 el(0,-7,93,93,lin(0,-100,0,82,'#89ecff55','#78e3ff00','#10173463'));
 p('M-90 -25Q-81 -85 -24 -93L-78 -14Z','#fffef986');
 p('M-71 -6L-11 -97L3 -97L-65 4Z','#ffffff66');
 p('M54 64Q78 42 83 16',null,'#a5ffff88',5);
 if(scan){let sy=-95+188*scan;rect(lin(0,sy-30,0,sy,'#5bfffc00','#6cfff989'),-95,sy-30,190,30);rect('#baffff',-95,sy,190,2)}
 c.restore();
 p('M-29 111L-14 119L0 106L14 119L29 111L23 134L-23 134Z','#ffcd5c',ink,4);
 el(0,122,4,5,'#fc527b');for(let i of [-1,1]){el(60*i,114,12,7,ink);el(60*i,113,8,4,'#95ebde')}
 })
}
function world(t){
 at(-63,790,1,-.31,()=>{
  halo(0,0,808,'#48deffbd');el(0,0,563,563,'#85e2f7',ink,8);
  c.save();el(0,0,549,549,rad(203,-476,772,'#7cefe2','#358dc5','#243571'));c.clip();
  c.rotate(.12+.006*t);
  p('M-490 -470L-236 -592L-27 -567Q60 -530 40 -486Q25 -461 111 -469Q166 -467 211 -387L247 -327L185 -267L87 -298L70 -262L120 -199L11 -128L-80 -187L-100 -253L-312 -186Z','#67ab81',ink,5);
  p('M-490 -470L-236 -592L-27 -567Q60 -530 40 -486Q25 -461 111 -469Q166 -467 211 -387L155 -330L56 -348L33 -279L-11 -237L-75 -308L-219 -288Z','#b0d390');
  p('M330 -405L298 -255L380 -182L403 -59L520 31L600 -90L490 -283Z','#dab376',ink,5);
  for(let i=0;i<28;i++){
   let x=460*cos(2.14*i),y=-495+i*22;
   el(x,y,35+25*sin(i),6+i%10,'#edffff95',null,0,.34);
   el(x+30,y+4,22,12,'#edffff90',null,0,.34)
  }
  rect(rad(290,-504,716,'#fffcd746','#17266b3b','#111333ce'),-590,-590,1180,1180);
  c.restore();c.beginPath();c.arc(0,0,551,-1.73,-.56);paint(null,'#fffbd9',8)
 })
}
const english=process.env.PUDDING_LANGUAGE==='en';
function title(t){
 let f=sm((t-12.27)/.84);fade(f,()=>{
 c.save();c.translate(0,22*(1-f));rect(lin(0,374,0,720,'#090e2200','#090e22be','#090e22f9'),0,374,1280,346);
 c.textAlign='center';c.fillStyle='#fff5d0';c.font=english?'bold 52px Arial':'58px Hei';c.fillText(english?'Temporal Anomaly':'时空异常',640,552);
 const edge=english?Math.ceil(c.measureText('Temporal Anomaly').width/2)+34:151;
 for(let i of [-1,1]){spark(640+i*edge,531,11,'#ffe290');rect(lin(640+i*(edge+19),0,640+i*(edge+194),0,'#ffda8d','#ffda8d00'),640+i*(edge+19),530,i*175,2)}
 c.font=english?'26px Arial':'25px Song';c.fillStyle='#f3f6ff';
 c.fillText(english?'An unidentified object has emerged from the Temporal Tear.':'时空裂缝中飞出了一个不明物体。',640,604);
 c.fillText(english?'Initial scans have picked up a faint life sign inside.':'根据初步扫描，其内部似乎存在微弱的生命信号。',640,644);
 c.restore()})
}
function render(t){
 c.setTransform(K,0,0,K,0,0);c.lineJoin=c.lineCap='round';
 if(t<6.4){
  let s=sm(t/4.2),pulse=sm((t-3.5)/.68),u=clamp((t-4.02)/2.38);
  sky(t,80*s,sm(u*2)*32);
  tear(t,.28+.92*s+.122*sin(t*4)*pulse);
  for(let i=0;i<11;i++){let a=i*2.4+t*.10,z=.34+(i%4)*.21,d=(420+i%5*71)*(.84+s*.36+u*.98);stone(620+d*cos(a),347+d*.72*sin(a),z,t*.4+i)}
  let light=sm((t-3.7)/.45)*(1-sm((t-4.15)/.54));
  fade(light,()=>{halo(620,347,940,'#e4ffff');spark(620,347,740,'#fff6d3');rect('#e6ffffb3')});
  if(u>0){
   let v=pow(u,3.2);
   for(let [a,b,k] of dust){let d=((u*1.7+b)%1)*1300;fade(u*1.8,()=>at(620,347,1,a,()=>p('M'+d+' 0l'+(d*k*.18)+' 0',null,'#b9f6ff69',k*3)))}
   pod(620+v*1460-121*u,347-265*v+45*sin(u*PI),.045+.38*u+4.3*v,4.5+u*6.28,t,'sleep_loop',Math.floor(30*t),.87)
  }
  fade(1-sm(t/.62),()=>rect('#090c20'))
 } else if(t<11.2){
  let u=(t-6.4)/4.8,f=1-pow(1-clamp(u*2.15),3),a=sm((u-.34)*1.43);
  sky(t,1150*u,190*(1-f)+24);
  stone(1400-1700*u,102+204*u,.66,u*2);
  stone(1920-2900*u,610-182*u,1.43,-u*3);
  let z=.53+f*.58+1.22*a,x=-170+813*f+47*sin(T*u),y=489-131*f+30*sin(T*u+1);
  let awake=t>=8.90,clip=awake?'look_around':'sleep_loop';
  pod(x,y,z,1.16*(1-f)+.21*sin(T*u)-.1,t,clip,Math.floor(30*(awake?t-8.9:t)),1-.91*f);
  if(t>8.86&&t<9.57)fade(sin((t-8.86)*PI/.71),()=>at(x+150,y-104,1.25,-.24,()=>{
     p('M0 0L8 -65L22 -59L11 2ZM26 10L63 -29L72 -16L33 18Z','#ffe089',ink,4)
  }));
  fade(sm((t-11)/.2),()=>rect('#c4fbff'))
 } else {
  let intro=sm((t-11.2)/3.2),b=t-14.4,q=T*b/6.4,loop=sin(q),a=cos(q);
  sky(loop,220+62*loop+210*(intro-1));world(loop);
  stone(1140+25*a,150+10*loop,.58,.16*loop);
  stone(1208+31*a,180+13*loop,.22,-.26*loop);
  stone(1000+28*loop,410+14*a,.32,loop*.35);
  let x=782+28*loop+361*(1-intro),y=253+16*a+47*(1-intro);
  for(let i=0;i<14;i++){let v=(i/14+q*2/T+10)%1;fade((1-v)*.75,()=>spark(x+64+v*255,y+112+v*147+16*cos(i*7),2+i%5,'#ffe394'))}
  pod(x,y,.83+.11*intro+.016*loop,-.50+.07*loop,t,'idle_loop',Math.round(30*b),.29+.05*loop,b>=0&&b%6.4<1.6?(b%6.4)/1.6:0);
  title(t);fade(1-sm((t-11.2)/.35),()=>rect('#c4fbff'))
 }
 rect(rad(640,360,772,'#10132f00','#10132f00','#06091d89'))
}
(async()=>{
 rig=await load('pudding_princess_slime');
 if(test){for(let n of [1,3.3,4.8,5.65,6.96,8.13,9.16,10.7,12,14.4,16,19]){render(n);fs.writeFileSync('../shot'+n+'.jpg',cv.toBuffer('image/jpeg',89))}return}
 const ff=spawn(process.env.FFMPEG,['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-video_size',W+'x'+H,'-framerate','30','-i','-','-c:v','libx264','-preset','veryfast','-crf','14','-pix_fmt','yuv420p','-threads','5',english?'../master-en.mp4':'../master.mp4'],{stdio:['pipe','inherit','inherit']});
 for(let j=0;j<624;j++){render(j/30);if(!ff.stdin.write(cv.data()))await once(ff.stdin,'drain');if(j%120==0)console.log('frame',j)}
 ff.stdin.end();process.exitCode=(await once(ff,'exit'))[0]
})().catch(e=>{console.error(e);process.exitCode=1})
