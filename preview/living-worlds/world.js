// The preview itself: draws the creature shapes from living.js, moves them with swarm.js the way LivingGroup.cs does,
// and lets you fly a small light among them. The mesh builder is LivingMesh.cs, the shader is LivingCrowd.shader.
{
  const T = THREE, S = ElsewhereSwarm, SC = LivingScenes, V3 = T.Vector3, $ = id => document.getElementById(id);
  const canvas = $("view"), { min, max, abs, sin, cos, sqrt, hypot, PI } = Math, TAU = PI * 2;
  const clamp = (x, a, b) => min(b, max(a, x)), mix = (a, b, t) => a + (b - a) * t;
  const lin = c => new T.Color(c).convertSRGBToLinear();
  let gl; try { gl = new T.WebGLRenderer({ canvas, antialias: true, powerPreference: "high-performance" }); }
  catch (e) { $("wait").textContent = "This needs 3D graphics (WebGL), and this browser has them turned off."; throw e; }
  gl.outputEncoding = T.sRGBEncoding;
  const scene = new T.Scene(), cam = new T.PerspectiveCamera(55, 1, .3, 3000);
  const U = { uT: { value: 0 }, uEye: { value: new V3() }, uMe: { value: new V3() }, uBend: { value: 0 }, uSky: { value: new T.Color() }, uLow: { value: new T.Color() }, uSun: { value: new T.Color() },
    uDir: { value: new V3() }, uFog: { value: 0 }, uTop: { value: new T.Color() }, uRim: { value: new T.Color() }, uStars: { value: 0 }, uHole: { value: 0 }, uVeil: { value: 0 }, uSea: { value: 0 }, uRoad: { value: 0 } };

  // ---- meshes: one vertex list per creature, each vertex knowing its colour, hinge and bend ----
  const JOINT = { wingL: 1, wingR: 2, legA: 3, legB: 4, bell: 5 };
  function build(parts) {
    const P = [], N = [], C = [], J = [], W = [], I = [];
    for (const p of parts) {
      const at = p.at || [0, 0, 0], j = [...at, JOINT[p.j] || 0], c = lin(p.m), w = p.w || 0, few = p.lead || 0;
      const add = (v, n) => { P.push(at[0] + v.x, at[1] + v.y, at[2] + v.z); N.push(n.x, n.y, n.z); C.push(c.r, c.g, c.b, p.glow || 0); J.push(...j); W.push(w, few); return P.length / 3 - 1; };
      const tri = (a, b, c) => I.push(a, c, b);          // Unity winds the other way
      const turn = (x, y) => new T.Quaternion().setFromEuler(new T.Euler((x || 0) * PI / 180, (y || 0) * PI / 180, 0, "YXZ"));
      for (const [k, ...a] of p.s) {
        if (k === "e") {
          const o = new V3(a[0], a[1], a[2]), r = new V3(a[3], a[4], a[5]), q = turn(a[6]), big = max(a[3], a[4], a[5]);
          const seg = big > .25 ? 16 : big > .06 ? 11 : 6, rings = big > .25 ? 10 : big > .06 ? 7 : 4, f = P.length / 3;
          for (let i = 0; i <= rings; i++) for (let s = 0; s <= seg; s++) {
            const b = PI * i / rings, t = TAU * s / seg, u = new V3(sin(b) * cos(t), -cos(b), sin(b) * sin(t));
            add(u.clone().multiply(r).applyQuaternion(q).add(o), u.divide(r).applyQuaternion(q).normalize());
          }
          for (let i = 0; i < rings; i++) for (let s = 0; s < seg; s++) {
            const b = f + i * (seg + 1) + s, d = b + seg + 1;
            if (i > 0) tri(b, d + 1, b + 1); if (i < rings - 1) tri(b, d, d + 1);
          }
        } else if (k === "c") {
          const o = new V3(a[0], a[1], a[2]), r = a[3], h = a[4], q = turn(a[5], a[6]), seg = 7;
          const n = t => new V3(cos(t) * h, r, sin(t) * h).applyQuaternion(q).normalize(), v = (x, y, z) => new V3(x, y, z).applyQuaternion(q).add(o);
          for (let s = 0; s < seg; s++) { const t = TAU * s / seg, t1 = TAU * (s + 1) / seg; tri(add(v(cos(t) * r, 0, sin(t) * r), n(t)), add(v(0, h, 0), n((t + t1) / 2)), add(v(cos(t1) * r, 0, sin(t1) * r), n(t1))); }
        } else if (k === "f") {
          const v = a.map(q => new V3(...q)), n = new V3();
          for (let i = 1; i < v.length - 1; i++) n.add(v[i].clone().sub(v[0]).cross(v[i + 1].clone().sub(v[0]))); n.normalize();
          for (const side of [1, -1]) {
            const f = P.length / 3; v.forEach(q => add(q, n.clone().multiplyScalar(side)));
            for (let i = 1; i < v.length - 1; i++) side > 0 ? tri(f, f + i, f + i + 1) : tri(f, f + i + 1, f + i);
          }
        }
      }
    }
    const g = new T.InstancedBufferGeometry(), set = (n, a, k) => g.setAttribute(n, new T.Float32BufferAttribute(a, k));
    set("position", P, 3); set("normal", N, 3); set("tint", C, 4); set("joint", J, 4); set("wave", W, 2); g.setIndex(I);
    return g;
  }

  const LIGHT = `uniform vec3 uSky,uLow,uSun,uDir,uTop,uRim,uEye,uMe; uniform float uFog,uBend,uT,uStars,uHole,uVeil,uSea,uRoad;
    vec3 roll(vec3 p){ if(uBend>0.){ vec2 d=p.xz-uMe.xz; p.y-=dot(d,d)/(2.*uBend);} return p; }
    vec3 air(vec3 d){ return mix(uRim,uTop,pow(clamp(d.y,0.,1.),.55)); }
    vec3 haze(vec3 c,vec3 p){ vec3 d=p-uEye; float l=length(d); d/=l; float k=1.-exp(-pow(l*uFog,1.5));
      vec3 a=air(vec3(d.x,max(d.y,0.),d.z)); a+=uSun*.35*pow(max(0.,dot(d,uDir)),6.)*(1.-uStars); return mix(c,a,k); }`;
  const crowd = new T.ShaderMaterial({ uniforms: U, side: T.FrontSide,
    vertexShader: LIGHT + `attribute vec4 tint,joint,at,turn,move; attribute vec2 wave; varying vec4 vC; varying vec3 vN,vP;
      vec3 spin(vec3 p,vec4 q){ return p+2.*cross(q.xyz,cross(q.xyz,p)+q.w*p); }
      vec3 rx(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(p.x,p.y*c-p.z*s,p.y*s+p.z*c); }
      vec3 rz(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(p.x*c-p.y*s,p.x*s+p.y*c,p.z); }
      void main(){ vec3 p=position,n=normal; float ph=move.x,sw=move.y,j=joint.w;
        if(j>.5&&j<2.5){ float a=(j<1.5?-1.:1.)*(sin(ph)*sw+.08); p=rz(p-joint.xyz,a)+joint.xyz; n=rz(n,a); }
        else if(j>2.5&&j<4.5){ float a=(j<3.5?1.:-1.)*sin(ph)*sw; p=rx(p-joint.xyz,a)+joint.xyz; n=rx(n,a); }
        else if(j>4.5){ float k=sin(ph); p.xz*=1.+.16*k; p.y*=1.-.1*k; }
        float tail=clamp(.25-p.z,0.,1.)+clamp(-p.y-.2,0.,1.), b=sin(ph+p.z*4.+p.y*3.)*.16*abs(wave.x)*tail;
        if(wave.x>0.) p.x+=b; else p.y+=b;
        if(wave.y>0.&&float(gl_InstanceID)>=wave.y) p=vec3(0.);
        vP=roll(at.xyz+spin(p*at.w,turn)); vN=spin(n,turn); vC=vec4(tint.rgb*(.9+.2*move.w),tint.a);
        gl_Position=projectionMatrix*viewMatrix*vec4(vP,1.); }`,
    fragmentShader: LIGHT + `varying vec4 vC; varying vec3 vN,vP;
      void main(){ vec3 n=normalize(vN), c=vC.rgb*(mix(uLow,uSky,n.y*.5+.5)+uSun*max(0.,dot(n,uDir)))+vC.rgb*vC.a*1.8;
        gl_FragColor=vec4(haze(c,vP),1.);
        #include <encodings_fragment>
      }` });
  const land = new T.ShaderMaterial({ uniforms: U,
    vertexShader: LIGHT + `attribute vec3 tint; varying vec3 vC,vN,vP,vW;
      void main(){ vec3 p=position,n=normal; if(uSea>0.){ float a=p.x*.11+uT*.9,b=p.z*.16-uT*1.1+p.x*.05,c=(p.x-p.z)*.31+uT*1.7;
          p.y=.55*sin(a)+.45*sin(b)+.2*sin(c); n=normalize(vec3(-(.0605*cos(a)+.0225*cos(b)+.062*cos(c)),1.,-(.072*cos(b)-.062*cos(c)))); }
        vW=p; vP=roll(p); vN=n; vC=tint; gl_Position=projectionMatrix*viewMatrix*vec4(vP,1.); }`,
    fragmentShader: LIGHT + `varying vec3 vC,vN,vP,vW;
      float h2(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
      float ns(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y); }
      void main(){ vec3 n=normalize(vN),c=vC; float g=ns(vW.xz*.9)*.6+ns(vW.xz*3.1)*.4; c*=.86+.28*g;
        if(uRoad>0.){ float x=34.*sin(vW.z/110.)+14.*sin(vW.z/47.),d=abs(vW.x-x); c=mix(c,vec3(.05,.05,.06)*(.8+.4*g),1.-smoothstep(3.6,4.4,d));
          c=mix(c,vec3(.7),(1.-smoothstep(.08,.16,abs(d-3.3)))*.8); }
        vec3 l=mix(uLow,uSky,n.y*.5+.5)+uSun*max(0.,dot(n,uDir)); c*=l;
        if(uSea>0.){ vec3 e=normalize(uEye-vP); vec3 m=normalize(n+vec3(ns(vW.xz*1.3+uT*.6)-.5,0.,ns(vW.zx*1.3-uT*.5)-.5)*.35);
          float f=.04+.96*pow(1.-max(0.,dot(m,e)),4.); vec3 r=reflect(-e,m); r.y=abs(r.y); c=mix(c,air(r),f*.85)+uSun*pow(max(0.,dot(r,uDir)),90.)*.9; c+=vec3(.5)*smoothstep(.75,1.15,vW.y+g*.35)*.5; }
        gl_FragColor=vec4(haze(c,vP),1.);
        #include <encodings_fragment>
      }` });
  const heaven = new T.Mesh(new T.SphereGeometry(1, 48, 32), new T.ShaderMaterial({ uniforms: U, side: T.BackSide, depthWrite: false, depthTest: false,
    vertexShader: `varying vec3 vD; void main(){ vD=position; gl_Position=projectionMatrix*vec4(mat3(viewMatrix)*position,1.); }`,
    fragmentShader: LIGHT + `varying vec3 vD; float h3(vec3 p){ return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453); }
      void main(){ vec3 d=normalize(vD),c=air(d); float s=max(0.,dot(d,uDir));
        if(uStars>0.){ vec3 q=d*70.,i=floor(q); float r=h3(i),k=length(fract(q)-.5); if(r>.965) c+=vec3(1.,.95,.9)*(1.-smoothstep(.0,.09+.12*(r-.965)*28.,k))*.9; }
        if(uHole>0.){ vec3 o=normalize(vec3(-.35,.42,.8)); float a=acos(clamp(dot(d,o),-1.,1.)); vec3 u=normalize(cross(o,vec3(.25,1.,0.))); vec3 v=cross(o,u); vec2 e=vec2(dot(d,u),dot(d,v)*3.6);
          float disc=length(e); float ring=smoothstep(.17,.22,disc)*(1.-smoothstep(.24,.6,disc)); float halo=exp(-pow((a-.135)*45.,2.)); float dark=1.-smoothstep(.115,.13,a); float front=step(0.,-dot(d,v));
          c=mix(c,vec3(0.),dark); c+=vec3(1.,.55,.25)*ring*(1.-dark*(1.-front))*1.3+vec3(1.,.75,.5)*halo; }
        else c+=uSun*(pow(s,900.)*3.+pow(s,24.)*.16*(1.-uStars*.6));
        if(uVeil>0.){ float y=d.y+.33; vec3 b=mix(vec3(.05,.2,.42),vec3(.25,.6,.9),smoothstep(-.35,0.,y)); c=mix(b,c,smoothstep(-.004,.004,y)); c+=vec3(.3,.65,1.)*exp(-max(0.,y)*26.)*step(0.,y)*.9; }
        gl_FragColor=vec4(c,1.);
        #include <encodings_fragment>
      }` })); heaven.frustumCulled = false; heaven.renderOrder = -10; scene.add(heaven);
  const sunL = new T.DirectionalLight(0xffffff, 1), hemi = new T.HemisphereLight(0xffffff, 0x444444, 1); scene.add(sunL, sunL.target, hemi);

  // Your light, and the soft shadows under things that stand on the ground.
  const glowTex = (() => { const c = document.createElement("canvas"); c.width = c.height = 64; const x = c.getContext("2d"), g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, "#fff"); g.addColorStop(.18, "rgba(255,236,190,.95)"); g.addColorStop(.4, "rgba(255,200,110,.35)"); g.addColorStop(1, "rgba(255,180,80,0)"); x.fillStyle = g; x.fillRect(0, 0, 64, 64); return new T.CanvasTexture(c); })();
  const wisp = new T.Sprite(new T.SpriteMaterial({ map: glowTex, blending: T.AdditiveBlending, depthWrite: false, transparent: true, fog: false })); scene.add(wisp);
  const shade = new T.InstancedMesh(new T.CircleGeometry(1, 20).rotateX(-PI / 2), new T.MeshBasicMaterial({ color: 0x120c1c, transparent: true, opacity: .34, depthWrite: false }), 32); shade.frustumCulled = false; scene.add(shade);

  // ---- one crowd of anything ----
  function crowdOf(parts, n) {
    const g = build(parts), a = { at: new Float32Array(n * 4), turn: new Float32Array(n * 4), move: new Float32Array(n * 4) };
    for (const k in a) g.setAttribute(k, new T.InstancedBufferAttribute(a[k], 4).setUsage(T.DynamicDrawUsage));
    g.instanceCount = 0; const m = new T.Mesh(g, crowd); m.frustumCulled = false; scene.add(m);
    return { m, ...a, show(n) { g.instanceCount = n; for (const k of ["at", "turn", "move"]) g.attributes[k].needsUpdate = true; }, drop() { scene.remove(m); g.dispose(); } };
  }

  // ---- state ----
  let W = null, groups = [], keeper = null, props = [], field = null, aim = null, lock = true, fov = 55, time = 0, fieldAt = [1e9, 1e9];
  const me = new V3(), vel = new V3(), look = { yaw: 0, pitch: 0 }, seen = new Set();
  try { JSON.parse(localStorage.getItem("elsewhere.living.seen") || "[]").forEach(x => seen.add(x)); } catch (e) { /* private browsing */ }
  const floorAt = (x, z) => W.ground(x, z, time);

  class Group {
    constructor(c, i) {
      this.c = c; this.i = i; this.out = false; this.level = 0; this.fade = 0; this.last = me.clone(); this.mid = new V3(); this.wide = 5; this.near = 1e9;
      this.sw = new S.Swarm(c.swarm, c.count, 1, [0, 0, 0], c.range, c.low, c.high, (x, z) => c.sky ? max(this.level, floorAt(x, z) + 4 - c.low) : floorAt(x, z), c.tune);
      this.crowd = crowdOf(c.parts, c.count); this.face = Array.from({ length: c.count }, () => new V3()); this.lean = new Float32Array(c.count); this.phase = Float32Array.from(this.sw.own, o => o * 40);
    }
    settle(angle, r) {
      this.level = this.c.sky ? me.y : 0; this.last.copy(me); this.sw.settle([me.x + sin(angle) * r, this.level, me.z + cos(angle) * r], (Math.random() * 1e9) >>> 0);
      this.face.forEach(f => f.set(0, 0, 0)); this.fade = 0; this.out = true;
    }
    tick(dt) {
      const c = this.c, s = this.sw, R = s.rule, esc = c.way === "escort", pace = vel.length();
      const hx = me.x - s.home[0], hz = me.z - s.home[2];
      if (!esc && this.out && hypot(hx, hz) > c.leave) { this.fade -= dt * 1.2; if (this.fade <= 0) this.settle(Math.atan2(vel.x, vel.z) + (Math.random() - .5) * 2, min(c.leave * .8, c.range * .7 + c.near * .8 + pace * 2)); }
      else this.fade = min(1, this.fade + dt * 1.2);
      if (esc) { s.carry(me.x - this.last.x, c.sky ? me.y - this.last.y : 0, me.z - this.last.z); this.last.copy(me); if (c.sky) this.level = me.y; }
      const stalks = R.flat && !esc && R.fear < 10; s.quarry = null; s.threats = [];
      if (stalks && pace < 5 && hypot(hx, hz) < c.range + 30) s.quarry = [me.x, me.z, 13]; else s.threats = [[me.x, me.y, me.z, stalks ? 4 : esc ? .6 : 1]];
      s.step(dt); this.pose(dt, esc ? vel : null);
    }
    pose(dt, lead) {
      const c = this.c, s = this.sw, R = s.rule, P = s.pos, V = s.vel, k = 1 - Math.exp(-dt * 7), up = new V3(0, 1, 0), go = new V3(), was = new V3(), x = new V3(), y = new V3(), M = new T.Matrix4(), Q = new T.Quaternion(), L = new T.Quaternion(), Z = new V3(0, 0, 1);
      let best = 1e9; const mid = new V3();
      for (let i = 0; i < c.count; i++) {
        const o = i * 3, q = i * 4, own = s.own[i], al = s.alarm[i]; let px = P[o], py = P[o + 1], pz = P[o + 2], swing = c.amp * PI / 180, rate = c.beat;
        go.set(V[o], V[o + 1], V[o + 2]); const vx = V[o], vz = V[o + 2]; if (lead) go.add(lead); const speed = go.length();
        if (R.flat && c.gait !== "leap") {
          const h = max(.01, hypot(vx, vz)), rise = floorAt(px + go.x / max(speed, .01), pz + go.z / max(speed, .01)) - floorAt(px, pz);
          go.y = 0; go.normalize(); go.y = clamp(rise, -.9, .9); rate *= clamp(speed / (R.fast * .55), .25, 1.7); swing *= clamp((speed - .15) / 2.5, 0, 1);
        } else if (c.gait === "leap") { const ph = time * rate * PI * .8 + own * 6.28; py += (sin(ph) * 1.5 - .75) * c.scale; go.y = 0; go.normalize(); go.y = cos(ph) * .75; }
        else if (c.gait === "fly") { const work = clamp(.55 + V[o + 1] / R.slow * 1.6 + al, 0, 1); swing *= .25 + .75 * work; rate *= .75 + .35 * work + .3 * al; }
        this.phase[i] = (this.phase[i] + dt * rate * TAU) % (TAU * 1000);
        const f = this.face[i]; if (go.lengthSq() > 1e-6) go.normalize(); else go.copy(f); if (f.lengthSq() < .1) f.copy(go.lengthSq() ? go : Z);
        was.copy(f); f.lerp(go, k).normalize(); const veer = dt > 0 ? (was.z * f.x - was.x * f.z) / dt : 0;
        this.lean[i] = mix(this.lean[i], R.flat ? 0 : clamp(-veer * 32, -55, 55), k);
        if (c.gait === "drift") Q.setFromUnitVectors(up, y.copy(up).multiplyScalar(2.5).add(f).normalize());
        else { x.crossVectors(up, f).normalize(); y.crossVectors(f, x); Q.setFromRotationMatrix(M.makeBasis(x, y, f)).multiply(L.setFromAxisAngle(Z, this.lean[i] * PI / 180)); }
        const A = this.crowd; A.at[q] = px; A.at[q + 1] = py; A.at[q + 2] = pz; A.at[q + 3] = c.scale * max(0, this.fade) * (.88 + .24 * own);
        A.turn[q] = Q.x; A.turn[q + 1] = Q.y; A.turn[q + 2] = Q.z; A.turn[q + 3] = Q.w; A.move[q] = this.phase[i]; A.move[q + 1] = swing; A.move[q + 2] = al; A.move[q + 3] = own;
        mid.x += px; mid.y += py; mid.z += pz; best = min(best, hypot(px - me.x, py - me.y, pz - me.z));
      }
      mid.divideScalar(c.count); let w = 0; for (let i = 0; i < c.count; i++) w += hypot(P[i * 3] - mid.x, P[i * 3 + 1] - mid.y, P[i * 3 + 2] - mid.z);
      this.mid.lerp(mid, this.out && this.fade > .2 ? min(1, dt * 3) : 1); this.wide = mix(this.wide, w / c.count, min(1, dt * 2)); this.near = best; this.crowd.show(c.count);
    }
  }

  // ---- places ----
  function enter(id, pick) {
    const next = SC.find(s => s.id === id) || SC[0]; W = next;
    groups.forEach(g => g.crowd.drop()); props.forEach(p => p.c.drop()); if (keeper) scene.remove(keeper.fig.root); if (field) { scene.remove(field); field.geometry.dispose(); field = null; }
    const L = W.look, set = (u, c) => U[u].value.copy(lin(c));
    set("uTop", L.top); set("uRim", L.rim); set("uSky", L.sky); set("uLow", L.low); set("uSun", L.sun); U.uSun.value.multiplyScalar(L.power); U.uDir.value.set(...L.dir).normalize(); U.uFog.value = L.fog;
    U.uStars.value = L.stars || 0; U.uHole.value = L.hole || 0; U.uVeil.value = L.veil || 0; U.uSea.value = W.sea || 0; U.uRoad.value = W.road || 0; U.uBend.value = W.bend || 0;
    sunL.color.copy(lin(L.sun)); sunL.intensity = L.power; hemi.color.copy(lin(L.sky)); hemi.groundColor.copy(lin(L.low));
    me.set(W.start[0], 0, W.start[1]); me.y = W.sky ? W.high : floorAt(me.x, me.z) + 2; vel.set(0, 0, 0); fieldAt = [1e9, 1e9];
    groups = LIVING.creatures.filter(c => c.world === W.world && (!W.only || W.only(c))).map((c, i) => new Group(c, i));
    props = W.props.map(([parts, gap, odds, size, sink]) => ({ c: crowdOf(parts, 700), gap, odds, size, sink }));
    if (W.fixed) W.fixed.forEach(([parts, x, z, size]) => { const c = crowdOf(parts, 1); c.at.set([x, floorAt(x, z), z, size]); c.turn.set([0, 0, 0, 1]); c.move.set([0, 0, 0, .5]); c.show(1); props.push({ c, fixed: true }); });
    const f = W.only && W.sky ? null : LIVING.folk.find(q => q.world === W.world); keeper = null;
    if (f) { const fig = new HavenKit.Figure(f.id, f.art), kx = W.start[0] + 5, kz = W.start[1] + (W.id === "pad" ? 4 : -7); fig.root.position.set(kx, floorAt(kx, kz), kz); scene.add(fig.root); keeper = { f, fig, x: kx, z: kz, line: -1 }; }
    HavenKit.setNight(!!L.stars);
    groups.forEach((g, i) => g.settle(i * 2.2 + .6, g.c.way === "escort" ? g.c.range * .5 : g.c.range * .5 + g.c.near * .6));
    lay(true); $("place").textContent = W.name; menus(); choose(pick || (groups[0] ? groups[0].c.id : f.id));
    try { localStorage.setItem("elsewhere.living.world", W.id); } catch (e) { /* fine */ }
  }

  /** Ground and scenery round you, remade when you've gone a few steps. */
  function lay(force) {
    const n = 150, cell = W.cell, jump = cell * 10, cx = Math.round(me.x / jump) * jump, cz = Math.round(me.z / jump) * jump;
    if (!force && cx === fieldAt[0] && cz === fieldAt[1]) return; fieldAt = [cx, cz];
    if (!W.none) {
      if (!field) {
        const g = new T.BufferGeometry(), I = []; for (const [k, s] of [["position", 3], ["normal", 3], ["tint", 3]]) g.setAttribute(k, new T.BufferAttribute(new Float32Array(n * n * s), s));
        for (let i = 0; i < n - 1; i++) for (let j = 0; j < n - 1; j++) { const a = i * n + j; I.push(a, a + n, a + 1, a + 1, a + n, a + n + 1); }
        g.setIndex(I); field = new T.Mesh(g, land); field.frustumCulled = false; scene.add(field);
      }
      const A = field.geometry.attributes, c = new T.Color(), cache = {}, H = new Float32Array((n + 2) * (n + 2)), at = (i, j) => H[(i + 1) * (n + 2) + j + 1];
      for (let i = -1; i <= n; i++) for (let j = -1; j <= n; j++) H[(i + 1) * (n + 2) + j + 1] = W.ground(cx + (j - n / 2) * cell, cz + (i - n / 2) * cell, 0);
      for (let i = 0; i < n; i++) for (let j = 0; j < n; j++) {
        const x = cx + (j - n / 2) * cell, z = cz + (i - n / 2) * cell, h = at(i, j), sx = (at(i, j - 1) - at(i, j + 1)) / (2 * cell), sz = (at(i - 1, j) - at(i + 1, j)) / (2 * cell), l = hypot(sx, 1, sz), o = (i * n + j) * 3;
        A.position.array.set([x, h, z], o); A.normal.array.set([sx / l, 1 / l, sz / l], o);
        const [t] = W.tint(x, z, h, hypot(sx, sz)); c.copy(cache[t] || (cache[t] = lin(t))); A.tint.array.set([c.r, c.g, c.b], o);
      }
      for (const k in A) A[k].needsUpdate = true;
    }
    props.forEach((p, w) => {
      if (p.fixed) return; let k = 0; const reach = min(12, Math.ceil((W.sky ? 1000 : cell * n * .5) / p.gap)), a = Math.round(cx / p.gap), b = Math.round(cz / p.gap);
      for (let i = -reach; i <= reach; i++) for (let j = -reach; j <= reach; j++) {
        const u = a + i, v = b + j, r = q => SC.hash(u * 31 + w * 977 + q * 131, v * 17 + q * 57 + w); if (r(1) > p.odds || k >= 700) continue;
        const x = (u + r(2) - .5) * p.gap, z = (v + r(3) - .5) * p.gap; if (hypot(x - W.start[0], z - W.start[1]) < (W.clear || 0) || (W.ok && !W.ok(x, z))) continue;
        const yaw = r(4) * PI, s = p.size * (.65 + .7 * r(5)); p.c.at.set([x, W.ground(x, z, 0) - p.sink * (W.sky ? 1 : s) + (W.drift || 0) * (r(6) - .5) * 2, z, s], k * 4); p.c.turn.set([0, sin(yaw), 0, cos(yaw)], k * 4); p.c.move.set([r(7) * 6, 0, 0, r(8)], k * 4); k++;
      }
      p.c.show(k);
    });
  }

  // ---- choosing and words ----
  const NOUN = { flock: "a flock", shoal: "a shoal", pack: "a pack", herd: "a herd" };
  const people = () => keeper ? [keeper.f] : [];
  function menus() {
    const fill = (nav, list, on) => { nav.textContent = ""; for (const [id, name, go] of list) { const b = document.createElement("button"); b.type = "button"; b.textContent = name; b.dataset.id = id; b.onclick = () => { go(); b.scrollIntoView({ block: "nearest", inline: "center" }); }; nav.append(b); } mark(nav, on); const b = nav.querySelector('[aria-pressed=true]'); if (b) nav.scrollLeft = b.offsetLeft - (nav.clientWidth - b.offsetWidth) / 2; };
    fill($("worlds"), SC.map(s => [s.id, s.name, () => enter(s.id)]), W.id);
    fill($("beasts"), [...groups.map(g => [g.c.id, g.c.name, () => choose(g.c.id)]), ...people().map(f => [f.id, f.name, () => choose(f.id)])], aim && aim.id);
    tally();
  }
  const mark = (nav, id) => { for (const b of nav.children) b.setAttribute("aria-pressed", String(b.dataset.id === id)); };
  const tally = () => { $("tally").textContent = `${seen.size} of ${LIVING.creatures.length + LIVING.folk.length} met`; };
  function meet(id) { if (seen.has(id)) return; seen.add(id); tally(); try { localStorage.setItem("elsewhere.living.seen", JSON.stringify([...seen])); } catch (e) { /* fine */ } }

  /** Put you somewhere with a good view of them, looking their way. */
  function choose(id) {
    const g = groups.find(q => q.c.id === id); lock = true; vel.set(0, 0, 0); push.set(0, 0);
    if (g) {
      aim = { id, g }; $("name").textContent = g.c.name; $("says").textContent = g.c.says; $("name").title = `${g.c.count}, ${NOUN[g.c.swarm]}`; $("talk").hidden = true;
      if (g.c.way !== "escort") {
        const R = g.sw.rule, stalks = R.flat && R.fear < 10, d = stalks ? 0 : g.c.range * .3 + R.fear * 1.05, a = look.yaw;
        const sun = W.face !== undefined ? W.face : Math.atan2(W.look.dir[0], W.look.dir[2]) + 2.2;   // light from the side, not in your eyes
        g.settle(d ? sun : a, d ? min(d, g.c.leave * .8) : 18); look.yaw = d ? sun : a;
      } else { g.settle(0, g.c.range * .3); look.yaw = Math.atan2(W.look.dir[0], W.look.dir[2]) + 2; }
      look.pitch = 0;
    } else if (keeper) {
      aim = { id, k: keeper }; const a = W.id === "pad" ? 2.6 : Math.atan2(W.look.dir[0], W.look.dir[2]) + PI + .5; me.set(keeper.x - sin(a) * 3, 0, keeper.z - cos(a) * 3); me.y = floorAt(me.x, me.z) + 1.6; look.yaw = a;
      $("name").textContent = keeper.f.name; $("says").textContent = keeper.f.role + "."; $("talk").hidden = false; lay();
    }
    mark($("beasts"), id);
  }
  $("talk").onclick = () => { if (!keeper) return; keeper.line = (keeper.line + 1) % keeper.f.lines.length; $("says").textContent = "“" + keeper.f.lines[keeper.line] + "”"; keeper.fig.talking = true; clearTimeout(keeper.hush); const k = keeper; keeper.hush = setTimeout(() => { k.fig.talking = false; }, 2600); meet(keeper.f.id); };

  // ---- hands: left thumb moves, right thumb looks; W A S D and I J K L; or a controller ----
  const push = new T.Vector2(), keys = new Set(), hold = new Map(), stick = $("stick");
  canvas.addEventListener("pointerdown", e => {
    try { canvas.setPointerCapture(e.pointerId); } catch (x) { /* gone already */ }
    const move = e.clientX < innerWidth / 2 && ![...hold.values()].some(h => h.move); hold.set(e.pointerId, { move, x: e.clientX, y: e.clientY });
    if (move) { stick.hidden = false; stick.style.left = e.clientX + "px"; stick.style.top = e.clientY + "px"; stick.firstElementChild.style.transform = ""; }
  });
  canvas.addEventListener("pointermove", e => {
    const h = hold.get(e.pointerId); if (!h) return; let dx = e.clientX - h.x, dy = e.clientY - h.y;
    if (h.move) { const l = max(1, hypot(dx, dy) / 52); dx /= l; dy /= l; push.set(dx / 52, -dy / 52); stick.firstElementChild.style.transform = `translate(${dx}px,${dy}px)`; }
    else { if (abs(dx) + abs(dy) > 1) lock = false; look.yaw -= dx * .006; look.pitch -= dy * .005; h.x = e.clientX; h.y = e.clientY; }
  });
  for (const n of ["pointerup", "pointercancel"]) canvas.addEventListener(n, e => { const h = hold.get(e.pointerId); hold.delete(e.pointerId); if (h && h.move) { push.set(0, 0); stick.hidden = true; } });
  addEventListener("keydown", e => { if (e.metaKey || e.ctrlKey || e.altKey) return; keys.add(e.code); });
  addEventListener("keyup", e => keys.delete(e.code)); addEventListener("blur", () => keys.clear());

  function hands(dt) {
    const k = (a, b) => (keys.has(a) ? 1 : 0) - (keys.has(b) ? 1 : 0); let x = push.x + k("KeyD", "KeyA"), y = push.y + k("KeyW", "KeyS"), lx = k("KeyL", "KeyJ"), ly = k("KeyI", "KeyK");
    const pad = navigator.getGamepads ? [...navigator.getGamepads()].find(Boolean) : null, dead = v => abs(v || 0) < .16 ? 0 : v;
    if (pad) { x += dead(pad.axes[0]); y -= dead(pad.axes[1]); lx += dead(pad.axes[2]); ly -= dead(pad.axes[3]); }
    if (lx || ly) { lock = false; look.yaw -= lx * dt * 1.9; look.pitch += ly * dt * 1.4; }
    const l = max(1, hypot(x, y)); return [x / l, y / l];
  }

  const eye = new V3(), want = new V3();
  function tick(dt) {
    time += dt; const [x, y] = hands(dt), esc = aim && aim.g && aim.g.c.way === "escort", fly = W.sky, top = W.cruise * 1.5;
    const f = new V3(sin(look.yaw), 0, cos(look.yaw)), r = new V3(-f.z, 0, f.x);
    if (fly) { const c = cos(look.pitch); f.set(f.x * c, sin(look.pitch), f.z * c); }
    want.set(0, 0, 0).addScaledVector(f, y * top).addScaledVector(r, x * top);
    if (esc && lock && !x && !y) { const a = cruise; want.set(sin(a) * W.cruise, 0, cos(a) * W.cruise); } else if (hypot(x, y) > .1) cruise = Math.atan2(want.x, want.z);
    vel.lerp(want, 1 - Math.exp(-dt * 3)); if (!fly) vel.y = 0;
    me.addScaledVector(vel, dt); if (fly) me.y = clamp(me.y, W.high - 60, W.high + 160); else me.y = mix(me.y, floorAt(me.x, me.z) + (aim && aim.k ? 1.6 : 2.2), min(1, dt * 8));
    lay(); for (const g of groups) { g.tick(dt); if (g.near < g.c.near) meet(g.c.id); }

    let zoom = 55, back = aim && aim.k ? .6 : 6, yawTo = null, pitchTo = 0;
    if (aim && lock) {
      if (aim.k) { yawTo = Math.atan2(keeper.x - me.x, keeper.z - me.z); pitchTo = -.02; zoom = 50; }
      else {
        // Everyone else: look from the camera towards the middle of the group, and step back if they are all round you.
        const g = aim.g, m = g.mid, dx = m.x - cam.position.x, dz = m.z - cam.position.z, d = max(3, hypot(dx, dz)), near = hypot(m.x - me.x, m.z - me.z);
        yawTo = Math.atan2(dx, dz); pitchTo = clamp(Math.atan2(m.y - bend(m.x, m.z) - cam.position.y, d), -.5, .6) - .04;
        if (g.sw.quarry) { back = 32; yawTo = look.yaw + dt * .3; pitchTo = -.6; zoom = 60; }
        else if (esc) { back = g.wide * 1.1 + 4; if (g.sw.rule.flat) pitchTo = -.24; zoom = 50; }
        else { back = clamp(g.wide * 1.7 + 6 - near, 6, 18); zoom = clamp(Math.atan(g.wide * 1.35 / d) * 360 / PI, 20, 58) * (cam.aspect < 1 ? 1.25 : 1); }
      }
      if (yawTo !== null) { const e = Math.atan2(sin(yawTo - look.yaw), cos(yawTo - look.yaw)); look.yaw += e * min(1, dt * 2.2); } look.pitch += (pitchTo - look.pitch) * min(1, dt * 2.2);
    }
    look.pitch = clamp(look.pitch, -1.1, 1.1); fov += (clamp(zoom, 18, 62) - fov) * min(1, dt * 2);
    if (keeper) { keeper.fig.look = hypot(me.x - keeper.x, me.z - keeper.z) < 9 ? cam.position : null; if (keeper.fig.look) keeper.fig.face(cam.position.x, cam.position.z); keeper.fig.update(dt); keeper.fig.root.position.y = floorAt(keeper.x, keeper.z) - bend(keeper.x, keeper.z); }
    dolly += (back - dolly) * min(1, dt * 2); frame(dolly);
  }
  let cruise = .4, dolly = 6;
  const bend = (x, z) => W.bend ? ((x - me.x) ** 2 + (z - me.z) ** 2) / (2 * W.bend) : 0;

  function frame(back) {
    const c = cos(look.pitch); eye.set(sin(look.yaw) * c, sin(look.pitch), cos(look.yaw) * c); cam.position.copy(me).addScaledVector(eye, -back); cam.position.y += back * .12;
    if (!W.sky) cam.position.y = max(cam.position.y, floorAt(cam.position.x, cam.position.z) - bend(cam.position.x, cam.position.z) + .9);
    // The words sit over the bottom of the picture, so look a little low to lift the subject clear of them.
    cam.up.set(0, 1, 0); cam.lookAt(want.copy(cam.position).add(eye)); cam.fov = fov; cam.near = back < 1 ? .2 : .5; cam.updateProjectionMatrix(); cam.projectionMatrix.elements[9] -= .28; cam.projectionMatrixInverse.copy(cam.projectionMatrix).invert();
    U.uT.value = time; U.uEye.value.copy(cam.position); U.uMe.value.copy(me);
    wisp.position.copy(me); wisp.scale.setScalar((.4 + back * .035 + .05 * sin(time * 2.3)) * min(1, fov / 50)); wisp.visible = back > 1;
    let k = 0; const m = new T.Matrix4(), q = new T.Quaternion(), n = new V3(), put = (x, z, s) => { if (k >= 32) return; const e = .5; n.set((floorAt(x - e, z) - floorAt(x + e, z)), 2 * e, (floorAt(x, z - e) - floorAt(x, z + e))).normalize(); m.compose(want.set(x, floorAt(x, z) + .06 - bend(x, z), z), q.setFromUnitVectors(cam.up, n), new V3(s, 1, s)); shade.setMatrixAt(k++, m); };
    if (keeper) put(keeper.x, keeper.z, .55); for (const g of groups) if (g.sw.rule.flat && g.c.gait === "run") for (let i = 0; i < g.c.count; i++) put(g.sw.pos[i * 3], g.sw.pos[i * 3 + 2], .55 * g.c.scale * max(0.01, g.fade));
    shade.count = k; shade.instanceMatrix.needsUpdate = true; gl.render(scene, cam);
  }

  let sharp = min(devicePixelRatio || 1, 2), slow = 0;
  const size = () => { gl.setPixelRatio(sharp); gl.setSize(innerWidth, innerHeight, false); cam.aspect = innerWidth / innerHeight; };
  addEventListener("resize", size); size();
  let from = "wend"; try { from = localStorage.getItem("elsewhere.living.world") || from; } catch (e) { /* fine */ }
  enter(from); $("wait").hidden = true;
  if (matchMedia("(pointer: fine)").matches) $("how").textContent = "W A S D flies your light, I J K L looks round, or drag. Fly at them and see what they do.";
  let then = 0; const loop = now => {
    requestAnimationFrame(loop); const dt = min(.05, (now - then) / 1000 || 0); then = now; if (window.LIVING_TEST) return;
    if (dt > .028) { if (++slow > 45 && sharp > 1) { sharp = max(1, sharp - .5); slow = 0; size(); } } else slow = max(0, slow - 1);
    tick(dt);
  }; requestAnimationFrame(loop);
  window.LivingPreview = { enter, choose, tick, get seen() { return seen; }, me, look, groups: () => groups, scenes: SC, gl, scene, cam, set push(v) { push.set(...v); } };
}
