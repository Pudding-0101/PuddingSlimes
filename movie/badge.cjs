const {createCanvas,Path2D}=require('@napi-rs/canvas'),fs=require('fs');
let cv=createCanvas(256,256),c=cv.getContext('2d')
function p(d){c.fillStyle='white';c.fill(new Path2D(d))}
function e(x,y,w,h){c.beginPath();c.ellipse(x,y,w,h,0,0,2*Math.PI);c.fill()}
function crown(x,y,s,a){
 c.save();c.translate(x,y);c.rotate(a);c.scale(s,s);
 p('M-35 -29L-16 -13L0 -35L16 -13L35 -29L28 -1Q0 -9 -28 -1Z')
 for(let i of [-1,0,1])e(35*i,i?-29:-35,5,5)
 c.restore()
}
function smile(x,y,s){
 c.save();c.globalCompositeOperation='destination-out';c.translate(x,y);c.scale(s,s)
 c.lineWidth=7;c.lineCap='round';c.stroke(new Path2D("M-30 0 Q-24 -13 -18 0 M18 0 Q24 -13 30 0"))
 p("M-12 6 Q0 10 12 6Q0 36 -12 6");c.restore()
}
p('M146 57 C97 20 143 0 149 23 C164 0 197 24 146 57Z')
p('M49 215C-3 215 18 79 92 79 C138 79 173 140 166 192 Q165 218 130 215Z')
smile(94,141,1.1);crown(75,71,.92,-.36)
let kid=new Path2D('M146 219C112 219 129 132 180 132 C226 132 262 219 211 219Z')
c.lineWidth=18;c.globalCompositeOperation='destination-out';c.stroke(kid);c.globalCompositeOperation='source-over';c.fill(kid)
smile(180,178,.78);crown(195,124,.74,.32)
fs.writeFileSync('mod/PuddingReunion.png',cv.toBuffer('image/png'))
