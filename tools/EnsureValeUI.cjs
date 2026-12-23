// Preserve all world symbols and frames. The native item picker looks up the
// BILD symbol named ui, even for banks with a correctly named ANIM clip.
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const u=v=>{let b=Buffer.alloc(4);b.writeUInt32LE(v);return b};
const hash=s=>{let h=0;for(const c of s)h=(Math.imul(h,65599)+c.charCodeAt(0))>>>0;return h};
for(const [bank,source] of Object.entries({lemon:'fruit',lemon_tree:'treeicon',lemon_tree_seed:'seed',plant_fiber:'fiber',puffpod_seed:'seed'})){
 const id='pudding_'+bank;
 const file=path.join(__dirname,'../mod/anim/assets',id,id+'_build.bytes');
 const b=fs.readFileSync(file),read=i=>b.readUInt32LE(i);
 assert.equal(read(4),10);const n=read(8);
 let off=20+read(16),entry,ui;
 for(let i=0;i<n;i++){
   const k=read(off),end=off+20+44*read(off+16);
   if(k===hash(source))entry=b.subarray(off,end);
   if(k===hash('ui'))ui=b.subarray(off,end);
   off=end;
 }
 assert(entry);assert.equal(entry.length,64);
 const extra=Buffer.concat([u(hash('ui')),u(hash('ui')),entry.subarray(8)]);
 if(ui){assert(ui.equals(extra));continue}
 assert.equal(read(off),n);
 const out=Buffer.concat([b.subarray(0,8),u(n+1),u(read(12)+1),b.subarray(16,off),extra,
   u(n+1),b.subarray(off+4),u(hash('ui')),u(2),Buffer.from('ui')]);
 fs.writeFileSync(file,out);
 console.log(id,source,'-> ui');
}