const fs=require('node:fs');
const b=fs.readFileSync('../anomaly-en.mjpg');
function i32(n){const buf=Buffer.alloc(4);buf.writeInt32LE(n);return buf}
const frames=[i32(0x31445550),i32(624),i32(30),i32(432)];
let i=0;
while(i<b.length){
 if(b[i]!==255 || b[i+1]!==216)throw Error('Missing SOI');
 const end=b.indexOf(Buffer.from([255,217]),i+2);
 if(end<0 || end+2-i>4000000)throw Error('Invalid JPEG');
 frames.push(i32(end+2-i),b.subarray(i,end+2));i=end+2;
}
if(frames.length!==4+2*624)throw Error('Wrong frame count');
fs.writeFileSync('mod/movies/Anomaly_en.frames',Buffer.concat(frames));
console.log('Packed 624 frames, loop starts at 432');
