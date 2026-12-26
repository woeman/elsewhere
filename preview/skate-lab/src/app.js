(() => {
'use strict';
const C=window.SkateCore, base=window.SkatePark, clone=p=>JSON.parse(JSON.stringify(p));
const $=s=>document.querySelector(s), cvs=$('#view'), ctx=cvs.getContext('2d',{alpha:false});
const park=clone(base), t={...C.defaults}, press=new Set(), held=new Set(); let s=C.newSession(park),g=C.gesture();
let started=false,side=false,sound=false,paused=false,queued='',reset=false,marker=false,last=0,acc=0,seed=0,prior=[],usePad=false,demo=null,blendCam=null,frozen=false;const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
const labels={'air':'AIR','roll':'ROLL','bail':'BAIL','grind':'LOCKED'};
const guide=$('#guide'),panel=$('#panel'); const key=e=>e.key.toLowerCase();
try{const saved=JSON.parse(localStorage.getItem('side-on-v1')||'null');if(saved){[['catchWidth',.18,.8],['flickWindow',.09,.38],['turnRate',1.1,3.3]].forEach(([k,lo,hi])=>{if(Number.isFinite(saved[k]))t[k]=C.clamp(saved[k],lo,hi);});if(Number.isFinite(saved.ledgeX))park.ledge.x=C.clamp(saved.ledgeX,.2,3);}}catch{}
function save(){ try{ localStorage.setItem('side-on-v1',JSON.stringify({...t,ledgeX:park.ledge.x}));}catch{}}
function start(){started=true;frozen=false;guide.hidden=true;paused=false;panel.hidden=true;$('#settings').setAttribute('aria-expanded','false');}
function touched(){demo=null;usePad=false;if(!started)start();}
function demoStart(){start();s=C.newSession(park);s.x=C.edge(park)-Math.min(C.edge(base)-base.spawn.x,t.catchWidth*.75);s.mark.x=s.x;g=C.gesture();demo={pop:false,out:false,start:s.time,done:false};blendCam=null;}
function pipeStart(index){
 const q=park.quarters?.[index];if(!q)return;
 start();touched();const best=s.best;
 s=C.newSession(park);s.best=best;g=C.gesture();blendCam=null;
 s.mark={x:q.x,z:q.toe-q.dir*(index===0?5.1:3.2),yaw:q.dir===1?0:Math.PI};
 Object.assign(s,s.mark);s.y=C.surface(park,s.x,s.z);
}
$('#northPipe').onclick=()=>pipeStart(1);$('#southPipe').onclick=()=>pipeStart(0);
$('#start').onclick=()=>start();$('#demo').onclick=demoStart;$('#replay').onclick=demoStart;
function camera(){side=!side;blendCam=null;$('#viewBtn').textContent=side?'Chase camera':'Side camera';$('#viewBtn').setAttribute('aria-pressed',String(side));}
$('#viewBtn').onclick=camera;
function setup(show){paused=show;panel.hidden=!show;$('#settings').setAttribute('aria-expanded',String(show));if(show)$('#close').focus();else $('#settings').focus();}
$('#settings').onclick=()=>setup(!paused);$('#close').onclick=()=>setup(false);
$('#reset').onclick=()=>{touched();reset=true;};$('#mark').onclick=()=>{touched();marker=true;};
let ac=null;
function audio(){sound=!sound;$('#sound').textContent=sound?'Sound on':'Sound off';$('#sound').setAttribute('aria-pressed',String(sound)); if(sound){try{ac=ac||new (window.AudioContext||window.webkitAudioContext)();ac.resume();}catch{}}}
$('#sound').onclick=audio;
function playSound(evt){
 if(!sound||!ac||ac.state!=='running')return;
 const mode=evt==='Push'?[.065,220,.04] :evt==='Clean landing'?[.09,177,.13]:evt==='Bailed'?[.20,129,.11]:evt.includes('grind')?[.16,348,.08]:/ollie|flip/i.test(evt)?[.052,270,.08]:null;
 if(!mode)return;
 const [dur,f,vol]=mode, at=ac.currentTime;
 const b=ac.createBuffer(1,Math.ceil(dur*ac.sampleRate),ac.sampleRate), a=b.getChannelData(0);
 let r=0;for(let i=0;i<a.length;i++){r=.68*r+.32*(Math.random()*2-1);a[i]=r*(1-i/a.length);}
 const n=ac.createBufferSource(),gain=ac.createGain(), filter=ac.createBiquadFilter();
 n.buffer=b;filter.type='bandpass';filter.frequency.value=f;filter.Q.value=evt.includes('grind')?1.2:.48;
 gain.gain.setValueAtTime(vol,at);gain.gain.exponentialRampToValueAtTime(.001,at+dur);
 n.connect(filter).connect(gain).connect(ac.destination);n.start(at);
}
const tune=[['catchWidth','catchOut',' m'],['flickWindow','flickOut',' s'],['turnRate','turnOut',''],['ledgeX','ledgeOut',' m']];
function refresh(){
 for(const [k,o,unit] of tune){let v=k==='ledgeX'?park.ledge.x:t[k];$('#'+k).value=v;$('#'+o).value=v.toFixed(2)+unit;}
}
for(const [k,o,unit] of tune)$('#'+k).oninput=e=>{const n=Number(e.target.value);if(k==='ledgeX')park.ledge.x=n;else t[k]=n;$('#'+o).value=n.toFixed(2)+unit;save();};
$('#restore').onclick=()=>{Object.assign(t,C.defaults);park.ledge.x=base.ledge.x;refresh();save();};
$('#export').onclick=()=>{const result={park,tuning:t};const href=URL.createObjectURL(new Blob([JSON.stringify(result,null,2)],{type:'application/json'}));const a=document.createElement('a');a.href=href;a.download='Skate-Lab-Park-and-Tuning.json';a.click();setTimeout(()=>URL.revokeObjectURL(href),2000);};
refresh();
const playkeys=new Set(Array.from('wasdijkl;rfhtpc ').concat(['arrowleft','arrowright','arrowup','arrowdown']));
window.addEventListener('keydown',e=>{
 const k=key(e);if(e.altKey||e.ctrlKey||e.metaKey||e.target.tagName==='INPUT'||e.target.tagName==='BUTTON'&&k===' ')return;
 if(k==='escape'){e.preventDefault();setup(!paused);return;}
 if(!playkeys.has(k))return;
 e.preventDefault();if(paused)return;
 touched();press.add(k);
 if(!e.repeat){
   // Store both phases, even if a keyup and keydown arrive between fixed steps.
   if(['i','j','k',';'].includes(k)){const v=axes(false);const a=C.sampleStick(g,v.rx,v.ry,s.time,t);if(a)queued=a;}
   if(k===' ')queued='Ollie';if(k==='f')queued='Kickflip';if(k==='t')queued='Tre flip';if(k==='l')queued='Laser flip';if(k==='h')queued='Hardflip';
   if(k==='r')reset=true;if(k==='p')marker=true;if(k==='c')camera();
 }
});
window.addEventListener('keyup',e=>press.delete(key(e)));window.addEventListener('blur',()=>{press.clear();held.clear();if(started&&!demo)frozen=true;});window.addEventListener('focus',()=>{frozen=false;last=0;});
document.querySelectorAll('[data-hold]').forEach(b=>{const action=b.dataset.hold;b.onpointerdown=e=>{b.setPointerCapture(e.pointerId);touched();held.add(action);};for(const ev of ['pointerup','pointercancel','lostpointercapture'])b.addEventListener(ev,()=>held.delete(action));});
document.querySelectorAll('[data-pop]').forEach(b=>b.onclick=()=>{touched();queued=b.dataset.pop;});
const has=(...args)=>args.some(k=>press.has(k));
function axes(checkGamepad=true){
 if(checkGamepad){
   const pad=Array.from(navigator.getGamepads?.()||[]).find(p=>p?.mapping==='standard');
   if(pad){
     const b=i=>!!pad.buttons[i]?.pressed, ax=(i)=>pad.axes[i]||0, center=(x)=>Math.abs(x)<.13?0:x;
     const move=(b(0)||b(1)||b(2)||b(4)||Math.max(Math.abs(ax(0)),Math.abs(ax(2)),Math.abs(ax(3)))>.27);
     if(move){usePad=true;if(!paused&& !started)start();if(!paused)demo=null;}
     const go=b(4)&&b(10), mk=b(4)&&b(11);
     if(go&&!prior[0])reset=true;if(mk&&!prior[1])marker=true;prior=[go,mk];
     if(usePad)return {steer:center(ax(0)),push:b(0)||b(2),brake:b(1),rx:ax(2),ry:ax(3)};
   }else{prior=[];usePad=false;}
 }
 return {steer:+(has('d','arrowright')||held.has('right'))-+(has('a','arrowleft')||held.has('left')),
 push:has('w','arrowup')||held.has('push'),brake:has('s','arrowdown'),rx:+has(';')-(+has('j')),ry:+has('k')-(+has('i'))};
}
const mix=(a,b,t)=>a+(b-a)*t;
const V=(x,y,z)=>[x,y,z],add=(a,b)=>V(a[0]+b[0],a[1]+b[1],a[2]+b[2]),sub=(a,b)=>V(a[0]-b[0],a[1]-b[1],a[2]-b[2]),dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],cross=(a,b)=>V(a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]),mul=(a,b)=>V(a[0]*b,a[1]*b,a[2]*b),norm=a=>mul(a,1/(Math.hypot(...a)||1));
let W=1,H=1,cameraPos,F,R,U,lens,objects=[];
function resize(){const q=Math.min(2,window.devicePixelRatio||1);const w=Math.round(cvs.clientWidth*q),h=Math.round(cvs.clientHeight*q);if(w!==cvs.width||h!==cvs.height){cvs.width=w;cvs.height=h;}W=cvs.width;H=cvs.height;}
function cameraRig(){
 const f=V(Math.sin(s.yaw),0,Math.cos(s.yaw)),r=V(Math.cos(s.yaw),0,-Math.sin(s.yaw)),at=V(s.x,.18+s.y*.66,s.z);
 const portrait=W/H<.88;
 let eye=add(add(add(at,mul(f,side?-1.45:portrait?-7.4:-6.6)),mul(r,side?-7.3:portrait?-2.7:-4.45)),V(0,side?2.4:portrait?3.5:3.15,0));
 let target=add(add(at,mul(f,side?1.0:portrait?2.8:4)),V(0,.75,0));
 const pos=[...eye,...target]; if(!blendCam || reduced)blendCam=pos;else blendCam=blendCam.map((v,i)=>mix(v,pos[i],demo?.done ? .09 : .12));
 cameraPos=blendCam.slice(0,3);F=norm(sub(blendCam.slice(3),cameraPos));R=norm(cross(V(0,1,0),F)); U=cross(F,R); lens=Math.min(W*(portrait?.92:.86),H*1.23);
}
function transform(p){const v=sub(p,cameraPos);return [dot(v,R),dot(v,U),dot(v,F)];}
const p2=v=>[W*.5+v[0]*lens/v[2],H*.50-v[1]*lens/v[2],v[2]];
function clip(poly){
 let out=[];for(let i=0;i<poly.length;i++){const a=poly[i],b=poly[(i+1)%poly.length],ai=a[2]>.24,bi=b[2]>.24;if(ai)out.push(a); if(ai!==bi){const t=(.24-a[2])/(b[2]-a[2]);out.push([mix(a[0],b[0],t),mix(a[1],b[1],t),.24]);}}
 return out;
}
function drawPoly(poly,color,stroke){ctx.beginPath();poly.forEach((v,i)=>i?ctx.lineTo(v[0],v[1]):ctx.moveTo(v[0],v[1]));ctx.closePath();ctx.fillStyle=color;ctx.fill();if(stroke){ctx.strokeStyle=stroke;ctx.lineWidth=Math.max(1,W/1500);ctx.stroke();}}
function P(pts,color,stroke,layer=0){let a=clip(pts.map(transform)).map(p2);if(a.length<3)return;objects.push([a.reduce((q,v)=>q+v[2],0)/a.length+layer,()=>drawPoly(a,color,stroke)]);}
function line(a,b,col,width=1,depth=0){
 const aa=transform(a),bb=transform(b);
 if(aa[2]<.24||bb[2]<.24)return;const p=p2(aa),q=p2(bb);
 objects.push([(p[2]+q[2])*.5+depth,()=>{ctx.beginPath();ctx.moveTo(p[0],p[1]);ctx.lineTo(q[0],q[1]);ctx.strokeStyle=col;ctx.lineWidth=Math.max(1,lens*width/((p[2]+q[2])*.5));ctx.lineCap='round';ctx.stroke();}]);
}
function orb(v,r,fill,outer){
 const z=transform(v);if(z[2]<.24)return;const p=p2(z),rad=r*lens/p[2];
 if(rad<1)return;
 objects.push([p[2]-.01,()=>{ctx.beginPath();ctx.arc(p[0],p[1],rad,0,Math.PI*2);ctx.fillStyle=fill;ctx.fill();if(outer){ctx.lineWidth=Math.max(1,rad*.12);ctx.strokeStyle=outer;ctx.stroke();}}]);
}
function block(x,z,w,d,h,c,y=0,edgeColor=''){
 const al=x-w*.5,ar=x+w*.5,af=z-d*.5,ab=z+d*.5;
 const a=V(al,y,af),b=V(ar,y,af),f=V(al,y,ab),g=V(ar,y,ab),top=p=>add(p,V(0,h,0)),at=top(a),bt=top(b),ft=top(f),gt=top(g);
 P([a,b,bt,at],c[0]);P([a,f,ft,at],c[1]);P([b,g,gt,bt],c[0]);P([f,g,gt,ft],c[1]);P([at,bt,gt,ft],c[2],edgeColor);
}
const floorPoints=(x,z,w,d,y=0)=>[V(x,y,z),V(x+w,y,z),V(x+w,y,z+d),V(x,y,z+d)];
// Render the exact collision arc. Buttresses and coping make the endpoints
// legible from both directions without drawing seams across the riding line.
function quarterPipe(q){
 const l=q.x-q.width/2,r=q.x+q.width/2,n=26;
 const sample=i=>{
   // Equal angular steps give more detail where the transition steepens.
   const d=q.radius*Math.sin(q.angle*i/n), y=C.quarterProfile(q,d).h;
   return {z:q.toe+q.dir*d,y};
 };
 for(let i=0;i<n;i++){
   const a=sample(i), b=sample(i+1), mid=(i+.5)/n;
   const shade=Math.round(187-26*mid), color='rgb('+shade+','+(shade+7)+','+(shade-2)+')';
   P([V(l,a.y,a.z),V(r,a.y,a.z),V(r,b.y,b.z),V(l,b.y,b.z)],color);
   P([V(l,0,a.z),V(l,0,b.z),V(l,b.y,b.z),V(l,a.y,a.z)],'#65786f');
   P([V(r,0,a.z),V(r,0,b.z),V(r,b.y,b.z),V(r,a.y,a.z)],'#5a6c62');
   if(i>1){
     line(V(l+.065,a.y+.015,a.z),V(l+.065,b.y+.016,b.z),'#8c9e90',.022,-.035);
     line(V(r-.065,a.y+.015,a.z),V(r-.065,b.y+.016,b.z),'#8c9e90',.022,-.035);
   }
 }
 const a=sample(n);
 P([V(l,0,a.z),V(r,0,a.z),V(r,a.y,a.z),V(l,a.y,a.z)],'#496055');
 line(V(l,a.y+.016,a.z),V(r,a.y+.016,a.z),'#eaf1ac',.058,-.06);
 P(floorPoints(l+.12,q.toe+Math.min(0,-q.dir*.16),q.width-.24,.14,.007),'#d5dfad','',42);
}
function ground(){
 const b=park.bounds,L=park.ledge,B=park.ramp,E=C.edge(park);
 P(floorPoints(-110,-42,220,186,-.073),'#46574a','',200);
 for(let z=b.minZ;z<b.maxZ;z+=2)for(let x=b.minX;x<b.maxX;x+=2){
   const k=((x+8)*7+(z+8)*11)%6;P(floorPoints(x+.009,z+.009,1.982,Math.min(1.98,b.maxZ-z-.011),-.012),['#91998b','#a1a596','#999e90','#969a8c','#a5a899','#a0a497'][k],'',100);
 }
 P(floorPoints(b.minX+.20,b.minZ+.18,.046,b.maxZ-b.minZ-.36,.001),'#cecfad','',80);
 P(floorPoints(b.maxX-.24,b.minZ+.18,.046,b.maxZ-b.minZ-.36,.001),'#cecfad','',80);
 P(floorPoints(E-.19,L.start,L.width+.44,L.end-L.start+.17,.007),'#33492b45','',75);
 P(floorPoints(L.x-L.width*.5-.14,L.start-.04,L.width+.29,L.end-L.start+.2,.005),'#35413671','',76);
 block(L.x,(L.start+L.end)*.5,L.width,L.end-L.start,L.height,['#6e7363','#636b5e','#b5baab'],0,'#d5dac7');
 line(V(E,L.height+.012,L.start),V(E,L.height+.012,L.end),'#ecff66',.038,-.16);
 for(let z=L.start+.45;z<L.end;z+=1.48){
   const far=L.edge==='right'?1:-1;
   P([V(E+far*.12,.019,z),V(E+far*.64,.019,z+.28),V(E+far*.66,.019,z+.03),V(E+far*.12,.019,z-.22)],'#dce888','',51);
 }
 // Pop zone painted into concrete; it is guidance, not a hidden snap.
 P(floorPoints(-.44,3.2,.88,1.14,.013),'#dce76b61','',50);
 line(V(-.43,.022,3.5),V(.43,.022,3.5),'#48552c',.026,48);
 const x=B.x-B.width*.5,j=B.x+B.width*.5;
 P([V(x,0,B.start),V(j,0,B.start),V(j,B.height,B.end),V(x,B.height,B.end)],'#b5bca0','#d2dac0');
 P([V(x,0,B.start),V(x,0,B.end),V(x,B.height,B.end)],'#71806b');
 P([V(j,0,B.start),V(j,0,B.end),V(j,B.height,B.end)],'#667663');
 if(B.runout){
   P([V(x,B.height,B.end),V(j,B.height,B.end),V(j,0,B.runout),V(x,0,B.runout)],'#afba9e','#d2dac0');
   P([V(x,0,B.end),V(x,B.height,B.end),V(x,0,B.runout)],'#71806b');
   P([V(j,0,B.end),V(j,B.height,B.end),V(j,0,B.runout)],'#667663');
 } else P([V(x,0,B.end),V(j,0,B.end),V(j,B.height,B.end),V(x,B.height,B.end)],'#667663');
 for(const l of park.ledges||[]){
   block(l.x,(l.start+l.end)*.5,l.width,l.end-l.start,l.height,['#71786b','#596a66','#bbc6b0'],0,'#dbe7d8');
   const ex=l.x+(l.edge==='right'?.5:-.5)*l.width;
   line(V(ex,l.height+.012,l.start),V(ex,l.height+.012,l.end),'#ffc390',.035,-.16);
 }
 for(const r of park.rails||[]){
   const rail='#c1ddd3', dark='#415c57';
   P(floorPoints(r.x-.105,r.start,.21,r.end-r.start,.003),'#41564e70','',78);
   for(const z of C.railPosts(r)){
     block(r.x,z,.21,.26,.025,[dark,dark,'#859a8e']);
     line(V(r.x,.025,z),V(r.x,r.height-.018,z),dark,.062);
   }
   line(V(r.x,r.height-.025,r.start),V(r.x,r.height-.025,r.end),dark,.070);
   line(V(r.x,r.height+.008,r.start),V(r.x,r.height+.008,r.end),rail,.034,-.018);
 }
 const S=park.stairs;
 if(S){
   const a=S.x-S.width*.5,c=S.x+S.width*.5, step=(S.end-S.lip)/S.steps;
   P([V(a,0,S.approach),V(c,0,S.approach),V(c,S.height,S.start),V(a,S.height,S.start)],'#c4ad95','#e3d2b5');
   P([V(a,0,S.approach),V(a,S.height,S.start),V(a,0,S.start)],'#797c69');
   P([V(c,0,S.approach),V(c,S.height,S.start),V(c,0,S.start)],'#75705b');
   block(S.x,(S.start+S.lip)*.5,S.width,S.lip-S.start,S.height,['#8d7968','#797565','#c9b69d'],0,'#ecddba');
   for(let i=0;i<S.steps-1;i++){
     const z=S.lip+i*step;
     block(S.x,z+step*.5,S.width,step,(S.steps-1-i)*S.height/S.steps,['#8f7b68','#776d5d','#bdaa92'],0,'#ddc9a8');
   }
   line(V(a,S.height+.012,S.lip-.045),V(c,S.height+.012,S.lip-.045),'#faa965',.040,-.13);
 }
 for(const q of park.quarters||[])quarterPipe(q);
 for(let z=b.minZ;z<=b.maxZ;z+=2.15){
   block(b.minX+.16,z,.13,.13,.73,['#425640','#4d6350','#a5ae89']);
   block(b.maxX-.16,z,.13,.13,.73,['#425640','#4d6350','#a5ae89']);
   if(z+2.15<=b.maxZ){line(V(b.minX+.16,.65,z),V(b.minX+.16,.65,z+2.15),'#7b8667',.065);line(V(b.maxX-.16,.65,z),V(b.maxX-.16,.65,z+2.15),'#7b8667',.065);}
 }
 for(let i=0;i<16;i++){const x=(i%8)*4-16,z=37+Math.floor(i/8)*7+(i%3),h=1.8+(i%6)*1.17;block(x,z,3.7,3.8,h,['#6f8272','#607565','#859184']);}
 const m=s.mark,my=C.surface(park,m.x,m.z)+.014;
 for(let k=0;k<16;k++){const a=k*Math.PI/8,q=(k+1)*Math.PI/8;line(V(m.x+Math.cos(a)*.31,my,m.z+Math.sin(a)*.31),V(m.x+Math.cos(q)*.31,my,m.z+Math.sin(q)*.31),'#dcf96a',.027,10);}
}
function rider(){
 const f=V(Math.sin(s.yaw),0,Math.cos(s.yaw)),r=V(Math.cos(s.yaw),0,-Math.sin(s.yaw)),h=s.mode==='bail'?.20:s.y,at=V(s.x,h+.10,s.z);
 const L=(u,y,w)=>add(add(add(at,mul(f,u)),mul(r,w)),V(0,y,0));
 const lean=axes(false).steer*.12, air=s.mode==='air';
 const rot=C.boardRotation(air?s.flip:'',s.air);
 const tuck=air ? .22*Math.sin(Math.min(1,s.air/.52)*Math.PI) : (g.armed||has('k') ? .18 : 0);
 const age=s.time-s.pushAt+.47, pushing=s.mode==='roll'&&age>=0&&age<.44;
 const q=pushing?age/.44:1;
 const smooth=(x)=>{x=C.clamp(x,0,1);return x*x*(3-2*x);};
 const floor=terrainShadow(s.x,s.z), turn=pushing?smooth(q/.26)*smooth((1-q)/.31):0;
 const groundPoint=L(.24,0,.26);
 const groundY=terrainShadow(groundPoint[0],groundPoint[2])-at[1]+.035;
 let footU=-.24,footW=.012,footY=.048+tuck*.42;
 if(pushing){
   if(q<.27){const k=smooth(q/.27);footU=mix(-.24,.26,k);footW=mix(.012,.26,k);footY=mix(.048,groundY,k)+.12*Math.sin(Math.PI*k);}
   else if(q<.70){footU=mix(.26,-.58,(q-.27)/.43);footW=.26;footY=groundY;}
   else {const k=smooth((q-.70)/.30);footU=mix(-.58,-.24,k);footW=mix(.26,.012,k);footY=mix(groundY,.048,k)+.11*Math.sin(Math.PI*k);}
 }
 const el=Array.from({length:13},(_,i)=>{const a=i/13*Math.PI*2;return V(s.x+Math.cos(a)*.54,.017+floor,s.z+Math.sin(a)*.85);});
 P(el,'#1e2e2892','',45);
 const ramp=C.quarterAt?.(park,s.x,s.z);
 const lip=s.quarterAir, approach=lip?C.quarterProfile(lip.q,C.quarterLength(lip.q)).slope:0;
 const surfacePitch=lip?Math.atan(approach*lip.q.dir*Math.cos(s.yaw)):
   (!air&&ramp?Math.atan(ramp.slope*ramp.q.dir*Math.cos(s.yaw)):0);
 const B=(u,y,w)=>{
   const a=rot.roll, b=rot.yaw, c=rot.pitch+surfacePitch;
   let yu=y*Math.cos(a)+w*Math.sin(a), wr=w*Math.cos(a)-y*Math.sin(a);
   const up=u*Math.cos(c)-yu*Math.sin(c);yu=u*Math.sin(c)+yu*Math.cos(c);
   const uz=up*Math.cos(b)-wr*Math.sin(b), wx=up*Math.sin(b)+wr*Math.cos(b);
   return L(uz,yu+(air?.055*Math.sin(Math.min(1,s.air/.22)*Math.PI)*Math.sign(u):0),wx);
 };
 const outline=[[-.44,-.053],[-.36,-.11],[.31,-.11],[.43,-.055],[.43,.055],[.32,.11],[-.34,.11],[-.44,.054]];
 P(outline.map(([u,w])=>B(u,.003,w)),'#171c19','#edfa8c',-.075);
 for(const u of [-.286,.286])for(const w of [-.125,.125]){orb(B(u,-.059,w),.047,'#efe1aa','#746642');}
 // Both feet run along the deck; chest and hips face across it. Head spots the line.
 const stancePoint=(u,y,w,pitch)=>L(u*Math.cos(pitch)-y*Math.sin(pitch),
   u*Math.sin(pitch)+y*Math.cos(pitch),w);
 const frontFoot=stancePoint(.238,.044+tuck*.50,.016,surfacePitch);
 const rearFoot=stancePoint(footU,footY,footW,pushing?0:surfacePitch);
 drawCommuterDepth(ctx,p=>p2(transform(p)),(d,f)=>objects.push([d,f]),L,{ frontFoot,rearFoot,tuck,pushTurn:turn,pushLean:turn,lean,
   frontFootYaw:turn*.48,rearFootYaw:turn*1.34,
   bail:s.mode==='bail',camera:cameraPos,slopePitch:surfacePitch });
}
function terrainShadow(x,z){return C.surface(park,x,z);}
function paint(){
 resize();cameraRig();objects=[];
 const sky=ctx.createLinearGradient(0,0,0,H);sky.addColorStop(0,'#252f2b');sky.addColorStop(.55,'#859988');sky.addColorStop(1,'#78917a');ctx.fillStyle=sky;ctx.fillRect(0,0,W,H);
 ground();rider();objects.sort((a,b)=>b[0]-a[0]).forEach(o=>o[1]());
 const v=ctx.createRadialGradient(W*.52,H*.49,H*.34,W*.53,H*.54,Math.max(W,H)*.68);v.addColorStop(0,'#17261b00');v.addColorStop(1,'#17261b72');ctx.fillStyle=v;ctx.fillRect(0,0,W,H);
}
function demoCommand(){
 const d=demo;if(!d||d.done)return {};
 const a={push:s.z<3.18};
 if(!d.pop&&s.z>=3.62){a.pop='Kickflip';d.pop=true;}
 if(s.mode==='grind'&&s.z>9.65&&!d.out){a.pop='Ollie';d.out=true;}
 if(s.line.includes('grind')||s.time-d.start>11||s.mode==='bail'){d.done=true;}
 return a;
}
function update(now){
 requestAnimationFrame(update);if(!last)last=now;
 let dt=Math.min(.18,Math.max(0,(now-last)/1000));last=now;const shown=dt;if(film)dt*=film.rate;
 const a=axes();
 if(started&&!paused&&!frozen){
   acc+=dt;
   while(acc>=C.DT){
     acc-=C.DT;
     const flick=C.sampleStick(g,a.rx,a.ry,s.time,t);
     const cmd=demo?demoCommand():{...a,pop:queued||flick,reset,marker};
     queued='';reset=false;marker=false;C.tick(s,cmd,park,t);
     if(film)film.tick(s,g,a);
   }
 }else{acc=0;}
 if(s.eventId!==seed){seed=s.eventId;playSound(s.fx);if(s.fx!=='Push')$('#cue').textContent=s.fx;}
 const visible=s.fx!=='Push'&&s.time-s.eventTime<1.13&&s.eventId>0;
 $('#cue').classList.toggle('hot',visible);
 const label=labels[s.mode],lineText=s.line?(s.line+'  ·  '+s.score):'';
 if($('#state').textContent!==label)$('#state').textContent=label;
 const speed=s.v.toFixed(1)+' m/s';if($('#speed').textContent!==speed)$('#speed').textContent=speed;
 if($('#line').textContent!==lineText)$('#line').textContent=lineText;
 const input=demo?(demo.done?'DEMO DONE':'DEMO'):(usePad?'GAMEPAD':'KEYBOARD');if($('#inputDevice').textContent!==input)$('#inputDevice').textContent=input;
 if(film)film.paint(shown);else if(!window.Watch)paint();
}
requestAnimationFrame(update);
// Watch me play (?watch): the run hands over a film to draw instead, and may set him down somewhere.
let film=null;
if(window.Watch){
 Watch.css('main>:not(canvas){display:none!important}#view{visibility:hidden}');
 Watch.expose({get s(){return s},get park(){return park},get tuning(){return t},set film(f){film=f;},
  place(o){start();panel.hidden=true;frozen=false;s=C.newSession(park);Object.assign(s,o);s.y=C.surface(park,s.x,s.z);s.mark={x:s.x,z:s.z,yaw:s.yaw};g=C.gesture();queued='';acc=0;prior=[];}});
}
})();
