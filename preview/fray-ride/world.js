// Builds one place: terrain, sky, water, scenery, grass and weather. Mechanics of the shape come from fields.js,
// every colour from art.js LOOKS.
import * as THREE from 'three';
import * as ART from './art.js';
import { rng, makeNoise, smooth } from './noise.js';

export class World {
  constructor(scene, field, look, quality) {
    this.scene = scene; this.f = field; this.look = look; this.q = quality;
    this.root = new THREE.Group(); scene.add(this.root);
    this.buildHeights();
    if (window.Watch) window.Watch.g.shape(this); // the watched ride has weathered mountains
    this.buildTerrain();
    this.buildFarRing();
    this.buildSky();
    if (field.water != null) this.buildWater();
    this.buildScenery();
    this.buildGrass();
    this.buildWeather();
    this.buildSpecials();
  }

  buildHeights() {
    const f = this.f, n = f.res + 1, size = f.size;
    this.n = n; this.H = new Float32Array(n * n);
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const x = -size / 2 + i / f.res * size, z = -size / 2 + j / f.res * size;
      this.H[j * n + i] = f.height(x, z);
    }
  }
  // Bilinear height lookup used by everything that stands on the ground.
  groundY = (x, z) => {
    const f = this.f, n = this.n;
    let gx = (x / f.size + 0.5) * f.res, gz = (z / f.size + 0.5) * f.res;
    gx = Math.min(f.res - 0.001, Math.max(0, gx)); gz = Math.min(f.res - 0.001, Math.max(0, gz));
    const i = gx | 0, j = gz | 0, u = gx - i, v = gz - j;
    const a = this.H[j * n + i], b = this.H[j * n + i + 1], c = this.H[(j + 1) * n + i], d = this.H[(j + 1) * n + i + 1];
    return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v;
  };
  slopeAt(x, z) {
    const e = this.f.size / this.f.res;
    const dx = this.groundY(x + e, z) - this.groundY(x - e, z), dz = this.groundY(x, z + e) - this.groundY(x, z - e);
    return Math.hypot(dx, dz) / (2 * e);
  }
  waterDepth(x, z) { return this.f.water == null ? 0 : Math.max(0, this.f.water - this.groundY(x, z)); }

  buildTerrain() {
    const f = this.f, L = this.look.ground, n = this.n;
    const geo = new THREE.PlaneGeometry(f.size, f.size, f.res, f.res); geo.rotateX(-Math.PI / 2);
    const pos = geo.attributes.position;
    for (let i = 0; i < pos.count; i++) pos.setY(i, this.H[i]);
    geo.computeVertexNormals();
    const nor = geo.attributes.normal, col = new Float32Array(pos.count * 3);
    const c = {}; for (const k in L) c[k] = new THREE.Color(L[k]);
    const tmp = new THREE.Color(), nz = makeNoise(5);
    for (let i = 0; i < pos.count; i++) {
      const x = pos.getX(i), y = pos.getY(i), z = pos.getZ(i);
      const slope = Math.sqrt(1 - Math.min(1, nor.getY(i) ** 2)) / Math.max(0.05, nor.getY(i));
      const g = f.ground(x, z, y, slope);
      tmp.copy(c.grass).lerp(c.dry, smooth(-0.3, 0.6, nz.fbm(x / 90, z / 90, 3)) * 0.7);
      if (g.accent) tmp.lerp(c.accent, Math.min(1, g.accent));
      if (g.mud) tmp.lerp(c.mud, Math.min(1, g.mud));
      if (g.sand) tmp.lerp(c.sand, Math.min(1, g.sand));
      tmp.lerp(c.rock, smooth(0.55, 1.1, slope));
      const snowLine = this.f.id === 'pass' ? 70 : this.f.id === 'steppe' ? 260 : 170;
      tmp.lerp(c.snow, smooth(snowLine, snowLine + 40, y + nz.fbm(x / 50, z / 50) * 25) * (1 - smooth(0.9, 1.4, slope) * 0.6));
      const ao = 0.88 + 0.12 * nz.fbm(x / 9, z / 9, 2);
      col[i * 3] = tmp.r * ao; col[i * 3 + 1] = tmp.g * ao; col[i * 3 + 2] = tmp.b * ao;
    }
    geo.setAttribute('color', new THREE.BufferAttribute(col, 3));
    const mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95, metalness: 0 });
    this.terrain = new THREE.Mesh(geo, mat); this.terrain.receiveShadow = true;
    this.root.add(this.terrain);
    // heights + grass amount as a texture, read by the grass shader
    const tex = new Float32Array(n * n * 4);
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const k = j * n + i, x = -f.size / 2 + i / f.res * f.size, z = -f.size / 2 + j / f.res * f.size, h = this.H[k];
      const sl = Math.sqrt(1 - Math.min(1, nor.getY(k) ** 2)) / Math.max(0.05, nor.getY(k));
      const g = f.ground(x, z, h, sl);
      let gr = f.grass(x, z, h) * (1 - smooth(0.5, 0.8, sl)) * (1 - Math.min(1, (g.mud || 0) * 1.2)) * (1 - Math.min(1, (g.sand || 0) * 1.5));
      if (f.water != null && h < f.water + 0.1) gr = 0;
      tex[k * 4] = h; tex[k * 4 + 1] = gr; tex[k * 4 + 2] = g.accent || 0; tex[k * 4 + 3] = 1;
    }
    this.hTex = new THREE.DataTexture(tex, n, n, THREE.RGBAFormat, THREE.FloatType);
    this.hTex.magFilter = this.hTex.minFilter = THREE.LinearFilter; this.hTex.needsUpdate = true;
  }

  buildFarRing() {
    const f = this.f, nz = makeNoise(77 + f.id.length);
    const inner = f.size * 0.45, outer = f.size * 2.4, segA = 160, segR = 24;
    const geo = new THREE.RingGeometry(inner, outer, segA, segR); geo.rotateX(-Math.PI / 2);
    const pos = geo.attributes.position, col = new Float32Array(pos.count * 3);
    const rock = new THREE.Color(this.look.ground.rock), snow = new THREE.Color(this.look.ground.snow), haze = new THREE.Color(this.look.fog.color), tmp = new THREE.Color();
    const tall = f.id === 'steppe' ? 1.3 : f.id === 'home' ? 0.6 : 1;
    for (let i = 0; i < pos.count; i++) {
      const x = pos.getX(i), z = pos.getZ(i), r = Math.hypot(x, z);
      const t = smooth(inner, inner + f.size * 0.6, r);
      const ridge = Math.pow(nz.ridge(x / 700, z / 700, 5), 1.3);
      let h = -40 + t * (120 + ridge * 620 * tall) * (f.id === 'home' && z > 0 ? 0.05 : 1);
      if (f.id === 'home' && z > 0) h = Math.min(h, -6);
      pos.setY(i, h);
      tmp.copy(rock).lerp(snow, smooth(260, 420, h + ridge * 60)).lerp(haze, 0.35 + 0.4 * smooth(inner, outer, r));
      col[i * 3] = tmp.r; col[i * 3 + 1] = tmp.g; col[i * 3 + 2] = tmp.b;
    }
    geo.setAttribute('color', new THREE.BufferAttribute(col, 3)); geo.computeVertexNormals();
    const ring = new THREE.Mesh(geo, new THREE.MeshLambertMaterial({ vertexColors: true }));
    ring.position.y = -0.5; this.root.add(ring);
  }

  buildSky() {
    const S = this.look.sky;
    this.sunDir = new THREE.Vector3(...S.sunDir).normalize();
    const mat = new THREE.ShaderMaterial({
      side: THREE.BackSide, depthWrite: false, fog: false,
      uniforms: { uZen: { value: new THREE.Color(S.zenith) }, uHor: { value: new THREE.Color(S.horizon) }, uSun: { value: new THREE.Color(S.sun) },
        uSunDir: { value: this.sunDir }, uGlow: { value: S.sunGlow }, uTime: { value: 0 }, uFlash: { value: 0 }, uNight: { value: this.f.id === 'pass' ? 1 : 0 } },
      vertexShader: 'varying vec3 vDir; void main(){ vDir = normalize(position); vec4 p = projectionMatrix * modelViewMatrix * vec4(position,1.0); gl_Position = p.xyww; }',
      fragmentShader: `
        uniform vec3 uZen, uHor, uSun, uSunDir; uniform float uGlow, uTime, uFlash, uNight; varying vec3 vDir;
        float h(vec2 p){ return fract(sin(dot(p, vec2(127.1,311.7))) * 43758.5453); }
        float n(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
          return mix(mix(h(i),h(i+vec2(1,0)),f.x), mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x), f.y); }
        float fbm(vec2 p){ float s=0.0, a=0.5; for(int i=0;i<5;i++){ s+=a*n(p); p*=2.03; a*=0.5; } return s; }
        void main(){
          vec3 d = normalize(vDir); float e = max(d.y, 0.0);
          vec3 col = mix(uHor, uZen, pow(e, 0.55));
          float sd = max(dot(d, uSunDir), 0.0);
          col += uSun * (pow(sd, 8.0) * 0.35 * uGlow + pow(sd, 400.0) * 3.0);
          // clouds: a soft deck that thins toward the zenith
          vec2 cp = d.xz / max(d.y, 0.08) * 1.6 + vec2(uTime * 0.004, uTime * 0.002);
          float c = smoothstep(0.48, 0.85, fbm(cp));
          vec3 cloudCol = mix(uHor * 0.95, vec3(1.0), 0.35) * (0.75 + 0.5 * pow(sd, 3.0));
          col = mix(col, cloudCol, c * smoothstep(0.0, 0.18, d.y) * 0.75);
          // stars for the dusk pass
          if (uNight > 0.5) { float s = step(0.9985, h(floor(d.xz / max(d.y,0.05) * 220.0))); col += s * smoothstep(0.15, 0.6, d.y) * 0.9; }
          col = mix(col, uHor * 0.85, smoothstep(0.02, -0.12, d.y));
          col += vec3(0.75, 0.85, 1.0) * uFlash;
          gl_FragColor = vec4(col, 1.0);
        }`,
    });
    this.sky = new THREE.Mesh(new THREE.SphereGeometry(5000, 32, 16), mat);
    this.sky.frustumCulled = false; this.sky.renderOrder = -1;
    this.root.add(this.sky);
  }

  buildWater() {
    const W = this.look.water;
    const geo = new THREE.PlaneGeometry(this.f.size * 2.4, this.f.size * 2.4, 1, 1); geo.rotateX(-Math.PI / 2);
    const mat = new THREE.MeshStandardMaterial({ color: W.color, roughness: 0.12, metalness: 0.2, transparent: true, opacity: 0.86 });
    this.water = new THREE.Mesh(geo, mat); this.water.position.y = this.f.water; this.water.receiveShadow = true;
    this.root.add(this.water);
  }

  scatter(count, density, seed, cb) {
    const r = rng(seed), f = this.f; let placed = 0;
    for (let t = 0; t < count * 8 && placed < count; t++) {
      const x = (r() - 0.5) * f.size * 0.98, z = (r() - 0.5) * f.size * 0.98;
      const h = this.groundY(x, z), s = this.slopeAt(x, z);
      if (f.water != null && h < f.water + 0.3) continue;
      if (r() > density(x, z, h, s)) continue;
      cb(x, h, z, r); placed++;
    }
  }

  instanced(geo, list, { shadow = true, mat, tag } = {}) {
    if (!list.length) return null;
    const m = new THREE.InstancedMesh(geo, mat || new THREE.MeshLambertMaterial({ vertexColors: true }), list.length);
    list.forEach((M, i) => m.setMatrixAt(i, M));
    m.castShadow = shadow; m.receiveShadow = true; if (tag) m.userData = tag; this.root.add(m); return m;
  }

  buildScenery() {
    const f = this.f, q = this.q, kind = this.look.trees;
    const M = (x, y, z, s, yaw, tilt = 0) => new THREE.Matrix4().compose(new THREE.Vector3(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(tilt, yaw, tilt * 0.5)), new THREE.Vector3(s, s * (0.85 + 0.3 * Math.random()), s));
    if (kind !== 'none') {
      const variants = [[], [], []];
      this.scatter(Math.round(5000 * q), f.trees, 101, (x, h, z, r) => variants[(r() * 3) | 0].push(M(x, h - 0.3, z, 0.8 + r() * 0.9, r() * 6.28)));
      variants.forEach((v, i) => this.instanced(ART.treeGeometry(kind, i), v, { tag: { kind: 'tree', v: i } }));
    }
    const rocks = [];
    this.scatter(Math.round(1400 * q), f.rocks, 202, (x, h, z, r) => rocks.push(M(x, h - 0.4, z, 0.6 + r() * r() * 5, r() * 6.28, r() * 0.4)));
    this.instanced(ART.rockGeometry(3), rocks, { tag: { kind: 'rock' } });
    if (f.bushes) {
      const b = [];
      this.scatter(Math.round(3500 * q), f.bushes, 303, (x, h, z, r) => b.push(M(x, h - 0.1, z, 0.35 + r() * 0.5, r() * 6.28)));
      this.instanced(ART.bushGeometry(this.look.ground.accent), b, { shadow: false, tag: { kind: 'bush' } });
    }
  }

  buildGrass() {
    const G = this.look.grass, n = Math.round(42000 * Math.min(1, this.q));
    const blade = new THREE.BufferGeometry();
    // a tapered, slightly bent blade: 5 vertices, 3 triangles, y in 0..1
    const p = [-0.06, 0, 0, 0.06, 0, 0, -0.04, 0.5, 0.02, 0.04, 0.5, 0.02, 0, 1, 0.08];
    blade.setAttribute('position', new THREE.Float32BufferAttribute(p, 3));
    blade.setIndex([0, 1, 2, 1, 3, 2, 2, 3, 4]);
    const geo = new THREE.InstancedBufferGeometry().copy(blade);
    geo.instanceCount = n;
    const r = rng(9), off = new Float32Array(n * 4);
    this.grassW = 90;
    for (let i = 0; i < n; i++) { off[i * 4] = r() * this.grassW; off[i * 4 + 1] = r() * this.grassW; off[i * 4 + 2] = r() * 6.28; off[i * 4 + 3] = 0.5 + r(); }
    geo.setAttribute('aOff', new THREE.InstancedBufferAttribute(off, 4));
    const fog = this.scene.fog;
    this.grassMat = new THREE.ShaderMaterial({
      side: THREE.DoubleSide,
      uniforms: { uH: { value: this.hTex }, uSize: { value: this.f.size }, uW: { value: this.grassW }, uCam: { value: new THREE.Vector3() }, uTime: { value: 0 },
        uBase: { value: new THREE.Color(G.base) }, uTip: { value: new THREE.Color(G.tip) }, uAccent: { value: new THREE.Color(this.look.ground.accent) },
        uSun: { value: new THREE.Color(this.look.light.sun).multiplyScalar(0.55) }, uWater: { value: this.f.water ?? -999 },
        uPlayer: { value: new THREE.Vector3(0, -999, 0) },
        fogColor: { value: fog.color }, fogDensity: { value: fog.density } },
      vertexShader: `
        uniform sampler2D uH; uniform float uSize, uW, uTime, uWater; uniform vec3 uCam, uPlayer;
        attribute vec4 aOff; varying float vY; varying float vFog; varying float vAcc;
        void main(){
          vec2 wp = uCam.xz + mod(aOff.xy - uCam.xz + uW * 0.5, uW) - uW * 0.5;
          vec2 uv = wp / uSize + 0.5;
          vec4 t = texture2D(uH, uv);
          float d = length(wp - uCam.xz);
          float fade = 1.0 - smoothstep(uW * 0.32, uW * 0.5, d);
          float hgt = aOff.w * t.g * fade * 0.6 * smoothstep(2.5, 6.0, d);
          vec3 p = position;
          float c = cos(aOff.z), s = sin(aOff.z);
          p = vec3(p.x * c - p.z * s, p.y, p.x * s + p.z * c);
          p.y *= hgt; p.x *= 1.1; p.z *= 1.1;
          float sway = sin(uTime * 1.7 + wp.x * 0.15 + wp.y * 0.11) * 0.18 + sin(uTime * 3.1 + wp.x * 0.9) * 0.05;
          p.x += sway * position.y * position.y * hgt;
          // the horse parts the grass
          vec2 away = wp - uPlayer.xz; float pd = length(away);
          if (pd < 1.6) { p.xz += normalize(away + 0.001) * (1.6 - pd) * position.y * 0.8; p.y *= 0.6 + pd * 0.25; }
          vec3 world = vec3(wp.x, t.r - 0.05, wp.y) + p;
          vY = position.y; vAcc = t.b;
          vec4 mv = viewMatrix * vec4(world, 1.0); vFog = -mv.z;
          gl_Position = projectionMatrix * mv;
        }`,
      fragmentShader: `
        uniform vec3 uBase, uTip, uAccent, uSun, fogColor; uniform float fogDensity; varying float vY; varying float vFog; varying float vAcc;
        void main(){
          vec3 col = mix(uBase, uTip, vY);
          col = mix(col, uAccent * 1.2, vAcc * 0.5 * vY);
          col *= 0.6 + 0.5 * vY; col += uSun * vY * 0.12;
          float f = 1.0 - exp(-fogDensity * fogDensity * vFog * vFog);
          gl_FragColor = vec4(mix(col, fogColor, clamp(f, 0.0, 1.0)), 1.0);
          #include <colorspace_fragment>
        }`,
    });
    this.grass = new THREE.Mesh(geo, this.grassMat); this.grass.frustumCulled = false;
    this.root.add(this.grass);
  }

  buildWeather() {
    const w = this.look.weather; this.weather = w;
    if (w === 'none') return;
    const n = w === 'rain' ? 2600 : w === 'drizzle' ? 1400 : w === 'snow' ? 2600 : 500;
    this.wN = n; this.wBox = w === 'dust' ? 160 : 70;
    const r = rng(4);
    this.wPos = new Float32Array(n * (w === 'rain' || w === 'drizzle' ? 6 : 3));
    this.wSeed = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) { this.wSeed[i * 3] = r() * this.wBox; this.wSeed[i * 3 + 1] = r() * 40; this.wSeed[i * 3 + 2] = r() * this.wBox; }
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(this.wPos, 3).setUsage(THREE.DynamicDrawUsage));
    if (w === 'rain' || w === 'drizzle') {
      this.wMesh = new THREE.LineSegments(geo, new THREE.LineBasicMaterial({ color: '#c8d0d8', transparent: true, opacity: w === 'rain' ? 0.35 : 0.22 }));
    } else {
      const c = document.createElement('canvas'); c.width = c.height = 32; const x = c.getContext('2d');
      const g = x.createRadialGradient(16, 16, 0, 16, 16, 16); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 32, 32);
      this.wMesh = new THREE.Points(geo, new THREE.PointsMaterial({ size: w === 'snow' ? 0.22 : 2.5, map: new THREE.CanvasTexture(c), transparent: true, depthWrite: false,
        color: w === 'snow' ? '#eef2ff' : ART.FX.dust, opacity: w === 'snow' ? 0.9 : 0.12 }));
    }
    this.wMesh.frustumCulled = false; this.root.add(this.wMesh);
    // low mist banks in the glen and the pass
    if (this.look.mist > 0) {
      const c = document.createElement('canvas'); c.width = c.height = 128; const x = c.getContext('2d');
      const g = x.createRadialGradient(64, 64, 0, 64, 64, 64); g.addColorStop(0, 'rgba(255,255,255,0.55)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 128, 128);
      const mat = new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), color: this.look.fog.color, transparent: true, opacity: 0.35 * this.look.mist, depthWrite: false });
      const rr = rng(8);
      for (let i = 0; i < 40; i++) {
        const s = new THREE.Sprite(mat); const x2 = (rr() - 0.5) * this.f.size * 0.7, z2 = (rr() - 0.5) * this.f.size * 0.7;
        s.position.set(x2, this.groundY(x2, z2) + 8 + rr() * 10, z2); s.scale.set(140 + rr() * 120, 30 + rr() * 20, 1); this.root.add(s);
      }
    }
  }

  updateWeather(dt, cam, time) {
    if (!this.wMesh) return;
    const w = this.weather, B = this.wBox, n = this.wN, P = this.wPos, S = this.wSeed;
    const cx = cam.position.x, cy = cam.position.y, cz = cam.position.z;
    const fall = w === 'rain' ? 16 : w === 'drizzle' ? 9 : w === 'snow' ? 1.6 : 0.4;
    for (let i = 0; i < n; i++) {
      const sx = S[i * 3], sy = S[i * 3 + 1], sz = S[i * 3 + 2];
      const x = cx + ((sx + time * (w === 'dust' ? 6 : 1.5) - cx) % B + B) % B - B / 2;
      const z = cz + ((sz + (w === 'snow' ? Math.sin(time * 0.5 + i) * 2 : 0) - cz) % B + B) % B - B / 2;
      const y = cy + (((sy - time * fall) % 40) + 40) % 40 - 18 + (w === 'dust' ? -10 : 0);
      if (w === 'rain' || w === 'drizzle') {
        P[i * 6] = x; P[i * 6 + 1] = y; P[i * 6 + 2] = z; P[i * 6 + 3] = x + 0.12; P[i * 6 + 4] = y + (w === 'rain' ? 0.9 : 0.5); P[i * 6 + 5] = z + 0.06;
      } else { P[i * 3] = x; P[i * 3 + 1] = y; P[i * 3 + 2] = z; }
    }
    this.wMesh.geometry.attributes.position.needsUpdate = true;
  }

  buildSpecials() {
    const f = this.f;
    this.flames = [];
    if (f.wall) {
      const w = ART.buildWall(f.wall); this.root.add(w.group); this.braziers = w.braziers;
      for (const b of w.braziers) { const l = new THREE.PointLight('#ff8a3a', 60, 60, 1.6); l.position.copy(b); this.root.add(l); this.flames.push(l); }
    }
    if (f.stakes) {
      const S = f.stakes, list = [];
      for (let x = S.x0; x <= S.x1; x += 0.9) {
        const z = S.z + Math.sin(x * 1.7) * 0.4; list.push(new THREE.Matrix4().compose(new THREE.Vector3(x, this.groundY(x, z), z), new THREE.Quaternion().setFromEuler(new THREE.Euler(0, (Math.random() - 0.5) * 0.3, 0)), new THREE.Vector3(1, 1, 1)));
      }
      this.instanced(ART.stakeGeometry(), list);
    }
    if (f.wagons) {
      const W = f.wagons, list = [];
      for (let i = 0; i < W.n; i++) {
        const a = i / W.n * Math.PI * 2; if (i % 8 === 0) continue;
        const x = Math.sin(a) * W.r, z = Math.cos(a) * W.r;
        list.push(new THREE.Matrix4().compose(new THREE.Vector3(x, this.groundY(x, z), z), new THREE.Quaternion().setFromEuler(new THREE.Euler(0, a + Math.PI / 2, 0)), new THREE.Vector3(1, 1, 1)));
      }
      this.instanced(ART.wagonGeometry(), list);
    }
    if (f.yurts) {
      const Y = f.yurts, list = [], r = rng(12);
      for (let i = 0; i < Y.n; i++) { const x = Y.x + (r() - 0.5) * 90, z = Y.z + (r() - 0.5) * 90; list.push(new THREE.Matrix4().compose(new THREE.Vector3(x, this.groundY(x, z), z), new THREE.Quaternion().setFromEuler(new THREE.Euler(0, r() * 6, 0)), new THREE.Vector3(1, 1, 1))); }
      this.instanced(ART.yurtGeometry(), list);
    }
    if (f.id === 'home') {
      const m = ART.buildHomeMassing(); m.position.y = 1.6; this.root.add(m);
      const c = ART.buildDistantCastle(); c.position.set(f.castle.x, this.groundY(f.castle.x, f.castle.z), f.castle.z); this.root.add(c);
    }
  }

  update(dt, cam, time, playerPos) {
    this.sky.material.uniforms.uTime.value = time;
    this.sky.position.copy(cam.position);
    if (this.grassMat) { this.grassMat.uniforms.uCam.value.copy(cam.position); this.grassMat.uniforms.uTime.value = time; if (playerPos) this.grassMat.uniforms.uPlayer.value.copy(playerPos); }
    this.updateWeather(dt, cam, time);
    for (const l of this.flames) l.intensity = 50 + Math.sin(time * 11 + l.position.x) * 8 + Math.sin(time * 23) * 5;
  }

  dispose() {
    this.scene.remove(this.root); this.wTex?.dispose();
    this.root.traverse((o) => { if (o.isInstancedMesh) o.dispose(); if (o.geometry) o.geometry.dispose(); if (o.material) { const ms = Array.isArray(o.material) ? o.material : [o.material]; ms.forEach((m) => { m.map?.dispose(); m.dispose(); }); } });
    this.hTex.dispose();
  }
}
