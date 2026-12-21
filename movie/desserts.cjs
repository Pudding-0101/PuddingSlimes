// Run with the local picture animation source directory as the first argument.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const art=path.resolve(process.argv[2]),dest=path.resolve(__dirname,'../mod/desserts');
const {Bank}=require(path.join(art,'kanim.cjs'));
const {path:P,oval:O,gradient:G,ink}=require(path.join(art,'art.cjs'));
const {decode,draw}=require(path.join(art,'read.cjs'));
const {createCanvas,loadImage}=require(require.resolve('@napi-rs/canvas',{paths:[art]}));
function paint(c,k){
 if(k==='caramelgel'){
  function blob(x,y,t){
   c.save();c.translate(x,y);c.scale(t,t);
   P(c,'M-31 4C-23 -2 -31 -19 -14 -23C0 -27 12 -21 18 -12C25 -3 39 -5 39 7C41 18 26 22 11 20C-9 18 -15 23 -28 18Q-41 12 -31 4Z',G(c,[0,-21,0,18],[[0,'#ffb139'],[.55,'#ce6209'],[1,'#973825']]),ink,4.4);
   P(c,'M-27 6Q-16 -1 -7 4T18 7Q11 14 0 11Q-21 8 -27 6Z','#fda52a');
   O(c,-10,-13,10,3.8,'#ffe5a9',-.38);O(c,4,-14,3,2.5,'#fff3c2');c.restore()
  }
  blob(14,-2,.9);blob(-13,17,1.07);blob(37,32,.35);return
 }
 const syrup=k==='caramel';
 O(c,0,29,52,14,'#98adc9',0,ink,3.8);O(c,0,26,49,11,'#fdf3dc',0,'#64423b',1.7);
 P(c,'M-38 19L-28 -20C-25 -32 23 -32 27 -21L38 19C40 34 -39 34 -38 19Z',G(c,[0,-22,0,30],[[0,'#fff5c5'],[.73,'#ffde97'],[1,'#eea032']]),ink,4);
 P(c,'M-19 -9L-24 11',null,'#fff9dd',5);P(c,'M21 -10L26 13',null,'#d983264c',5);
 if(syrup){
  P(c,'M-30 -18Q-32 -8 -24 -11Q-13 -16 -10 -7Q-4 2 0 -7Q3 -14 11 -10C19 -8 12 6 21 6C29 6 22 -10 29 -14Q34 -29 3 -30Q-30 -31 -30 -18Z','#b2530d','#582225',3);
  O(c,0,-21,26,7,'#cd681c');O(c,-10,-23,10,2.9,'#ffbd60',-.15);O(c,6,-24,3.3,2,'#ffdb94')
 }else{
  O(c,0,-20,27,8,'#ffe89c',0,'#8e4f23',2);
  O(c,-6,-22,13,3.5,'#fff9dc',-.12);O(c,11,-23,3,2,'#fff9dc')
 }
}
(async()=>{
 const panel=createCanvas(540,166),ctx=panel.getContext('2d');
 ctx.fillStyle='#e6eff2';ctx.fillRect(0,0,540,166);ctx.fillStyle='#c8dce6';ctx.fillRect(0,142,540,24);
 for(const [j,k] of ['custard','caramel','caramelgel'].entries()){
  const id='pudding_item_'+k,bank=new Bank();
  const ui=bank.art('ui',116,100,c=>paint(c,k),1.7),obj=bank.art('object',116,100,c=>paint(c,k),1.6);
  const offset=k==='caramelgel'?50:60;
  const rgba=obj.im.getContext('2d').getImageData(0,0,obj.W,obj.H).data;
  let last=obj.W*obj.H-1;
  while(last>=0&&rgba[last*4+3]<128)last--;
  const baseline=((Math.floor(last/obj.W)+1)/obj.H-.5)*obj.h;
  bank.clip('object',1,10,()=>[{s:obj,m:[1,0,0,1,0,offset-baseline],alpha:1}]);
  bank.clip('ui',1,10,()=>[{s:ui,m:[1,0,0,1,0,-44],alpha:1}]);
  for(const name of 'idle idle_loop off on single stack stored stacked food full'.split(' '))bank.alias(name,'object');
  bank.write(dest,id);
  const raw=s=>fs.readFileSync(path.join(dest,id,id+s)),rig=decode(raw('_build.bytes'),raw('_anim.bytes'));
  rig.im=await loadImage(raw('_0.png'));
  assert(Math.abs(rig.frame('object',0)[0].m[5]+baseline-offset)<.01);
  draw(ctx,rig,'object',0,90+180*j,142-1.26*offset,1.26);
 }
 fs.writeFileSync(path.resolve(__dirname,'../../desserts.png'),panel.toBuffer('image/png'));
})().catch(e=>{console.error(e);process.exitCode=1})
