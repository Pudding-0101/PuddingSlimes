const fs=require('node:fs'),path=require('node:path'),{loadImage}=require('@napi-rs/canvas');
const dest=process.env.SLIME_ART || path.resolve(__dirname,'../delivery');
// Standalone decoder. Only the shipped binary triplets are read by the player.
function decode(build,anim){
 function view(b){
  let d=new DataView(b.buffer,b.byteOffset,b.length),i=0;
  const uint=()=>{let n=d.getUint32(i,true);i+=4;return n},float=()=>{let n=d.getFloat32(i,true);i+=4;return n};
  const skip=n=>{i+=n},str=n=>{if(n==null)n=uint();let s=new TextDecoder().decode(b.subarray(i,i+n));skip(n);return s};
  return {uint,float,skip,str,seek:n=>{i=n},tell:()=>i}
 }
 const b=view(build),a=view(anim);
 if(b.str(4)!=='BILD'||b.uint()!==10||a.str(4)!=='ANIM'||a.uint()!==5)throw Error('KAnim version');
 const ns=b.uint();b.skip(4);const id=b.str(),art=new Map(),clips=new Map();
 for(let i=0;i<ns;i++){
  const key=b.uint();b.skip(12);const n=b.uint(),seq=[];art.set(key,seq);
  for(let j=0;j<n;j++){
   b.skip(12);let [x,y,w,h,l,t,r,d]=Array.from({length:8},b.float);
   seq.push({x,y,w,h,l,t,r,d})
  }
 }
 const count=b.uint();for(let i=0;i<count;i++){const k=b.uint(),s=b.str();art.get(k).name=s}
 a.skip(8);const nc=a.uint();
 for(let i=0;i<nc;i++){
  const name=a.str();a.skip(4);const fps=a.float(),n=a.uint(),off=[];
  for(let j=0;j<n;j++){a.skip(16);off.push(a.tell());a.skip(a.uint()*60)}
  clips.set(name,{name,fps,n,off})
 }
 function frame(name,j){
  const clip=clips.get(name);if(!clip)throw Error('No clip '+name);
  a.seek(clip.off[(j%clip.n+clip.n)%clip.n]);
  let parts=[],n=a.uint();
  for(let i=0;i<n;i++){
   const seq=art.get(a.uint()),s=seq[a.uint()];a.skip(8);
   const alpha=a.float();a.skip(12);const m=Array.from({length:6},a.float);a.skip(4);
   if(alpha>0)parts.push({name:seq.name,s,m,alpha})
  }
  return parts.reverse()
 }
 return {id,clips,art,frame}
}
function draw(ctx,rig,clip,index,x,y,scale=1,flip=false,egg=null,level=5){
 ctx.save();ctx.translate(x,y);ctx.scale(scale*(flip?-1:1),scale);
 for(let part of rig.frame(clip,index)){
  if(part.name.startsWith('scale_')&&Number(part.name.slice(6))>=level)continue;
  let {s,m,alpha}=part,im=rig.im;
  if(part.name==='snapto_egg'&&egg){im=egg.im;s=egg.egg}
  const {width:W,height:H}=im;
  ctx.save();ctx.transform(...m);ctx.globalAlpha*=alpha;
  ctx.drawImage(im,s.l*W,s.t*H,(s.r-s.l)*W,(s.d-s.t)*H,s.x-s.w/2,s.y-s.h/2,s.w,s.h);ctx.restore()
 }
 ctx.restore()
}
const raw=(id,suffix)=>fs.readFileSync(path.join(dest,'anim/assets',id,id+suffix));
async function load(id){
 let d=decode(raw(id,'_build.bytes'),raw(id,'_anim.bytes'));d.im=await loadImage(raw(id,'_0.png'));
 d.egg=[...d.art.values()].find(s=>s.name==='egg01')?.[0];return d
}
module.exports={load,draw,decode,dest,raw};

