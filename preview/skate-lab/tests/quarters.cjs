const assert=require('node:assert/strict');
const test=require('node:test');
const C=require('../src/core.js'),park=require('../park.json');
for(const q of park.quarters){
  const end=q.dir>0?'north':'south';
  const run=v=>Object.assign(C.newSession(park),{x:q.x,z:q.toe-.4*q.dir,yaw:q.dir>0?0:Math.PI,v});
  test(end+' quarter has a continuous toe, steep lip, and passive rollback',()=>{
    const zero=C.quarterProfile(q,0),lip=C.quarterProfile(q,C.quarterLength(q));
    assert.deepEqual(zero,{h:0,slope:0});assert.ok(lip.h>2.4&&lip.slope>4);
    const s=run(4);
    let peak=0,entered=false;
    for(let i=0;i<500;i++){
      C.tick(s,{},park);
      assert.notEqual(s.mode,'bail');assert.equal(s.quarterAir,null);
      entered ||= s.y>.01;peak=Math.max(peak,s.y);
      if(entered&&(s.z-q.toe)*q.dir<0)break;
    }
    assert.ok(peak>.5&&peak<lip.h);assert.ok((s.z-q.toe)*q.dir<0&&s.v>2);
    assert.ok(Math.cos(s.yaw)*q.dir<0);
  });
  test(end+' quarter launches at speed and re-enters without crossing bounds',()=>{
    const s=run(C.defaults.maxSpeed);
    let launched=false, returned=false, peak=0;
    for(let i=0;i<650;i++){
      C.tick(s,{},park);peak=Math.max(peak,s.y);
      assert.notEqual(s.mode,'bail');
      assert.ok(s.z>=park.bounds.minZ&&s.z<=park.bounds.maxZ);
      if(s.quarterAir)launched=true;
      if(launched&&!s.quarterAir&&s.mode==='roll')returned=true;
      if(returned&&(s.z-q.toe)*q.dir<0)break;
    }
    assert.ok(launched&&returned);
    assert.ok(peak>C.quarterProfile(q,C.quarterLength(q)).h+.25);
    assert.ok((s.z-q.toe)*q.dir<0&&s.v>3);
  });
}
