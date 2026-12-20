const assert=require('node:assert/strict');
const test=require('node:test');
const core=require('../src/core.js'),park=require('../park.json');
const sample=(location)=>Object.assign(core.newSession(park),location);
test('both rail lanes physically catch, carry, and score a grind',()=>{
  for(const r of park.rails){
    const s=sample({x:r.x,z:r.start+1,mode:'air',y:r.height+.02,vy:-2,v:4,air:.35,chain:['Ollie']});
    for(let i=0;i<10&&s.mode!=='grind';i++)core.tick(s,{},park);
    assert.equal(s.mode,'grind');assert.equal(s.y,r.height);
    for(let i=0;i<30;i++)core.tick(s,{},park);
    core.tick(s,{pop:'Ollie'},park);
    assert.equal(s.mode,'air');
    for(let i=0;i<120&&s.mode==='air';i++)core.tick(s,{steer:1},park);
    assert.equal(s.mode,'roll');assert.match(s.line,/50–50 grind/);
  }
});
test('a frontal hit on a rail post bails',()=>{
  const r=park.rails[0], s=sample({x:r.x,z:r.start+.05,v:4});
  for(let i=0;i<20&&s.mode==='roll';i++)core.tick(s,{},park);
  assert.equal(s.mode,'bail');
});
test('bank rolls up and down without a snap; stairs provide a genuine drop',()=>{
  const b=park.ramp, s=sample({x:b.x,z:b.start-.05,v:5});
  let peak=0;
  for(let i=0;i<280;i++){core.tick(s,{push:true},park);peak=Math.max(s.y,peak);if(s.z>b.runout+.25)break;}
  assert.ok(peak>b.height-.04);assert.equal(s.y,0);assert.equal(s.mode,'roll');
  const a=park.stairs, st=sample({x:a.x,z:a.lip-.02,v:5,y:a.height});
  core.tick(st,{},park);assert.equal(st.mode,'air');assert.equal(st.y,a.height);
  const up=sample({x:a.x,z:a.lip-.05,v:5,y:a.height});
  core.tick(up,{pop:'Ollie'},park);
  for(let i=0;i<120&&up.mode==='air';i++)core.tick(up,{},park);
  assert.equal(up.mode,'roll');assert.ok(up.z>a.end);assert.equal(up.line,'Ollie');
});
