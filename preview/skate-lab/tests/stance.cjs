const test=require('node:test'),assert=require('node:assert/strict'),vm=require('node:vm'),fs=require('node:fs'),path=require('node:path');
// Substitute branded, asymmetric geometry in this test only. The shipped asset
// never carries markers, and camera coordinates do not enter these assertions.
const fixture={
  body:{vertices:[[.28,1,.15],[-.28,1,.15],[0,1,.30]],faces:[['body',0,1,2]]},
  left:{vertices:[[0,0,0],[0,0,.2],[.08,0,0]],faces:[['left',0,1,2]]},
  right:{vertices:[[0,0,0],[0,0,.2],[.08,0,0]],faces:[['right',0,1,2]]}
};
const ctx=vm.createContext({commuterMesh:fixture});
vm.runInContext(fs.readFileSync(path.join(__dirname,'../src/commuter.js'),'utf8'),ctx);
function pose(extra={}) {
 const out={};
 ctx.drawCommuter((p,label)=>{out[label]=p},(u,y,w)=>[u,y,w],{frontFoot:[.238,.044,.016],rearFoot:[-.24,.048,.012],...extra});
 return out;
}
test('regular: anatomical left under positive nose and anatomical right on tail at rest and landing',()=>{
 for(const extra of [{},{tuck:.13},{slopePitch:.25}]){
  const p=pose(extra);
  assert(p.left[0][0]>.19 && p.right[0][0]<-.19);
  assert(p.left[1][2]>p.left[0][2] && p.right[1][2]>p.right[0][2]);
  assert(p.body[0][0]>p.body[1][0] && p.body[2][2]>0);
 }
});
test('push: anatomical right sweeps beyond tail while chest and toes open toward travel',()=>{
 const idle=pose(), pushing=pose({pushTurn:1,pushLean:1,frontFootYaw:.48,rearFootYaw:1.34,rearFoot:[-.5,-.065,.26]});
 assert.equal(pushing.left[0][0],idle.left[0][0]);
 assert(pushing.right[0][0]<-.4 && pushing.right[0][2]>.2);
 assert(pushing.right[1][0]>pushing.right[0][0]);
 assert(pushing.body[2][0]>idle.body[2][0]);
});
