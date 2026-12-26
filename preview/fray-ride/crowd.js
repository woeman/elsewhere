// Draws the armies: near soldiers as animated instanced meshes, far soldiers as baked impostor sprites,
// plus arrows, torch glows and regiment banners. Geometry and colours come from art.js.
import * as THREE from 'three';
import { soldierGeometry, buildBanner, IMPOSTOR, FX } from './art.js';
import { KIND_NAMES, ST } from './army.js';

const NEAR = 70;          // metres: closer than this gets the full animated mesh
const CORPSE_FAR = 120;   // fallen soldiers further than this are not drawn
const KINDS = KIND_NAMES.length;

function crowdMaterial(hip) {
  const m = new THREE.MeshLambertMaterial({ vertexColors: true });
  m.onBeforeCompile = (sh) => {
    sh.uniforms.uHip = { value: hip };
    sh.vertexShader = sh.vertexShader
      .replace('#include <common>', `#include <common>
        attribute float aPart; attribute float aTint; attribute vec4 aAnim; uniform float uHip;
        vec3 rotX(vec3 p, float a){ float c=cos(a), s=sin(a); return vec3(p.x, p.y*c - p.z*s, p.y*s + p.z*c); }`)
      .replace('#include <color_vertex>', `
        vColor = vec3(1.0);
        vColor *= color;
        #ifdef USE_INSTANCING_COLOR
          vColor = mix(color, color * instanceColor, aTint);
        #endif`)
      .replace('#include <begin_vertex>', `
        vec3 transformed = vec3(position);
        float ph = aAnim.x, amp = aAnim.y, atk = aAnim.z;
        if (aPart > 0.5 && aPart < 2.5) {
          float s = (aPart < 1.5 ? 1.0 : -1.0) * sin(ph) * 0.6 * amp;
          vec3 pv = vec3(0.0, uHip, 0.0);
          transformed = rotX(transformed - pv, s) + pv;
        } else if (aPart > 2.5 && aPart < 3.5) {
          vec3 pv = vec3(0.0, uHip + 0.55, 0.0);
          transformed = rotX(transformed - pv, -atk * 1.1 + sin(ph) * 0.08 * amp) + pv;
          transformed.z += atk * 0.35;
        } else if (aPart > 3.5) {
          vec3 pv = vec3(0.0, uHip + 0.5, 0.0);
          transformed = rotX(transformed - pv, sin(ph) * 0.12 * amp - atk * 0.3) + pv;
        }
        transformed.y += abs(sin(ph)) * 0.06 * amp;`);
  };
  return m;
}

