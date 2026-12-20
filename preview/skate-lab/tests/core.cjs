const {test}=require('node:test'),assert=require('node:assert/strict'),C=require('../src/core.js'),park=require('../park.json');
test('held K then fast I is Ollie; late flick is not',()=>{
 const g=C.gesture();assert.equal(C.sampleStick(g,0,1,0),'');C.sampleStick(g,0,1,1.7);
 C.sampleStick(g,0,0,1.72);assert.equal(C.sampleStick(g,0,-1,1.81),'Ollie');
 C.sampleStick(g,0,0,1.84);C.sampleStick(g,0,1,2);C.sampleStick(g,0,0,2.01);assert.equal(C.sampleStick(g,0,-1,2.4),'');
});
test('diagonal goes to kickflip and opposite diagonal to heelflip',()=>{
 for(const [x,expected] of [[.8,'Kickflip'],[-.8,'Heelflip']]){
  const g=C.gesture(); C.sampleStick(g,0,1,0);assert.equal(C.sampleStick(g,x,-.58,.08),expected);
 }
});
test('a held forward axis can load a Nollie',()=>{
 const g=C.gesture();C.sampleStick(g,0,-1,0);C.sampleStick(g,0,-1,.1);
 assert.equal(C.sampleStick(g,0,1,.12),'Nollie');
});
test('playable demo line catches one ledge, pops out and lands cleanly',()=>{
 const s=C.newSession(park);let up=false,out=false,peak=0,locked=0,prev='roll';
 for(let i=0;i<1320;i++){
  let a={push:s.z<3.18};
  if(!up&&s.z>=3.62){up=true;a.pop='Kickflip';}
  if(!out&&s.mode==='grind'&&s.z>9.65){out=true;a.pop='Ollie';}
  C.tick(s,a,park);if(s.mode==='grind'&&prev!=='grind')locked++;prev=s.mode;peak=Math.max(peak,s.y);
  if(s.line.includes('grind'))break;
 }
 assert(up&&out);assert.equal(locked,1);assert.match(s.line,/Kickflip.+50–50 grind.+Ollie/);assert.equal(s.mode,'roll');assert(peak>.50);
});
test('steering, braking and marker-reset are independent',()=>{
 const s=C.newSession(park);
 for(let i=0;i<65;i++)C.tick(s,{push:true,steer:.6},park);
 assert(s.x>.1&&s.z>park.spawn.z&&s.v>.1);
 C.tick(s,{marker:true},park);const m={...s.mark};
 for(let i=0;i<80;i++)C.tick(s,{brake:true},park);
 assert.equal(s.v,0);C.tick(s,{reset:true},park);assert.equal(s.x,m.x);assert.equal(s.z,m.z);assert.equal(s.yaw,m.yaw);
});
test('missed obstacle goes to bail and resets',()=>{
 let s=C.newSession(park);s.x=park.ledge.x;s.z=park.ledge.start-.1;s.v=4;
 for(let i=0;i<10;i++)C.tick(s,{},park);assert.equal(s.mode,'bail');
 for(let i=0;i<150;i++)C.tick(s,{},park);assert.equal(s.mode,'roll');assert.equal(s.z,park.spawn.z);
});
test('ramp modifies ride height; trajectory stays finite and in bounds',()=>{
 const s=C.newSession(park);s.x=park.ramp.x;s.z=park.ramp.start;s.v=3;
 for(let i=0;i<65;i++)C.tick(s,{},park);
 assert(s.y>.16&&s.y<park.ramp.height);assert([s.v,s.x,s.y,s.z].every(Number.isFinite));
});
test('advanced flips use distinct rotations and bank exactly once',()=>{
 const controls={'Tre flip':[1,1,220],'Laser flip':[-1,-1,240],Hardflip:[-1,1,160]};
 for (const [name,[yaw,roll,score]] of Object.entries(controls)){
  let r=C.boardRotation(name,.15),m=C.boardRotation(name,.15,-1);
  assert.equal(Math.sign(r.yaw),yaw);assert.equal(Math.sign(r.roll),roll);
  assert.equal(m.yaw,-r.yaw);assert.equal(m.roll,-r.roll);
  assert.equal(r.pitch>0,name==='Hardflip');assert.equal(r.done,false);
  const s=C.newSession(park);C.tick(s,{pop:name},park);
  for(let i=0;i<180;i++) C.tick(s,{},park);
  assert.equal(s.line,name);assert.equal(s.score,score);assert.equal(s.best,score);
  assert(s.eventId<=2);assert.equal(s.mode,'roll');
 }
});
