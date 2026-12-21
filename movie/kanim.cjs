// ONI KGlobalAnimParser BILD 10 / ANIM 5. Model space is in 200 units per tile, +Y down.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const hash=s=>{let h=0;for(let c of s.toLowerCase())h=(Math.imul(h,65599)+c.charCodeAt(0))>>>0;return h};
class Bin{
 constructor(magic){this.b=Buffer.alloc(32768);this.p=4;this.b.write(magic);this.strings=new Map()}
 grow(n){if(this.p+n>this.b.length){let b=Buffer.alloc(this.b.length*2+n);this.b.copy(b);this.b=b}}
 i(...a){this.grow(4*a.length);for(const n of a){this.b.writeUInt32LE(n>>>0,this.p);this.p+=4}return this}
 f(...a){this.grow(4*a.length);for(const n of a){if(!Number.isFinite(n))throw Error('Invalid KAnim number');this.b.writeFloatLE(n,this.p);this.p+=4}return this}
 str(s){let n=Buffer.byteLength(s);this.i(n);this.grow(n);this.b.write(s,this.p);this.p+=n;return this}
 h(s){let v=hash(s);if(this.strings.has(v))assert.equal(this.strings.get(v),s);this.strings.set(v,s);return this.i(v)}
 end(){this.i(this.strings.size);for(const [key,name] of this.strings)this.i(key).str(name);return this.b.subarray(0,this.p)}
}
class Bank{
 constructor(){this.symbols=new Map();this.sprites=[];this.clips=new Map()}
 art(name,w,h,paint,density=1.08){
  let a=this.symbols.get(name)||[];this.symbols.set(name,a);
  let W=Math.ceil(w*density),H=Math.ceil(h*density),im=createCanvas(W,H),c=im.getContext('2d');
  c.translate(W/2,H/2);c.scale(W/w,H/h);
  c.lineCap=c.lineJoin='round';paint(c);
  let ref={name,idx:a.length,w,h,W,H,im};this.sprites.push(ref);a.push(ref);return ref
 }
 pack(){
  let ss=[...this.sprites].sort((a,b)=>b.H-a.H||b.W-a.W);
  const margin=4;
  for(let [W,H] of [[256,256],[512,256],[512,512],[1024,512],[1024,1024],[2048,1024]]){
   const skyline=new Uint16Array(W);let ok=true;
   for(const s of ss){
    const w=s.W+margin*2,h=s.H+margin*2;
    let best=H+1,left=0;
    for(let i=0;i<=W-w;i++){
     if(i!==0&&skyline[i]===skyline[i-1])continue;
     let y=0;for(let j=i;j<i+w&&y<best;j++)y=Math.max(y,skyline[j]);
     if(y<best){best=y;left=i}
    }
    if(best+h>H){ok=false;break}
    s.x=left+margin;s.y=best+margin;skyline.fill(best+h,left,left+w)
   }
   if(!ok)continue;
   const atlas=createCanvas(W,H),ctx=atlas.getContext('2d');
   for(const s of ss){
    ctx.drawImage(s.im,s.x,s.y);
    s.uv=[s.x/W,s.y/H,(s.x+s.W)/W,(s.y+s.H)/H];
   }
   return atlas
  }throw Error('Atlas overflow')
 }
 clip(name,n,rate,fn){
  assert(!this.clips.has(name),name);assert(n>0&&rate>0);
  const frames=Array.from({length:n},(_,i)=>fn(i,n));this.clips.set(name,{frames,rate,fn});
 }
 matchTiming(reference){
  for(const [name,[n,rate]] of Object.entries(reference)){
   // The design specifies a two-second collapse regardless of creature age.
   if(name==='death'||!this.clips.has(name))continue;
   const clip=this.clips.get(name);
   if(clip.frames.length===n&&clip.rate===rate)continue;
   const {fn}=clip;
   this.clips.set(name,{fn,frames:Array.from({length:n},(_,i)=>fn(i,n)),rate})
  }
 }
 alias(name,source){assert(this.clips.has(source),source);if(!this.clips.has(name))this.clips.set(name,this.clips.get(source))}
 write(target,id){
  const atlas=this.template?require('./slot-pack.cjs').packTemplate(this,id,this.template):this.pack(),b=new Bin('BILD'),a=new Bin('ANIM');
  b.i(10,this.symbols.size,this.sprites.length).str(id);
  for(const [name,ss] of this.symbols){
   b.h(name).h(name).i(0,name.startsWith('snapto_')?4:0,ss.length);
   for(const s of ss)b.i(s.idx,1,0).f(s.cx||0,s.cy||0,s.w,s.h,...s.uv);
  }
  let nf=0,ne=0,peak=0;const table={};
  for(const [name,c] of this.clips){
   const n=c.frames.length;nf+=n;table[name]=[n,c.rate];
   for(const fr of c.frames){ne+=fr.length;peak=Math.max(peak,fr.length)}
  }
  a.i(5,ne,nf,this.clips.size);
  for(const [name,c] of this.clips){
   a.str(name).h('creature').f(c.rate).i(c.frames.length);
   for(const fr of c.frames){
    let l=Infinity,t=Infinity,r=-Infinity,b=-Infinity;
    for(const {s,m:[A,B,C,D,x,y],alpha} of fr){
     if(!alpha)continue;
     const X=x+A*(s.cx||0)+C*(s.cy||0),Y=y+B*(s.cx||0)+D*(s.cy||0);
     let w=(Math.abs(A)*s.w+Math.abs(C)*s.h)/2,h=(Math.abs(B)*s.w+Math.abs(D)*s.h)/2;
     l=Math.min(l,X-w);r=Math.max(r,X+w);t=Math.min(t,Y-h);b=Math.max(b,Y+h)
    }
    a.f((l+r)/2,(t+b)/2,r-l,b-t).i(fr.length);
    // Klei stores the foremost element first. Authoring code emits back to front.
    for(let k=fr.length-1;k>=0;k--){
     const {s,m,alpha,layer}=fr[k];
     a.h(s.name).i(s.idx).h(layer||s.name).i(0).f(alpha,1,1,1,...m,0)
    }
   }
  }
  a.i(peak);const anim=a.end(),build=b.end();
  const folder=path.join(target,id);fs.mkdirSync(folder,{recursive:true});
  for(const [suffix,buf] of [['_0.png',atlas.toBuffer('image/png')],['_build.bytes',build],['_anim.bytes',anim]]){
    const dest=path.join(folder,id+suffix);fs.writeFileSync(dest+'.tmp',buf);fs.renameSync(dest+'.tmp',dest);
  }
  return {key:id+'_kanim',atlas:[atlas.width,atlas.height],symbols:[...this.symbols.keys()],peak,frames:nf,elements:ne,clips:table}
 }
}
module.exports={Bank,hash};