export class Crowd {
  constructor(renderer, scene, army, liveries, look) {
    this.renderer = renderer; this.scene = scene; this.army = army;
    this.root = new THREE.Group(); scene.add(this.root);
    this.geos = KIND_NAMES.map((window.Watch && window.Watch.g.soldier) || ((k) => soldierGeometry(k)));
    this.make = window.Watch?.g.cloth || crowdMaterial; this.nearDist = window.Watch?.g.nearDist || NEAR; this.vary = !!(window.Watch && window.Watch.g.soldier); // watched rides: no two men quite alike
    this.hips = [0.9, 0.9, 0.9, 1.08, 1.08];
    this.near = []; this.anim = [];
    const max = army.max;
    for (let k = 0; k < KINDS; k++) {
      const mesh = new THREE.InstancedMesh(this.geos[k], this.make(this.hips[k]), max); if (this.make.depth) mesh.customDepthMaterial = this.make.depth(this.hips[k]);
      mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
      mesh.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(max * 3), 3); mesh.instanceColor.setUsage(THREE.DynamicDrawUsage);
      const aAnim = new THREE.InstancedBufferAttribute(new Float32Array(max * 4), 4); aAnim.setUsage(THREE.DynamicDrawUsage);
      mesh.geometry.setAttribute('aAnim', aAnim);
      mesh.castShadow = true; mesh.receiveShadow = false; mesh.frustumCulled = false; mesh.count = 0;
      this.root.add(mesh); this.near.push(mesh); this.anim.push(aAnim);
    }
    this.cloth = liveries.map((l) => new THREE.Color(l[0]));
    this.trim = liveries.map((l) => new THREE.Color(l[1]));
    this.bakeImpostors(liveries, look);
    this.buildImpostorMesh(max, look);
    this.buildArrows(army.AMAX);
    this.buildTorches(max);
    this.banners = new Map();
    this.q = new THREE.Quaternion(); this.e = new THREE.Euler(0, 0, 0, 'YXZ'); this.m = new THREE.Matrix4(); this.v = new THREE.Vector3(); this.s = new THREE.Vector3(1, 1, 1);
  }

  // Render each soldier kind, in both liveries, at four walk phases into one texture atlas.
  bakeImpostors(liveries, look) {
    const cw = 128, ch = 128, cols = 8, rows = Math.ceil(KINDS * 2 * IMPOSTOR.frames / cols);
    this.atlasCols = cols; this.atlasRows = rows;
    const rt = new THREE.WebGLRenderTarget(cw * cols, ch * rows, { samples: 4 });
    rt.texture.colorSpace = THREE.SRGBColorSpace;
    const scene = new THREE.Scene();
    scene.add(new THREE.HemisphereLight('#ffffff', '#444444', 1.6));
    const sun = new THREE.DirectionalLight('#ffffff', 2.2); sun.position.set(-3, 5, 4); scene.add(sun);
    const r = this.renderer;
    const prevTarget = r.getRenderTarget(), prevClear = r.getClearColor(new THREE.Color()), prevAlpha = r.getClearAlpha();
    r.setRenderTarget(rt); r.setClearColor(0x000000, 0); r.clear();
    this.cellSize = [];
    let cell = 0;
    for (let k = 0; k < KINDS; k++) {
      const size = k >= 3 ? 3.6 : 3.0; this.cellSize.push(size);
      for (let s = 0; s < 2; s++) for (let f = 0; f < IMPOSTOR.frames; f++) {
        const mesh = new THREE.InstancedMesh(this.geos[k], this.make(this.hips[k]), 1);
        mesh.setMatrixAt(0, new THREE.Matrix4());
        mesh.setColorAt(0, new THREE.Color(liveries[s][0]));
        const a = new THREE.InstancedBufferAttribute(new Float32Array([f / IMPOSTOR.frames * Math.PI * 2, 1, 0, 0]), 4);
        mesh.geometry = this.geos[k].clone(); mesh.geometry.setAttribute('aAnim', a);
        scene.add(mesh);
        const cam = new THREE.OrthographicCamera(-size / 2, size / 2, size, 0, 0.1, 50);
        const ang = 0.7;
        cam.position.set(Math.sin(ang) * 10, 10 * Math.sin(IMPOSTOR.viewPitch) + size * 0.42, Math.cos(ang) * 10);
        cam.lookAt(0, size * 0.42, 0);
        // shift so feet sit at the bottom of the cell
        cam.top = size * 0.58; cam.bottom = -size * 0.42; cam.updateProjectionMatrix();
        const cx = cell % cols, cy = (cell / cols) | 0;
        rt.viewport.set(cx * cw, cy * ch, cw, ch); rt.scissor.set(cx * cw, cy * ch, cw, ch); rt.scissorTest = true;
        r.setRenderTarget(rt);
        r.render(scene, cam);
        scene.remove(mesh); mesh.geometry.dispose();
        cell++;
      }
    }
    rt.scissorTest = false;
    r.setRenderTarget(prevTarget); r.setClearColor(prevClear, prevAlpha);
    this.atlas = rt;
  }

  buildImpostorMesh(max, look) {
    const geo = new THREE.PlaneGeometry(1, 1); geo.translate(0, 0.5, 0);
    const fog = this.scene.fog;
    this.impMat = new THREE.ShaderMaterial({
      uniforms: {
        uAtlas: { value: this.atlas.texture }, uGrid: { value: new THREE.Vector2(this.atlasCols, this.atlasRows) },
        uTint: { value: new THREE.Color(look.light.sky).lerp(new THREE.Color('#ffffff'), 0.55) },
        fogColor: { value: fog.color }, fogDensity: { value: fog.density },
      },
      vertexShader: `
        attribute vec4 aImp; // cell, size, lean, unused
        uniform vec2 uGrid; varying vec2 vUv; varying float vFog;
        void main(){
          vec3 c = (instanceMatrix * vec4(0.0,0.0,0.0,1.0)).xyz;
          vec3 right = vec3(viewMatrix[0][0], viewMatrix[1][0], viewMatrix[2][0]);
          right = normalize(vec3(right.x, 0.0, right.z));
          float sz = aImp.y;
          vec3 wp = c + right * (position.x * sz) + vec3(0.0, position.y * sz, 0.0);
          float cell = aImp.x; float cx = mod(cell, uGrid.x); float cy = floor(cell / uGrid.x);
          vUv = (vec2(cx, cy) + vec2(uv.x, uv.y)) / uGrid;
          vec4 mv = viewMatrix * vec4(wp, 1.0);
          vFog = -mv.z;
          gl_Position = projectionMatrix * mv;
        }`,
      fragmentShader: `
        uniform sampler2D uAtlas; uniform vec3 uTint; uniform vec3 fogColor; uniform float fogDensity;
        varying vec2 vUv; varying float vFog;
        void main(){
          vec4 c = texture2D(uAtlas, vUv);
          if (c.a < 0.45) discard;
          vec3 col = c.rgb * uTint;
          float f = 1.0 - exp(-fogDensity * fogDensity * vFog * vFog);
          gl_FragColor = vec4(mix(col, fogColor, clamp(f, 0.0, 1.0)), 1.0);
          #include <colorspace_fragment>
        }`,
    });
    this.imp = new THREE.InstancedMesh(geo, this.impMat, max);
    this.imp.frustumCulled = false; this.imp.count = 0;
    this.impAttr = new THREE.InstancedBufferAttribute(new Float32Array(max * 4), 4); this.impAttr.setUsage(THREE.DynamicDrawUsage);
    geo.setAttribute('aImp', this.impAttr);
    this.imp.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    this.root.add(this.imp);
  }

  buildArrows(n) {
    const g = new THREE.BoxGeometry(0.035, 0.035, 0.95);
    this.arrows = new THREE.InstancedMesh(g, new THREE.MeshBasicMaterial({ color: '#2a2018' }), n);
    this.arrows.frustumCulled = false; this.arrows.count = 0; this.arrows.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    this.fireArrows = new THREE.InstancedMesh(new THREE.BoxGeometry(0.09, 0.09, 1.3), new THREE.MeshBasicMaterial({ color: FX.torch, toneMapped: false }), n);
    this.fireArrows.frustumCulled = false; this.fireArrows.count = 0; this.fireArrows.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    this.root.add(this.arrows, this.fireArrows);
  }

  buildTorches(max) {
    const n = Math.min(max, 1500);
    const geo = new THREE.BufferGeometry();
    this.torchPos = new Float32Array(n * 3);
    geo.setAttribute('position', new THREE.BufferAttribute(this.torchPos, 3).setUsage(THREE.DynamicDrawUsage));
    const c = document.createElement('canvas'); c.width = c.height = 64;
    const x = c.getContext('2d'); const gr = x.createRadialGradient(32, 32, 0, 32, 32, 32);
    gr.addColorStop(0, 'rgba(255,240,200,1)'); gr.addColorStop(0.25, 'rgba(255,160,60,0.8)'); gr.addColorStop(1, 'rgba(255,90,20,0)');
    x.fillStyle = gr; x.fillRect(0, 0, 64, 64);
    const tex = new THREE.CanvasTexture(c);
    this.torches = new THREE.Points(geo, new THREE.PointsMaterial({ size: window.Watch ? 1.05 : 1.6, map: tex, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, color: FX.torch, toneMapped: false }));
    this.torches.frustumCulled = false; this.torchMax = n;
    this.root.add(this.torches);
  }

  banner(r) {
    let b = this.banners.get(r.id);
    if (!b) {
      const host = this.cloth[r.side], trim = this.trim[r.side];
      b = buildBanner(['#' + host.getHexString(), '#' + trim.getHexString()]);
      b.group.traverse((o) => { if (o.isMesh) o.castShadow = true; });
      this.root.add(b.group); this.banners.set(r.id, b);
    }
    return b;
  }

  update(cam, time, groundY) {
    const A = this.army, max = A.max;
    const cx = cam.position.x, cy = cam.position.y, cz = cam.position.z;
    const fwd = this.v.set(0, 0, -1).applyQuaternion(cam.quaternion); const fx = fwd.x, fz = fwd.z, fl = Math.hypot(fx, fz) || 1;
    const counts = new Int32Array(KINDS); let ni = 0, ti = 0;
    const m = this.m, q = this.q, e = this.e;
    for (let i = 0; i < max; i++) {
      const st = A.state[i]; if (st === ST.FREE) continue;
      const x = A.px[i], z = A.pz[i], y = A.py[i] + A.oy[i];
      const dx = x - cx, dz = z - cz, d = Math.hypot(dx, dz);
      if (d > 24 && (dx * fx + dz * fz) / (d * fl) < 0.25) continue; // behind the camera
      const k = A.kind[i], side = A.side[i];
      if (st === ST.DEAD && d > CORPSE_FAR) continue;
      if (A.torch[i] && st === ST.ALIVE && ti < this.torchMax) {
        const s = A.face[i], fl2 = Math.sin(time * 13 + i) * 0.05;
        this.torchPos[ti * 3] = x + Math.cos(s) * 0.35; this.torchPos[ti * 3 + 1] = y + 2.25 + fl2; this.torchPos[ti * 3 + 2] = z - Math.sin(s) * 0.35; ti++;
      }
      if (d < this.nearDist || st !== ST.ALIVE) {
        const n = counts[k]++;
        let pitch = 0, roll = 0;
        if (st === ST.DEAD) { if (k >= 3) roll = A.fall[i] * 1.45; else pitch = -A.fall[i] * 1.5; }
        else if (st === ST.FLY) { pitch = -A.flyRot[i]; }
        else if (A.stun[i] > 0) { pitch = -1.45; }
        const yaw = st === ST.DEAD || st === ST.FLY ? A.fallDir[i] + Math.PI : A.face[i];
        e.set(pitch, yaw, roll); q.setFromEuler(e);
        m.compose(this.v.set(x, y + (st === ST.DEAD ? 0.1 : 0), z), q, this.s); m.toArray(this.near[k].instanceMatrix.array, n * 16);
        const c = this.cloth[side], ca = this.near[k].instanceColor.array;
        const heart = A.regs[A.reg[i]].heartenT > 0 ? 0.25 : 0;
        if (this.vary) { const h = ((i * 7919) % 97) / 97, h2 = ((i * 4583) % 89) / 89, w = 0.52 + h * 0.5; this.s.set(0.95 + h2 * 0.1, 0.94 + h * 0.12, 0.95 + h2 * 0.1); m.compose(this.v.set(x, y + (st === ST.DEAD ? 0.1 : 0), z), q, this.s); m.toArray(this.near[k].instanceMatrix.array, n * 16); this.s.set(1, 1, 1);
          ca[n * 3] = c.r * w + heart + h2 * 0.025; ca[n * 3 + 1] = c.g * w + heart * 0.8 + h2 * 0.02; ca[n * 3 + 2] = c.b * w + h2 * 0.012; } else {
        ca[n * 3] = c.r + heart; ca[n * 3 + 1] = c.g + heart * 0.8; ca[n * 3 + 2] = c.b; }
        const an = this.anim[k].array;
        an[n * 4] = A.phase[i]; an[n * 4 + 1] = st === ST.ALIVE ? Math.min(1, A.speed[i] / (k >= 3 ? 6 : 2.2)) : 0; an[n * 4 + 2] = A.atk[i]; an[n * 4 + 3] = 0;
      } else {
        const cell = (k * 2 + side) * 4 + ((((A.phase[i] / (Math.PI * 2)) * 4) | 0) & 3) * (A.speed[i] > 0.3 ? 1 : 0);
        m.makeTranslation(x, y, z); m.toArray(this.imp.instanceMatrix.array, ni * 16);
        const ia = this.impAttr.array; ia[ni * 4] = cell; ia[ni * 4 + 1] = this.cellSize[k]; ni++;
      }
    }
    for (let k = 0; k < KINDS; k++) {
      const mesh = this.near[k]; mesh.count = counts[k];
      mesh.instanceMatrix.needsUpdate = true; mesh.instanceColor.needsUpdate = true; this.anim[k].needsUpdate = true;
      mesh.instanceMatrix.clearUpdateRanges?.();
    }
    this.imp.count = ni; this.imp.instanceMatrix.needsUpdate = true; this.impAttr.needsUpdate = true;
    this.torches.geometry.setDrawRange(0, ti); this.torches.geometry.attributes.position.needsUpdate = true;
    if (this.shade) this.shade.count = ni; // watch me play: soft shadows under the far ranks
    this.updateArrows();
    this.updateBanners(time, groundY);
    this.stats = { near: counts.reduce((a, b) => a + b, 0), far: ni };
  }

  updateArrows() {
    const A = this.army; let n = 0, nf = 0;
    const m = this.m, q = this.q, up = this.v;
    const z = new THREE.Vector3(0, 0, 1), dir = new THREE.Vector3();
    for (let a = 0; a < A.AMAX; a++) {
      const s = A.aState[a]; if (!s || (s === 1 && A.aDelay[a] > 0)) continue;
      dir.set(A.avx[a], A.avy[a], A.avz[a]).normalize();
      q.setFromUnitVectors(z, dir);
      m.compose(up.set(A.ax[a] - dir.x * (s === 2 ? 0.35 : 0), A.ay[a] - dir.y * (s === 2 ? 0.35 : 0), A.az[a] - dir.z * (s === 2 ? 0.35 : 0)), q, this.s);
      if (A.aFire[a] && s === 1) m.toArray(this.fireArrows.instanceMatrix.array, (nf++) * 16);
      else m.toArray(this.arrows.instanceMatrix.array, (n++) * 16);
    }
    this.arrows.count = n; this.arrows.instanceMatrix.needsUpdate = true;
    this.fireArrows.count = nf; this.fireArrows.instanceMatrix.needsUpdate = true;
  }

  updateBanners(time, groundY) {
    const A = this.army;
    for (const r of A.regs) {
      const b = this.banner(r);
      if (r.gone || r.alive < 3) { b.group.visible = false; continue; }
      b.group.visible = true;
      // the standard-bearer walks at the front-centre of the regiment
      const fx = Math.sin(r.face), fz = Math.cos(r.face);
      const x = r.cx + fx * 1.5, z = r.cz + fz * 1.5;
      const y = r.onWall ? this.army.f.wall.top : groundY(x, z);
      b.group.position.set(x, y, z);
      b.group.rotation.set(r.mode === 'rout' ? 0.5 : 0, r.face + Math.PI / 2, 0);
      const pos = b.cloth.geometry.attributes.position, base = b.base;
      for (let v = 0; v < pos.count; v++) {
        const bx = base[v * 3], by = base[v * 3 + 1];
        pos.setZ(v, Math.sin(bx * 2.6 - time * 5 + r.id) * 0.22 * bx + Math.sin(by * 3 + time * 3) * 0.04 * bx);
      }
      pos.needsUpdate = true; b.cloth.geometry.computeVertexNormals();
    }
  }

  dispose() {
    this.scene.remove(this.root);
    this.root.traverse((o) => { if (o.isInstancedMesh) o.dispose(); if (o.geometry) o.geometry.dispose(); if (o.material) o.material.dispose?.(); });
    this.atlas.dispose();
  }
}
