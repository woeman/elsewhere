// Haven Isle on the web: fly down to an islander or a creature, talk, do favours, battle, keep a journal.
// The words, figures and battle rules are the Unity game's own (haven.js, battle.js); only the travelling is simpler here.
{
  "use strict";
  const T = THREE, $ = id => document.getElementById(id), { max, min, sin, cos, abs, PI, floor, random } = Math;
  const esc = s => String(s).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`), one = a => a[floor(random() * a.length)], V = (x, y, z) => new T.Vector3(x, y, z);
  const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;

  // ---------------------------------------------------------------- what he remembers
  const KEY = "haven-isle.v1", blank = () => ({ night: true, sound: false, nerve: 30, met: [], favours: {}, heard: {}, told: [], beaten: [], friends: [], seen: false });
  let J = blank();
  try { J = Object.assign(J, JSON.parse(localStorage.getItem(KEY) || "{}")); } catch (e) { /* a private window: play on without saving */ }
  const save = () => { try { localStorage.setItem(KEY, JSON.stringify(J)); } catch (e) { /* as above */ } };
  const person = id => HAVEN.people.find(p => p.id === id), creature = id => HAVEN.creatures.find(c => c.id === id);
  const fav = id => J.favours[id], done = id => !!(fav(id) && fav(id).done);
  const nerveMax = () => 30 + 3 * HAVEN.people.filter(p => done(p.id)).length;
  const cheer = n => { J.nerve = max(0, min(nerveMax(), J.nerve + n)); };
  const stepOf = p => { const f = fav(p.id); return f && !f.done ? p.favour.steps[f.step] || null : null; };
  function advance(p, note) {
    const f = fav(p.id); f.step++; f.got = []; save(); lay();
    const s = stepOf(p); toast(`${note} ${s ? "Next: " + s.text : "Go back to " + p.name}.`);
  }

  // ---------------------------------------------------------------- the picture
  const canvas = $("view"), gl = new T.WebGLRenderer({ canvas, antialias: true, powerPreference: "high-performance" });
  gl.outputEncoding = T.sRGBEncoding; gl.shadowMap.enabled = true; gl.shadowMap.type = T.PCFSoftShadowMap;
  const scene = new T.Scene(), cam = new T.PerspectiveCamera(42, 1, .1, 1400);
  scene.fog = new T.Fog(0, 200, 700);
  const hemi = new T.HemisphereLight(), sun = new T.DirectionalLight(), lamp = new T.PointLight(0xffc98a, 0, 16, 2);
  sun.castShadow = true; sun.shadow.mapSize.set(1024, 1024); sun.shadow.bias = -.0006; sun.shadow.normalBias = .03;
  Object.assign(sun.shadow.camera, { left: -13, right: 13, top: 13, bottom: -13, near: 1, far: 90 });
  scene.add(hemi, sun, sun.target, lamp);
  const isle = HavenIsland.build(scene);
  const stars = new T.Points(new T.BufferGeometry(), new T.PointsMaterial({ color: 0xffffff, size: 2.2, sizeAttenuation: false, fog: false, transparent: true, opacity: .8 }));
  { const p = []; for (let i = 0; i < 500; i++) { const a = random() * 7, e = random() * 1.4 + .02; p.push(cos(a) * cos(e) * 900, sin(e) * 900, sin(a) * cos(e) * 900); } stars.geometry.setAttribute("position", new T.Float32BufferAttribute(p, 3)); scene.add(stars); }
  const CELLAR = new T.Color(0x0d0a12); let skyColour = CELLAR;
  function sky() {
    const n = J.night, c = new T.Color(n ? 0x35274f : 0x9fd3ea).convertSRGBToLinear();
    skyColour = c; scene.fog.color.copy(c);
    hemi.color.set(n ? 0x8a86d8 : 0xe4f4ff); hemi.groundColor.set(n ? 0x4a3550 : 0xb59a6c); hemi.intensity = n ? .75 : .8;
    sun.color.set(n ? 0xc3d0ff : 0xfff0d0); sun.intensity = n ? .95 : 1.35;
    isle.sea.material.color.set(n ? 0x152c55 : 0x1b7f9c).convertSRGBToLinear();
    HavenKit.setNight(n); $("sky").textContent = n ? "Day" : "Night"; $("sky").setAttribute("aria-label", n ? "Make it day" : "Make it night");
  }

  const folk = {}, beasts = {};
  const stand = (x, z) => V(x, HavenIsland.floor(x, z), z);
  for (const p of HAVEN.people) {
    const f = new HavenKit.Figure(p.id, p.art || HAVEN.redmorn); f.root.position.copy(stand(...p.spot)); f.face(...p.face);
    f.tall = (p.art ? f.height : 5.6); scene.add(f.root); folk[p.id] = { p, f, at: f.root.position };
  }
  HAVEN.creatures.forEach((c, i) => {
    const f = new HavenKit.Figure(c.id, c.art), low = c.area === "castle", k = i - 12;
    if (low) f.root.position.set(409.5 + k * 7, 0, -3.5); else f.root.position.copy(stand(...c.spot));
    f.tall = f.height; if (low) f.face(f.root.position.x, 9); else f.root.rotation.y = i * 2.4;
    scene.add(f.root);
    beasts[c.id] = { c, f, at: f.root.position, low, pin: low ? V(-15 + k * 8, 27, -122 - (k % 2) * 9) : null };
  });
  for (const o of [...Object.values(folk), ...Object.values(beasts)]) o.home = o.f.root.rotation.y;

  // The Commuter, once his model is in; a hooded stand-in until then.
  const meta = document.querySelector('meta[name="elsewhere:commuter"]');
  const him = ElsewhereCommuter.create(T, T.GLTFLoader, { height: 1.8, renderer: gl, urls: meta ? [meta.content] : [] });
  scene.add(him.root); him.root.position.copy(stand(1.5, 72));
  him.root.traverse(o => { if (o.isMesh) o.castShadow = true; });
  const turnHim = to => { him.root.rotation.y = Math.atan2(to.x - him.root.position.x, to.z - him.root.position.z); };

  // Things a favour has put out.
  let things = [];
  const LOOK = {
    oar: [["wood", ["beam", -.8, .15, 0, .5, .45, 0, .06, .06], ["sphere", .8, .52, 0, .36, .09, .12]]], whistle: [["gold", ["sphere", 0, .2, 0, .08, .08, .08], ["beam", 0, .24, 0, .18, .24, 0, .06, .05]]],
    stone: [["cliff", ["sphere", 0, .22, 0, .42, .32, .38], ["sphere", .25, .14, .15, .26, .2, .24]]], oakum: [["rope", ["sphere", 0, .32, 0, .45, .33, .36], ["torus", 0, .32, 0, .4, .05]]],
  };
  function lay() {
    for (const t of things) scene.remove(t.look); things = [];
    for (const p of HAVEN.people) {
      let s = stepOf(p);
      if (s && s.do === "battle" && J.friends.includes(s.creature)) { fav(p.id).step++; save(); s = stepOf(p); }
      if (!s) continue;
      s.spots.forEach((q, i) => {
        if (fav(p.id).got.includes(i)) return;
        const at = stand(...q), look = new T.Group(); look.position.copy(at);
        for (const [m, ...shapes] of [...(LOOK[s.what] || []), ["fairygold", ["torus", 0, .06, 0, .75, .025], ["sphere", 0, 1.7, 0, .09, .16, .09]]]) {
          const b = new HavenKit.Builder(); shapes.forEach(x => b.shape(x)); const o = new T.Mesh(b.geometry(), HavenKit.mat(m)); o.scale.z = -1; look.add(o);
        }
        scene.add(look); things.push({ p, s, i, at, look });
      });
    }
    task();
  }

  // ---------------------------------------------------------------- camera: over the map, or down beside someone
  const map = { yaw: .2, tilt: .78, far: 205, at: V(0, 0, -10) };
  let shot = null, lift = 0, shake = 0, W = 1, H = 1, focus = null, view = "map";
  const eye = V(0, 140, 190), gaze = V(0, 0, 0), ray = new T.Raycaster();
  const wide = () => W / H < .8;
  function mapShot() {
    const far = map.far * (wide() ? 1.62 : H < 520 ? 1 : 1.15), h = far * sin(map.tilt), r = far * cos(map.tilt);
    return { eye: V(map.at.x + sin(map.yaw) * r, max(8, map.at.y + h), map.at.z + cos(map.yaw) * r), gaze: map.at.clone() };
  }
  const clear = (from, to) => { const d = to.clone().sub(from), n = d.length(); ray.set(from, d.normalize()); ray.far = n; return !ray.intersectObject(isle.group, true).length; };
  /** Stand him opposite someone where the ground is level and the view is clear, and put the camera over his shoulder. */
  function meetAt(at, tall, toward, low, small) {
    const beast = low !== undefined && !small;      // creatures are squat, so he stands further aside
    const big = tall > 3, gap = big ? 6.2 : small ? 1.9 : 2.6 + tall * .25, a0 = Math.atan2(toward.x - at.x, toward.z - at.z); let best = null;
    const look = V(at.x, at.y + tall * (big ? .5 : small ? .3 : .62), at.z);
    for (let i = 0; i < 16; i++) for (const side of [1, -1]) {
      const da = (i % 2 ? 1 : -1) * Math.ceil(i / 2) * PI / 8, a = a0 + da, x = at.x + sin(a) * gap, z = at.z + cos(a) * gap, y = low ? 0 : HavenIsland.floor(x, z);
      const back = big ? 5.4 : wide() ? 3.2 : 2.4, off = big ? 2.8 : beast ? 1.8 : 1.6, e = V(x + sin(a) * back + cos(a) * off * side, 0, z + cos(a) * back - sin(a) * off * side);
      e.y = max(y + (big ? 3.1 : beast ? 2.5 : 1.95), low ? 0 : HavenIsland.floor(e.x, e.z) + 1);
      let cost = abs(da) * .5 + abs(y - at.y) * 2.2 + max(0, e.y - y - 3) * 2;
      if (y < .1 && !low) cost += 2.5;                                    // rather not stand him in the sea
      if (best && cost >= best.cost) continue;
      if (!low && !clear(V(x, y + 1, z), V(at.x, at.y + max(.6, tall * .6), at.z))) cost += 8;
      if (!low && !clear(look, e)) cost += 6;
      if (!low && !clear(V(x, y + .9, z), e)) cost += 5;
      if (!best || cost < best.cost) best = { cost, x, y, z, e };
    }
    him.root.position.set(best.x, best.y, best.z); turnHim(at);
    shot = { eye: best.e, gaze: look.lerp(V(best.x, best.y + 1.2, best.z), big ? .12 : wide() ? .3 : .22) };
  }
  function overview() { shot = null; focus = null; view = "map"; $("sheet").hidden = true; $("sheet").innerHTML = ""; $("dock").hidden = $("top").hidden = false; const f = $("foe"); if (f) f.remove(); task(); }
  function down() { view = "down"; $("dock").hidden = true; $("top").hidden = false; }

  // ---------------------------------------------------------------- pins
  let filter = "people", pins = [];
  function goalPin(o) { return o.kind === "thing" || (o.kind === "folk" && ((fav(o.id) && !done(o.id) && !stepOf(o.p)) || HAVEN.people.some(q => { const s = stepOf(q); return s && s.do === "talk" && s.to === o.id; }))) || (o.kind === "beast" && HAVEN.people.some(q => { const s = stepOf(q); return s && s.do === "battle" && s.creature === o.id; })); }
  function drawPins() {
    const list = [...things.map(t => ({ kind: "thing", at: t.at, up: 1.6, name: t.s.take || "Stand still here", go: () => goThing(t) }))];
    for (const o of Object.values(folk)) list.push({ kind: "folk", id: o.p.id, p: o.p, at: o.at, up: o.f.tall + .3, name: o.p.name, go: () => goFolk(o) });
    for (const o of Object.values(beasts)) list.push({ kind: "beast", id: o.c.id, at: o.pin || o.at, up: o.f.tall + .2, name: o.c.name, go: () => goBeast(o) });
    pins = list.map(o => Object.assign(o, { goal: goalPin(o) })).filter(o => o.goal || (filter === "people" ? o.kind === "folk" : o.kind === "beast"));
    pins.sort((a, b) => b.goal - a.goal);
    $("pins").innerHTML = pins.map(o => `<button type="button" class="pin ${o.kind} ${o.goal ? "goal" : ""} ${J.friends.includes(o.id) ? "pal" : ""} ${J.met.includes(o.id) ? "met" : ""}"><i></i><span>${esc(o.name)}</span></button>`).join("");
    [...$("pins").children].forEach((b, i) => { pins[i].el = b; pins[i].w = b.lastChild.offsetWidth; b.onclick = () => { if (!dragged) pins[i].go(); }; });
    for (const b of $("filter").children) b.setAttribute("aria-pressed", b.dataset.f === filter);
  }
  const P3 = V(0, 0, 0);
  function placePins() {
    $("pins").hidden = view !== "map"; if (view !== "map") return;
    const taken = [];
    for (const o of pins) {
      P3.set(o.at.x, o.at.y + o.up, o.at.z).project(cam);
      const x = (P3.x + 1) / 2 * W, y = (1 - P3.y) / 2 * H, w = max(30, o.w) / 2 + 3;
      const label = [x - w, x + w, y + 13, y + 40], dot = [x - 12, x + 12, y - 12, y + 12], hits = (a, b) => a[0] < b[1] && b[0] < a[1] && a[2] < b[3] && b[2] < a[3];
      const mute = taken.some(t => t.o !== o && hits(label, t.r)) || pins.some(q => q !== o && q.sx !== undefined && hits(label, [q.sx - 11, q.sx + 11, q.sy - 11, q.sy + 11]));
      if (!mute) taken.push({ o, r: label }); taken.push({ o, r: dot }); o.sx = x; o.sy = y;
      o.el.style.transform = `translate(${x - o.el.offsetWidth / 2}px,${y - 22}px)`; o.el.style.visibility = P3.z < 1 ? "" : "hidden"; o.el.classList.toggle("mute", mute);
    }
  }

  // ---------------------------------------------------------------- the panels
  const sheet = $("sheet"); let toastT, keys = [];
  function toast(t) { $("toast").textContent = t; $("toast").hidden = false; clearTimeout(toastT); toastT = setTimeout(() => { $("toast").hidden = true; }, 3200 + t.length * 45); }
  /** A sheet with a heading, some text and buttons: [label, action, class]. */
  function panel(name, role, body, opts, cls = "opts") {
    sheet.hidden = false; sheet.scrollTop = 0;
    sheet.innerHTML = `<header><h2>${esc(name)}</h2><small>${esc(role)}</small></header>${body}<div class="${cls}">${opts.map(o => `<button type="button" class="${o[2] || ""}">${o[3] || esc(o[0])}</button>`).join("")}</div>`;
    keys = [...sheet.querySelectorAll("." + cls + " button")]; keys.forEach((b, i) => { b.onclick = () => { snd("tick"); opts[i][1](); }; });
  }
  let typing = null;
  /** Reads out lines one tap at a time, then carries on. */
  function read(lines, then) {
    const [l, ...rest] = lines; if (!l) { if (focus && focus.f) focus.f.talking = false; return then(); }
    const mine = focus && l.who === focus.name;
    panel(l.who || focus.name, mine ? focus.role : "", `<p class="say"></p>`, [["Next", () => { if (typing) return typing.end(); read(rest, then); }, "main"], ...(rest.length > 1 ? [["Skip", () => { if (typing) typing.end(); read([], then); }]] : [])], "row");
    const el = sheet.querySelector(".say"); let i = 0; el.setAttribute("aria-label", l.text);
    const stop = () => { clearInterval(typing.t); typing = null; el.textContent = l.text; if (focus && focus.f) focus.f.talking = false; };
    typing = { end: stop, t: setInterval(() => { i += 2; el.textContent = l.text.slice(0, i); if (i % 6 === 0 && mine) snd("speak"); if (i >= l.text.length) stop(); }, 28) };
    if (focus && focus.f) focus.f.talking = mine; if (calm) typing.end();
  }

  // ---------------------------------------------------------------- islanders
  let foughtAt = -1e9;
  function goFolk(o) {
    const p = o.p, says = t => ({ who: p.name, text: t });
    down(); focus = { name: p.name, role: p.role, f: o.f }; meetAt(o.at, o.f.tall, V(p.face[0], 0, p.face[1])); if (o.f.tall < 3) o.f.face(him.root.position.x, him.root.position.z);
    const first = !J.met.includes(p.id); if (first) { J.met.push(p.id); save(); }
    const r = p.reactions, hello = J.nerve < nerveMax() * .4 ? r.low_health : performance.now() - foughtAt < 9e4 ? r.after_battle : J.night && !first && random() < .5 ? r.night : r.greet;
    const menu = () => {
      const m = [];
      for (const q of HAVEN.people) { const s = stepOf(q); if (s && s.do === "talk" && s.to === p.id) m.push([s.text, () => read([{ who: "You", text: s.say[0] }, ...s.say.slice(1).map(says)], () => { advance(q, "Message delivered."); menu(); }), "main"]); }
      if (!fav(p.id)) m.push(["Can I help with anything?", () => read([says(p.favour.ask)], () => { J.favours[p.id] = { step: 0, got: [], done: false }; save(); lay(); drawPins(); const s = stepOf(p); toast(s ? `Favour: ${p.favour.title}. ${s.text}.` : `Already done, as it happens. Tell ${p.name}.`); menu(); }), "main"]);
      else if (!done(p.id)) {
        const s = stepOf(p);
        if (!s) m.unshift([`It's done. (${p.favour.title})`, () => read([says(one(r.gift))], () => { fav(p.id).done = true; cheer(3); save(); drawPins(); snd("chime"); toast(`Keepsake: ${p.favour.keepsake}. ${p.favour.about} Your nerve goes up by 3.`); menu(); }), "main"]);
        else m.push(["What was it you needed?", () => read([says(p.favour.ask), { who: "Favour", text: s.text + "." }], menu)]);
      }
      m.push(["Sit and listen a while", () => {
        const k = done(p.id) && !J.told.includes(p.id) ? "after_favour" : J.night ? "night" : "idle_day"; if (k === "after_favour") J.told.push(p.id);
        cheer(10); save(); read(p.monologues[k].map(says), menu);
      }]);
      const heard = J.heard[p.id] || [], left = p.rumours.length - heard.length;
      m.push([left ? "Heard anything lately?" : "Heard anything lately? (all 12 heard)", () => {
        const i = left ? p.rumours.findIndex((_, k) => !heard.includes(k)) : floor(random() * p.rumours.length); if (left) { J.heard[p.id] = [...heard, i]; save(); }
        read([says(p.rumours[i].text)], menu);
      }]);
      m.push(["Goodbye", () => read([says(one(r.farewell))], overview)]);
      panel(p.name, p.role, "", m);
    };
    read([says(one(hello))], menu);
  }

  // ---------------------------------------------------------------- favours out in the world
  function goThing(t) {
    down(); focus = { name: t.p.favour.title }; meetAt(t.at, 1.3, him.root.position.clone(), false, true);
    const leave = ["Leave it for now", overview];
    const got = () => { snd("pop"); const f = fav(t.p.id); f.got.push(t.i); if (f.got.length < t.s.spots.length) { save(); lay(); toast(`${t.s.spots.length - f.got.length} more to go.`); overview(); drawPins(); } else { advance(t.p, "Done."); overview(); drawPins(); } };
    if (t.s.do !== "wait") return panel(t.p.favour.title, `For ${t.p.name}`, `<p>${esc(t.s.text)}.</p>`, [[t.s.take, got, "main"], leave]);
    const ask = note => panel(t.p.favour.title, `For ${t.p.name}`, `<p>${esc(note)}</p>`, [["Stand still", still, "main"], leave]);
    const still = () => {
      let n = t.s.secs, timer; const off = () => { clearInterval(timer); removeEventListener("pointerdown", fidget, true); removeEventListener("keydown", fidget, true); };
      const fidget = e => { e.stopPropagation(); e.preventDefault(); off(); ask("They noticed. Start again?"); };
      const show = () => { sheet.innerHTML = `<header><h2>Don't touch anything</h2><small>${n}</small></header><p>${n > 8 ? "The hive hums." : n > 4 ? "Something small walks across your sleeve." : "It hums a little lower. Nearly."}</p>`; };
      keys = []; show(); timer = setInterval(() => { n--; if (n > 0) return show(); off(); snd("chime"); fav(t.p.id).got.push(t.i); advance(t.p, "The hive settles."); overview(); drawPins(); }, 1000);
      setTimeout(() => { if (n > 0) { addEventListener("pointerdown", fidget, true); addEventListener("keydown", fidget, true); } }, 400);
    };
    ask(t.s.text + " for twelve seconds. Hands off the screen.");
  }

  // ---------------------------------------------------------------- creatures
  function goBeast(o) {
    const c = o.c, pal = J.friends.includes(c.id);
    down(); focus = { name: c.name, f: o.f }; meetAt(o.at, max(1.3, o.f.tall), o.low ? V(o.at.x, 0, 12) : V(o.at.x + sin(o.home), 0, o.at.z + cos(o.home)), o.low);
    o.f.face(him.root.position.x, him.root.position.z);
    const about = `<p>${esc(c.description)}</p>`;
    if (pal) return panel(c.name, "Your friend", about, [["Say hello", () => { snd("pop"); o.f.flinch = .4; cheer(6); save(); toast(c.befriend); }, "main"], ["Practise a battle", () => fight(o)], ["Back to the island", overview]]);
    panel(c.name, c.temperament[0].toUpperCase() + c.temperament.slice(1), about, [["Face it", () => fight(o), "main"], ["Back to the island", overview]]);
  }

  const MEANS = { strike: "It means to hurt you", heavy: "Slow and heavy: ward it", drain: "Hurts you and heals it", hinder: "Will weaken your next spell", guard: "Holding back: it shrugs off half of any harm", cluck: "It is a chicken", dazed: "Dazed: be kind, or don't" };
  const wait = ms => new Promise(r => setTimeout(r, calm ? min(ms, 500) : ms));
  let fx = [];
  function orb(mat, size, from, to, secs, high) { const m = new T.Mesh(new T.SphereGeometry(size, 12, 8), new T.MeshBasicMaterial({ color: mat })); scene.add(m); return new Promise(done => fx.push({ m, t: 0, secs, step: k => { m.position.lerpVectors(from, to, k); m.position.y += sin(k * PI) * high; }, done })); }
  function puff(at, color, n = 14, r = 1.1) { for (let i = 0; i < n; i++) { const m = new T.Mesh(new T.SphereGeometry(.09, 6, 4), new T.MeshBasicMaterial({ color, transparent: true })), d = V(random() - .5, random() * .8, random() - .5).normalize().multiplyScalar(r * (.6 + random() * .6)); scene.add(m); fx.push({ m, t: 0, secs: .7, step: k => { m.position.copy(at).addScaledVector(d, 1 - (1 - k) * (1 - k)); m.material.opacity = 1 - k; m.scale.setScalar(1 - k * .6); } }); } }
  function number(at, text, color) { const q = at.clone().project(cam), e = document.createElement("div"); e.className = "pop"; e.style.cssText = `left:${(q.x + 1) / 2 * W - 16}px;top:${(1 - q.y) / 2 * H}px;color:${color}`; e.textContent = text; document.body.append(e); setTimeout(() => e.remove(), 1000); }
  const bar = (id, color) => `<div class="bar"><b id="${id}" style="background:${color}"></b><span id="${id}T"></span></div>`;

  async function fight(o) {
    const c = o.c, f = o.f, it = "The " + c.name, pal = J.friends.filter(x => x !== c.id).pop();
    const core = new BattleCore(c, max(8, Math.round(J.nerve)), nerveMax(), !!pal, floor(random() * 4294967296)), S = { foe: core.foe, trust: 0, nerve: core.nerve };
    $("top").hidden = true; f.slump = 0; let hen = null;
    const box = document.createElement("div"); box.id = "foe"; box.innerHTML = `<header><h2>${esc(c.name)}</h2><small class="dim">${esc(c.temperament)}</small></header><div class="bars">${bar("bFoe", "#a63a35")}${bar("bTrust", "#a97f2b")}</div><p></p>`; document.body.append(box);
    const intent = box.querySelector("p");
    const bars = () => { for (const [id, v, m, n] of [["bFoe", S.foe, core.foeMax, "Nerve"], ["bTrust", S.trust, 100, "Trust"], ["bNerve", S.nerve, core.nerveMax, "Your nerve"]]) if ($(id)) { $(id).style.transform = `scaleX(${max(0, min(1, v / m))})`; $(id + "T").textContent = `${n} ${Math.round(v)} / ${m}`; } };
    const story = t => { sheet.hidden = false; keys = []; sheet.innerHTML = `${bar("bNerve", "#2d7d79")}<p class="say" style="margin-top:12px">${esc(t)}</p>`; bars(); };
    const tap = (t, label = "Next") => new Promise(go => { story(t); const b = document.createElement("button"); b.className = "main"; b.textContent = label; b.style.width = "100%"; b.onclick = go; sheet.append(b); keys = [b]; });
    const mid = () => V(o.at.x, o.at.y + f.tall * .55, o.at.z), hand = () => { const q = him.root.position, d = o.at.clone().sub(q).setY(0).normalize(); return V(q.x + d.x * .4, q.y + 1.2, q.z + d.z * .4); };
    const bird = on => { puff(mid(), 0xf5ead6, 20); f.model.visible = !on; if (on) { hen = new HavenKit.Figure("hen", creature("guard-fledgling").art); hen.root.position.copy(o.at); hen.root.rotation.y = f.root.rotation.y; scene.add(hen.root); extra.push(hen); } else if (hen) { scene.remove(hen.root); extra = extra.filter(x => x !== hen); hen = null; } };
    const TEA = "Earl Grey Catastrophe";
    const choose = () => new Promise(go => {
      const n = core.intends; intent.textContent = n === "cluck" || n === "dazed" ? MEANS[n] + "." : `Next: ${core.moves[core.intent].name}. ${MEANS[n]}.`;
      const list = [["fireball", "Fireball", "Reliable. It will take it personally."], ["signature", TEA, core.signatureWait ? `Brewing. Ready in ${core.signatureWait}.` : "Twice as strong. Three turns to brew."], ["ward", "Raise the newspaper", "Stops most of what's coming."], ["kindness", "A kind word", "Wins trust. Best when it isn't hurting you."],
        ["chicken", "Make it a chicken", core.chickenUsed ? "You've done that." : "Once. Two turns of clucking."], ["friend", "Call a friend", !pal ? "Befriend a creature first." : core.friendUsed ? "They've gone home." : `Once. The ${creature(pal).name}.`], ["slip", "Slip away", "No shame in it."]];
      if (H <= 720) ["Reliable", core.signatureWait ? `Ready in ${core.signatureWait}` : "Twice as strong", "Stops most harm", "Wins its trust", core.chickenUsed ? "Done" : "Once, two turns", !pal ? "None yet" : core.friendUsed ? "Gone home" : "Once", "No shame in it"].forEach((t, i) => { list[i][2] = t; });   // small phones
      sheet.hidden = false; sheet.innerHTML = `<div style="margin-bottom:10px">${bar("bNerve", "#2d7d79")}</div>${core.hindered ? `<p style="margin-bottom:8px;font-size:16px;color:#f0a49b">Your next spell is at half strength.</p>` : ""}<div class="moves">${list.map(([k, a, b]) => `<button type="button" ${core.can(k) ? "" : "disabled"}><b>${a}</b><small>${esc(b)}</small></button>`).join("")}</div>`;
      keys = [...sheet.querySelectorAll(".moves button")]; keys.forEach((b, i) => { b.onclick = () => go(list[i][0]); }); bars();
    });
    const hit = (n, big) => { f.flinch = 1; if (hen) hen.flinch = 1; S.foe = max(0, S.foe - n); shake = big ? .35 : .15; number(mid(), "-" + n, "#ffb3a0"); bars(); };

    await tap(c.start.join(" "));
    while (!core.end) {
      const pick = await choose(), move = core.moves[core.intent]; intent.textContent = ""; core.play(pick);
      for (const e of core.log) {
        let ms = 1500;
        if (e.who === "warlock" && e.what === "fireball") { story(`Fireball. ${it} loses ${e.amount}.`); him.cast(); snd("whoosh"); await orb(0xff8a3c, .17, hand(), mid(), .42, .3); puff(mid(), 0xffa04a); snd("hit"); hit(e.amount); ms = 1000; }
        else if (e.what === "signature") { story(`${TEA}! ${it} loses ${e.amount}.`); him.cast(); snd("charge"); await wait(350); await orb(0xf2a544, .3, hand(), mid(), .7, 1.4); puff(mid(), 0x7fe8dd, 26, 1.8); snd("boom"); hit(e.amount, true); ms = 1100; }
        else if (e.what === "ward") { story("You raise the newspaper."); snd("charge"); puff(hand(), 0x7fe8dd, 18, .8); ms = 900; }
        else if (e.what === "kindness") { S.trust = core.trust; story(`You say something kind. Trust goes up by ${e.amount}.`); snd("chime"); puff(mid(), 0xffd880, 12, .9); number(mid(), "+" + e.amount, "#ffd880"); }
        else if (e.what === "chicken") { story(`${it} is now a chicken.`); him.cast(); snd("pop"); bird(true); setTimeout(() => snd("cluck"), 350); }
        else if (e.who === "warlock" && e.what === "friend") {
          story(`The ${creature(pal).name} barrels in. ${it} loses ${e.amount}.`); const g = new HavenKit.Figure(pal, creature(pal).art), a = hand().add(V(0, -1.2, 0)); scene.add(g.root); extra.push(g); g.root.position.copy(a); g.face(o.at.x, o.at.z);
          await new Promise(done => fx.push({ m: g.root, keep: 1, t: 0, secs: .6, step: k => g.root.position.lerpVectors(a, o.at, k * .8), done })); snd("hit"); hit(e.amount); setTimeout(() => { scene.remove(g.root); extra = extra.filter(x => x !== g); }, 1500);
        } else if (e.who === "friend") { S.nerve += e.amount; story(`That cheers you up. Nerve goes up by ${e.amount}.`); ms = 1200; }
        else if (["strike", "heavy", "drain"].includes(e.what)) { story(`${move.name}. You lose ${e.amount} nerve.`); f.lunge = 1; await wait(260); S.nerve = max(0, S.nerve - e.amount); shake = e.what === "heavy" ? .5 : .22; snd(e.what === "heavy" ? "boom" : "hit"); puff(hand(), e.what === "drain" ? 0x9a5bd0 : 0xe8dcc0, 10, .8); number(hand(), "-" + e.amount, "#ffb3a0"); bars(); }
        else if (e.who === "creature" && e.what === "heal") { if (!e.amount) continue; S.foe += e.amount; story(`${it} gets ${e.amount} back.`); ms = 1000; }
        else if (e.what === "hinder") { f.lunge = .6; snd("low"); story(`${move.name}. Your next spell will be half as strong.`); }
        else if (e.what === "warded") story(`${move.name}. It slides off you.`);
        else if (e.what === "guard") story(`${move.name}. It holds back.`);
        else if (e.what === "staggered") { f.flinch = 1; story(`${it} hits the ward and staggers.`); }
        else if (e.what === "dazed") story(`${it} is still dazed.`);
        else if (e.what === "cluck") { snd("cluck"); story("Cluck."); ms = 900; if (core.chickenTurns === 0) { await wait(500); bird(false); } }
        else continue;
        await wait(ms);
      }
    }
    if (hen) bird(false);
    J.nerve = max(1, core.nerve); foughtAt = performance.now();
    if (core.end === "won") { f.slump = 1; snd("chime"); if (!J.beaten.includes(c.id)) J.beaten.push(c.id); save(); await tap(c.creature_lost.join(" ")); }
    else if (core.end === "befriended") { snd("chime"); puff(mid(), 0xffd880, 30, 1.8); J.friends = [...J.friends.filter(x => x !== c.id), c.id]; save(); await tap(c.befriend); await tap(`${it} is a friend now. It will come if you call.`); }
    else if (core.end === "lost") { snd("low"); await tap(c.creature_won.join(" ")); await tap("You decide you were just leaving."); }
    else await tap("You remember something important, somewhere else.");
    f.slump = 0; save(); overview();
    if (core.end === "won" || core.end === "befriended") for (const p of HAVEN.people) { const s = stepOf(p); if (s && s.do === "battle" && s.creature === c.id) advance(p, "That settles that."); }
    drawPins();
  }
  let extra = [];

  // ---------------------------------------------------------------- the journal, and the next thing to do
  function nextGoal() {
    for (const p of [...HAVEN.people].reverse()) {
      if (!fav(p.id) || done(p.id)) continue;
      const s = stepOf(p);
      if (!s) return [p.favour.title, `Go back to ${p.name}`, () => goFolk(folk[p.id])];
      if (s.do === "talk") return [p.favour.title, s.text, () => goFolk(folk[s.to])];
      if (s.do === "battle") return [p.favour.title, s.text, () => goBeast(beasts[s.creature])];
      const t = things.find(x => x.p === p); if (t) return [p.favour.title, s.text, () => goThing(t)];
    }
    const q = HAVEN.people.find(p => !J.met.includes(p.id)) || HAVEN.people.find(p => !fav(p.id));
    if (q) return ["Somewhere to start", `${J.met.includes(q.id) ? "Ask" : "Meet"} ${q.name}, ${q.role.toLowerCase()}`, () => goFolk(folk[q.id])];
    const c = HAVEN.creatures.find(x => !J.friends.includes(x.id)); if (c) return ["Still out there", `Make a friend of the ${c.name}`, () => goBeast(beasts[c.id])];
    return ["Everyone here knows you", "Open the journal", openBook];
  }
  function task() { const [a, b, go] = nextGoal(); $("task").innerHTML = `<b>${esc(a)}</b>${esc(b)}`; $("task").onclick = () => { snd("tick"); go(); }; }
  let tab = 0, sure = false;
  const TABS = ["Islanders", "Favours", "Rumours", "Creatures"];
  function book() {
    const favs = HAVEN.people.filter(p => fav(p.id)), go = [], row = (name, text, dim, act, label) => `<li><h3>${esc(name)}</h3><p class="dim">${esc(text)}</p>${act ? `<button type="button" data-go="${go.push(act) - 1}">${label || "Visit"}</button>` : ""}</li>`;
    const heard = Object.values(J.heard).reduce((a, h) => a + h.length, 0);
    const body = [
      () => `<p class="sum">You have met ${J.met.length} of 10.</p><ul>` + HAVEN.people.map(p => row(p.name, `${p.role}${done(p.id) ? ". Keepsake: " + p.favour.keepsake : J.met.includes(p.id) ? "" : ". Not met yet"}`, 0, () => goFolk(folk[p.id]))).join("") + "</ul>",
      () => `<p class="sum">${favs.filter(p => done(p.id)).length} of 10 done. Each keepsake adds 3 to your nerve, now ${Math.round(J.nerve)} of ${nerveMax()}.</p><ul>` + (favs.map(p => { const s = stepOf(p); return row(p.favour.title, done(p.id) ? `${p.favour.keepsake}. ${p.favour.about}` : s ? `${s.text}, for ${p.name}` : `Done. Go back to ${p.name}`, 0, done(p.id) ? null : () => { const t = things.find(x => x.p === p); if (!s) goFolk(folk[p.id]); else if (s.do === "talk") goFolk(folk[s.to]); else if (s.do === "battle") goBeast(beasts[s.creature]); else if (t) goThing(t); }, "Go"); }).join("") || "<li class=wide>Nobody has asked you for anything yet. Ask them first.</li>") + "</ul>",
      () => `<p class="sum">${heard} of 120 heard. Some of them are true.</p><ul>` + (HAVEN.people.filter(p => (J.heard[p.id] || []).length).map(p => `<li class="wide"><h3>${esc(p.name)}</h3>${J.heard[p.id].map(i => `<p style="margin-top:7px">${esc(p.rumours[i].text)}</p>`).join("")}</li>`).join("") || "<li class=wide>Ask someone if they've heard anything lately.</li>") + "</ul>",
      () => `<p class="sum">${J.friends.length} of 16 are friends. ${J.beaten.length} have backed down.</p><ul>` + HAVEN.creatures.map(c => row(c.name, J.friends.includes(c.id) ? "Friend" : `${{ farm: "On the farm", sea: "By the sea", cliff: "On the cliffs", castle: "Under the castle" }[c.area]}, ${c.temperament}${J.beaten.includes(c.id) ? ". Backed down once" : ""}`, 0, () => goBeast(beasts[c.id]))).join("") + "</ul>",
    ][tab]();
    const el = $("journal"); el.hidden = false;
    el.innerHTML = `<div><div class="head"><header><h2>Journal</h2><button type="button" id="shut">Close</button></header><div class="tabs" role="tablist">${TABS.map((t, i) => `<button type="button" role="tab" aria-selected="${i === tab}">${t}</button>`).join("")}</div></div>${body}<p class="end">${sure ? `Forget everyone and everything? <button type="button" id="yes">Yes, start over</button> <button type="button" id="no">No</button>` : `<button type="button" id="over">Start over</button>`}</p></div>`;
    [...el.querySelectorAll(".tabs button")].forEach((b, i) => { b.onclick = () => { tab = i; sure = false; book(); el.scrollTop = 0; el.querySelectorAll(".tabs button")[i].focus(); }; });
    el.querySelectorAll("[data-go]").forEach(b => { b.onclick = () => { shut(); go[b.dataset.go](); }; });
    $("shut").onclick = shut;
    if (sure) { $("yes").onclick = () => { J = Object.assign(blank(), { night: J.night, sound: J.sound, seen: true }); sure = false; save(); shut(); overview(); lay(); drawPins(); }; $("no").onclick = () => { sure = false; book(); }; }
    else $("over").onclick = () => { sure = true; book(); $("no").focus(); };
  }
  const openBook = () => { book(); $("shut").focus(); }, shut = () => { $("journal").hidden = true; sure = false; $("book").focus(); };

  // ---------------------------------------------------------------- small sounds, made on the spot
  let ac = null;
  function snd(k) {
    if (!J.sound) return;
    try {
      ac = ac || new (window.AudioContext || window.webkitAudioContext)(); if (ac.state === "suspended") ac.resume();
      const now = ac.currentTime, tone = (type, a, b, len, vol, at = 0) => { const o = ac.createOscillator(), g = ac.createGain(); o.type = type; o.frequency.setValueAtTime(a, now + at); o.frequency.exponentialRampToValueAtTime(b, now + at + len); g.gain.setValueAtTime(vol, now + at); g.gain.exponentialRampToValueAtTime(.0005, now + at + len); o.connect(g).connect(ac.destination); o.start(now + at); o.stop(now + at + len + .02); };
      const noise = (len, vol, freq) => { const b = ac.createBuffer(1, ac.sampleRate * len, ac.sampleRate), d = b.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = (random() * 2 - 1) * (1 - i / d.length) ** 2; const s = ac.createBufferSource(), f = ac.createBiquadFilter(), g = ac.createGain(); s.buffer = b; f.type = "lowpass"; f.frequency.value = freq; g.gain.value = vol; s.connect(f).connect(g).connect(ac.destination); s.start(); };
      ({ tick: () => tone("sine", 620, 520, .06, .06), speak: () => tone("triangle", 190 + random() * 90, 170, .05, .035), pop: () => tone("sine", 300, 900, .12, .16), whoosh: () => noise(.4, .25, 1400), hit: () => { noise(.22, .5, 900); tone("sine", 150, 55, .2, .3); }, boom: () => { noise(.7, .6, 500); tone("sine", 100, 32, .6, .4); },
        charge: () => tone("triangle", 220, 660, .45, .1), low: () => tone("triangle", 210, 90, .5, .14), cluck: () => { tone("square", 520, 380, .07, .06); tone("square", 540, 380, .07, .06, .13); tone("square", 760, 430, .16, .06, .27); }, chime: () => [523, 659, 784, 1047].forEach((n, i) => tone("sine", n, n, .5, .09, i * .09)) })[k]();
    } catch (e) { J.sound = false; }
  }

  // ---------------------------------------------------------------- hands
  let dragged = false; const touches = new Map(); let pinch = 0;
  const zoom = k => { map.far = max(60, min(300, map.far * k)); };
  canvas.addEventListener("pointerdown", e => { dragged = false; touches.set(e.pointerId, [e.clientX, e.clientY]); pinch = 0; try { canvas.setPointerCapture(e.pointerId); } catch (x) { /* gone already */ } });
  canvas.addEventListener("pointermove", e => {
    const p = touches.get(e.pointerId); if (!p) return; const dx = e.clientX - p[0], dy = e.clientY - p[1]; touches.set(e.pointerId, [e.clientX, e.clientY]); if (view !== "map") return;
    if (touches.size === 2) {
      const [a, b] = [...touches.values()], d = Math.hypot(a[0] - b[0], a[1] - b[1]); if (pinch) zoom(pinch / d); pinch = d;
      const s = map.far / H * .5; map.at.x = max(-80, min(80, map.at.x - (dx * cos(map.yaw) + dy * sin(map.yaw)) * s)); map.at.z = max(-130, min(90, map.at.z - (-dx * sin(map.yaw) + dy * cos(map.yaw)) * s)); return;
    }
    map.yaw -= dx * .006; map.tilt = max(.25, min(1.35, map.tilt + dy * .004));
  });
  for (const n of ["pointerup", "pointercancel"]) canvas.addEventListener(n, e => { touches.delete(e.pointerId); pinch = 0; });
  canvas.addEventListener("wheel", e => { e.preventDefault(); if (view === "map") zoom(1 + e.deltaY * .001); }, { passive: false });
  const held = {};
  addEventListener("keydown", e => {
    if (e.ctrlKey || e.metaKey || e.altKey) return; held[e.key.toLowerCase()] = true;
    if (!$("journal").hidden) { if (e.key === "Escape") shut(); return; }
    if (/^[1-9]$/.test(e.key) && keys[e.key - 1] && !keys[e.key - 1].disabled) keys[e.key - 1].click();
    if (e.key === "Enter" && view !== "map" && document.activeElement === document.body && keys[0]) keys[0].click();
  });
  addEventListener("keyup", e => { held[e.key.toLowerCase()] = false; }); addEventListener("blur", () => { for (const k in held) held[k] = false; });
  $("filter").onclick = e => { const f = e.target.dataset.f; if (f) { filter = f; drawPins(); } };
  $("sky").onclick = () => { J.night = !J.night; save(); sky(); };
  $("book").onclick = openBook;
  const soundLabel = () => { $("sound").setAttribute("aria-pressed", J.sound); };
  $("sound").onclick = () => { J.sound = !J.sound; save(); soundLabel(); snd("chime"); };

  // ---------------------------------------------------------------- every frame
  function resize() { W = innerWidth; H = innerHeight; gl.setPixelRatio(min(devicePixelRatio || 1, 1.75)); gl.setSize(W, H, false); cam.aspect = W / H; cam.updateProjectionMatrix(); }
  addEventListener("resize", resize);
  let barkAt = 3, barker = null, clock = 0;
  function bark(dt) {
    const el = $("bark"); barkAt -= dt;
    if (view !== "map") { el.hidden = true; barker = null; barkAt = max(barkAt, 2); return; }
    if (barkAt < 0) { if (barker) { barker.f.talking = false; barker = null; el.hidden = true; barkAt = 6 + random() * 6; } else { const o = one(Object.values(folk)); P3.copy(o.at).project(cam); if (P3.z < 1 && abs(P3.x) < .6 && P3.y < .5 && P3.y > -.5) { barker = o; o.f.talking = true; el.textContent = one(o.p.barks); el.hidden = false; barkAt = 2.5 + el.textContent.length * .05; } else barkAt = .3; } }
    if (barker) { P3.set(barker.at.x, barker.at.y + barker.f.tall + 1, barker.at.z).project(cam); const w = el.offsetWidth, x = (P3.x + 1) / 2 * W, y = (1 - P3.y) / 2 * H; el.style.transform = `translate(${max(8, min(W - w - 8, x - w / 2))}px,${max(64, y - el.offsetHeight - 16)}px)`; }
  }
  function step(dt) {
    clock += dt; if (view === "map") cheer(dt * .35);
    if (view === "map" && $("journal").hidden) { map.yaw += ((held.l ? 1 : 0) - (held.j ? 1 : 0)) * -dt * 1.4; map.tilt = max(.25, min(1.35, map.tilt + ((held.k ? 1 : 0) - (held.i ? 1 : 0)) * -dt * .9)); }
    const to = shot || mapShot(), k = calm ? 1 : 1 - Math.exp(-dt * (shot ? 3.4 : 4));
    if (shot && abs(eye.x - to.eye.x) > 220 || !shot && eye.x > 300) { eye.copy(to.eye); gaze.copy(to.gaze); } else { eye.lerp(to.eye, k); gaze.lerp(to.gaze, k); }
    if (!shot || eye.distanceTo(to.eye) > 12) eye.y = max(eye.y, eye.x > 300 ? 1 : HavenIsland.floor(eye.x, eye.z) + 3);
    cam.position.copy(eye); shake = max(0, shake - dt * .9); if (shake && !calm) cam.position.add(V(random() - .5, random() - .5, random() - .5).multiplyScalar(shake));
    const side = W > H && H < 520, cover = sheet.hidden ? (view === "map" ? $("dock").offsetHeight : lift) : side ? 0 : sheet.offsetHeight; lift += (cover - lift) * min(1, dt * 7);
    cam.fov = shot ? (wide() ? 52 : 44) : 42; cam.setViewOffset(W, H, side && shot ? W * .24 : 0, lift * .5, W, H); cam.lookAt(gaze);
    const f = shot ? gaze : him.root.position; sun.castShadow = !!shot; sun.target.position.copy(f); sun.position.copy(f).add(V(-16, 30, 18)); if (f.x > 300) sun.position.set(f.x - 3, 26, 22);
    const under = f.x > 300; isle.sea.visible = !under; stars.visible = J.night && !under; scene.background = under ? CELLAR : skyColour; hemi.intensity = under ? .5 : J.night ? .75 : .8;
    lamp.intensity = shot && (J.night || under) ? under ? 1.4 : .8 : 0; lamp.position.lerpVectors(f, eye, .55); lamp.position.y = f.y + 2;
    isle.sails.rotation.z += dt * .5; const eyes = him.root.position.clone(); eyes.y += 1.5;
    for (const o of [...Object.values(folk), ...Object.values(beasts)]) {
      const mine = focus && focus.f === o.f; o.f.look = mine ? eyes : null; if (!mine && o.f.root.rotation.y !== o.home) o.f.root.rotation.y = o.home;
      o.f.root.visible = !shot || o.at.distanceTo(gaze) < 60; if (o.f.root.visible) o.f.update(dt);
    }
    for (const g of extra) g.update(dt);
    for (const t of things) t.look.children[t.look.children.length - 1].rotation.y += dt * 1.6;
    fx = fx.filter(q => { q.t += dt / q.secs; q.step(min(1, q.t)); if (q.t < 1) return true; if (!q.keep) { scene.remove(q.m); q.m.geometry.dispose(); q.m.material.dispose(); } if (q.done) q.done(); return false; });
    him.update(dt, { speed: 0 }); cam.updateMatrixWorld(); placePins(); bark(dt); gl.render(scene, cam);
  }
  let last = 0, stopped = false;
  function loop(t) { if (stopped) return; requestAnimationFrame(loop); const dt = min(.05, (t - last) / 1000); last = t; if (dt > 0) step(dt); }
  resize(); sky(); soundLabel(); lay(); drawPins(); { const s = mapShot(); eye.copy(s.eye); gaze.copy(s.gaze); }
  addEventListener("pagehide", save);
  $("wait").hidden = true; requestAnimationFrame(loop);
  if (document.fonts) document.fonts.ready.then(drawPins);
  if (!J.seen) { J.seen = true; save(); toast("Tap someone on the island to go and see them. Drag to look around."); }
  // For the checks in tests/: drive the page a frame at a time.
  window.HavenGame = { step, stop() { stopped = true; }, goFolk: id => goFolk(folk[id]), goBeast: id => goBeast(beasts[id]), goThing: i => goThing(things[i]), overview, folk, beasts, him, map, cam, gl, get state() { return J; }, get things() { return things; }, get shot() { return shot; } };
}
