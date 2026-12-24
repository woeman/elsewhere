// Plays the whole page by pressing its buttons: every favour, then a battle with every creature, with time sped up.
//   npm i puppeteer-core three@0.128.0 (anywhere on NODE_PATH), serve the repo root on port 8123, then
//   node preview/haven-isle/tests/play-through.js [page address]
const fs = require("fs"), chrome = process.env.CHROME || "/usr/bin/google-chrome";
async function open() {
  const b = await require("puppeteer-core").launch({ executablePath: chrome, headless: "new", args: ["--no-sandbox", "--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] });
  const p = await b.newPage(), errs = []; await p.setViewport({ width: 390, height: 844, isMobile: true, hasTouch: true });
  p.on("pageerror", e => errs.push(e.message)); await p.setRequestInterception(true);
  p.on("request", r => { const u = r.url(); if (u.includes("cdnjs") && u.includes("three")) return r.respond({ contentType: "text/javascript", body: fs.readFileSync(require.resolve("three/build/three.min.js")) }); return /^(http:\/\/localhost|blob:|data:|about:)/.test(u) ? r.continue() : r.abort(); });
  return { b, p, errs };
}
(async()=>{const {b,p,errs}=await open();
await p.evaluateOnNewDocument(()=>{const st=setTimeout,si=setInterval;window.setTimeout=(f,t,...a)=>st(f,(t||0)/40,...a);window.setInterval=(f,t)=>si(f,Math.max(1,t/40));localStorage.clear()});
p.on('console',m=>m.type()==='log'&&console.log(m.text()));await p.goto((process.argv[2]||'http://localhost:8123/preview/haven-isle/'));
const r=await p.evaluate(async()=>{
const G=HavenGame;G.stop();G.him.update=()=>{};G.gl.render=()=>{};
const z=t=>new Promise(r=>{const c=new MessageChannel();c.port1.onmessage=r;setTimeout(()=>c.port2.postMessage(0),t)});
const raf=(async()=>{while(!window.fin){G.step(.05);await z(5)}})();
const btns=()=>[...document.querySelectorAll('#sheet button')].filter(b=>!b.disabled),by=t=>btns().find(b=>b.textContent.includes(t));
const press=async t=>{for(let i=0;i<20000;i++){const b=by(t);if(b){b.click();await z(60);return}await z(40)}throw Error('no button '+t+' in '+document.querySelector('#sheet').textContent)};
const talkTo=async()=>{for(let i=0;i<20000;i++){if(by('Goodbye'))return;const n=by('Next');if(n)n.click();await z(40)}throw Error('stuck talk '+document.querySelector('#sheet').textContent)};
const bye=async()=>{await press('Goodbye');for(let i=0;i<20000&&!document.querySelector('#sheet').hidden;i++){const n=by('Next');if(n)n.click();await z(40)}};
const out=[];
const fight=async(id,mode)=>{G.goBeast(id);await z(40);await press('Face it');let turns=0;for(let i=0;i<200000;i++){if(document.querySelector('#sheet').hidden)break;const n=by('Next');if(n){n.click();await z(40);continue}if(by('Fireball')){turns++;const it=document.querySelector('#foe p').textContent;const heavy=/ward it/.test(it);(heavy?by('newspaper'):mode==='kind'?by('kind word'):(by('Earl')||by('Fireball'))).click();}await z(30)}return id+':'+turns+(G.state.friends.includes(id)?'F':G.state.beaten.includes(id)?'W':'L')};
for(const p of HAVEN.people){G.goFolk(p.id);await z(60);await talkTo();await press('Can I help');await talkTo();await bye();
 for(let g=0;g<12&&G.things.some(t=>t.p===p);g++){const i=G.things.findIndex(t=>t.p===p);G.goThing(i);await z(40);if(G.things[i].s.do==='wait'){await press('Stand still');for(let k=0;k<20000&&!document.querySelector('#sheet').hidden;k++)await z(100)}else btns()[0].click();await z(60)}
 const s=p.favour.steps[0];if(s.do==='talk'){G.goFolk(s.to);await z(60);await talkTo();await press(s.text);await talkTo();await bye()}
 if(s.do==='battle')for(let k=0;k<6&&!G.state.friends.includes(s.creature)&&!G.state.beaten.includes(s.creature);k++)out.push(await fight(s.creature,'kind'));
 G.goFolk(p.id);await z(60);await talkTo();await press("It's done");await talkTo();await press('Sit and listen');await talkTo();await press('Heard anything');await talkTo();await bye();
 out.push(p.id+' '+G.state.favours[p.id].done)}
for(const c of HAVEN.creatures)for(let k=0;k<4&&!G.state.friends.includes(c.id);k++){G.state.nerve=60;out.push(await fight(c.id,k%2?'hard':'kind'))}
document.getElementById('book').click();const t=[];for(let i=0;i<4;i++){document.querySelectorAll('.tabs button')[i].click();t.push(document.querySelector('.sum').textContent)}
window.fin=1;return {out,t,task:document.getElementById('task').textContent,ls:localStorage.getItem('haven-isle.v1').length,scene:document.querySelectorAll('.pop,#foe').length}});
console.log(JSON.stringify(r,null,0),errs.filter(e=>!/GPU|GL Driver|Failed to load/.test(e)));await b.close()})().catch(e=>{console.log(e);process.exit(1)})
