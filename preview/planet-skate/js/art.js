/* =====================================================================
   PLANET SKATE · ART
   Builds every mesh, material, shader and light from SKATE_THEME and the
   world data. Mechanics (skate.js, main.js) only ever call the functions
   exported at the bottom; replace this file to restyle the whole game.
   ===================================================================== */
(function () {
  'use strict';
  const V3 = THREE.Vector3;
  const T = () => window.SKATE_THEME;
  const W = () => window.SkateWorld;
  const col = (c) => new THREE.Color(c);

  function rng(seed) {
    let a = seed >>> 0;
    return function () {
      a |= 0; a = a + 0x6D2B79F5 | 0;
      let t = Math.imul(a ^ a >>> 15, 1 | a);
      t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
      return ((t ^ t >>> 14) >>> 0) / 4294967296;
    };
  }

  // soft round sprite used for stars, glows, sparks
  let glowTex = null;
  function glowTexture() {
    if (glowTex) return glowTex;
    const c = document.createElement('canvas'); c.width = c.height = 64;
    const g = c.getContext('2d');
    const gr = g.createRadialGradient(32, 32, 0, 32, 32, 32);
    gr.addColorStop(0, 'rgba(255,255,255,1)');
    gr.addColorStop(0.25, 'rgba(255,255,255,0.55)');
    gr.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = gr; g.fillRect(0, 0, 64, 64);
    glowTex = new THREE.CanvasTexture(c);
    return glowTex;
  }

  const GLSL_NOISE = `
    float hash(vec3 p){ p = fract(p*0.3183099+.1); p*=17.0; return fract(p.x*p.y*p.z*(p.x+p.y+p.z)); }
    float vnoise(vec3 x){ vec3 i=floor(x); vec3 f=fract(x); f=f*f*(3.0-2.0*f);
      return mix(mix(mix(hash(i+vec3(0,0,0)),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
                 mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z); }
    float fbm(vec3 p){ float v=0.0; float a=0.5; for(int i=0;i<5;i++){ v+=a*vnoise(p); p*=2.03; a*=0.5; } return v; }
  `;

  // ================================================================ SKY
  function buildSky() {
    const th = T().sky;
    const group = new THREE.Group();
    group.name = 'sky';
    const mwN = new V3().fromArray(th.milkyNormal).normalize();
    // galactic core sits on the band
    const coreDir = new V3(1, 0, 0).addScaledVector(mwN, -mwN.x).normalize();
    const r = rng(7);
    const neb = [];
    for (let i = 0; i < 3; i++) {
      const d = new V3(r() * 2 - 1, r() * 2 - 1, r() * 2 - 1).normalize();
      neb.push(d);
    }
    const skyMat = new THREE.ShaderMaterial({
      side: THREE.BackSide, depthWrite: false, depthTest: false, fog: false,
      uniforms: {
        uBase: { value: col(th.base) }, uHor: { value: col(th.horizonGlow) },
        uA: { value: col(th.milkyA) }, uB: { value: col(th.milkyB) }, uCore: { value: col(th.milkyCore) },
        uDust: { value: col(th.milkyDust) }, uN: { value: mwN }, uCoreDir: { value: coreDir }, uW: { value: th.milkyWidth },
        uNeb0: { value: neb[0] }, uNeb1: { value: neb[1] }, uNeb2: { value: neb[2] },
        uNc0: { value: col(th.nebulae[0]) }, uNc1: { value: col(th.nebulae[1]) }, uNc2: { value: col(th.nebulae[2]) },
        uTime: { value: 0 }
      },
      vertexShader: `varying vec3 vDir; void main(){ vDir = normalize(position); gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0); gl_Position.z = gl_Position.w; }`,
      fragmentShader: GLSL_NOISE + `
        varying vec3 vDir; uniform vec3 uBase,uHor,uA,uB,uCore,uDust,uN,uCoreDir,uNeb0,uNeb1,uNeb2,uNc0,uNc1,uNc2; uniform float uW,uTime;
        void main(){
          vec3 d = normalize(vDir);
          vec3 c = uBase;
          float b = dot(d,uN);
          float band = exp(-b*b/(uW*uW));
          float n = fbm(d*3.5+vec3(1.7,0.2,3.1));
          float n2 = fbm(d*11.0+vec3(5.0));
          float dust = fbm(d*7.0+vec3(9.0,1.0,2.0));
          vec3 mw = mix(uA,uB,0.5+0.5*sin(dot(d,vec3(2.3,1.1,3.7))*2.0+n*3.0));
          float coreA = acos(clamp(dot(d,uCoreDir),-1.0,1.0));
          float core = exp(-coreA*coreA/0.18)*band;
          c += mw*band*(0.18+0.55*n*n2)*1.2;
          c += uCore*core*(0.35+0.6*n2);
          c *= 1.0 - smoothstep(0.42,0.68,dust)*band*0.85;
          float e0 = max(0.0,dot(d,uNeb0)), e1 = max(0.0,dot(d,uNeb1)), e2 = max(0.0,dot(d,uNeb2));
          c += uNc0*pow(e0,9.0)*(0.5+n)*0.55 + uNc1*pow(e1,12.0)*(0.5+n)*0.5 + uNc2*pow(e2,10.0)*(0.5+n2)*0.5;
          c += uHor*0.25*(1.0-abs(b));
          gl_FragColor = vec4(c,1.0);
        }`
    });
    const sky = new THREE.Mesh(new THREE.SphereGeometry(4000, 48, 32), skyMat);
    sky.renderOrder = -10;
    sky.frustumCulled = false;
    group.add(sky);

    // stars: half scattered, half crowded into the galaxy band
    const N = th.starCount;
    const pos = new Float32Array(N * 3), colr = new Float32Array(N * 3), size = new Float32Array(N), ph = new Float32Array(N);
    const palette = th.starColors.map(col);
    const tmp = new V3();
    const bright = [];
    for (let i = 0; i < N; i++) {
      tmp.set(r() * 2 - 1, r() * 2 - 1, r() * 2 - 1).normalize();
      if (i % 2 === 0) { tmp.addScaledVector(mwN, -tmp.dot(mwN) * (0.85 + r() * 0.15)).normalize(); }
      pos[i * 3] = tmp.x * 3600; pos[i * 3 + 1] = tmp.y * 3600; pos[i * 3 + 2] = tmp.z * 3600;
      const c = palette[Math.floor(r() * palette.length)];
      colr[i * 3] = c.r; colr[i * 3 + 1] = c.g; colr[i * 3 + 2] = c.b;
      const big = r() < 0.03;
      size[i] = big ? 3.2 + r() * 2.6 : 0.9 + Math.pow(r(), 3) * 2.2;
      ph[i] = r() * 100;
      if (big) bright.push(tmp.clone());
    }
    const sg = new THREE.BufferGeometry();
    sg.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    sg.setAttribute('color', new THREE.BufferAttribute(colr, 3));
    sg.setAttribute('aSize', new THREE.BufferAttribute(size, 1));
    sg.setAttribute('aPh', new THREE.BufferAttribute(ph, 1));
    const starMat = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false, depthTest: true, blending: THREE.AdditiveBlending, fog: false,
      uniforms: { uTime: { value: 0 }, uPx: { value: Math.min(window.devicePixelRatio || 1, 2) } },
      vertexShader: `attribute float aSize; attribute float aPh; varying vec3 vC; varying float vTw; uniform float uTime,uPx; attribute vec3 color;
        void main(){ vC = color; vTw = 0.65+0.35*sin(uTime*(1.5+fract(aPh)*3.0)+aPh);
          gl_PointSize = aSize*uPx*(0.8+0.3*vTw); vec4 p = projectionMatrix*modelViewMatrix*vec4(position,1.0); gl_Position = p; }`,
      fragmentShader: `varying vec3 vC; varying float vTw; void main(){ vec2 q = gl_PointCoord-0.5; float d = length(q);
        float a = smoothstep(0.5,0.0,d); a = a*a; gl_FragColor = vec4(vC*vTw*1.4, a); }`
    });
    const stars = new THREE.Points(sg, starMat);
    stars.frustumCulled = false;
    stars.renderOrder = -9;
    group.add(stars);

    // constellations: small chains of bright stars
    const lines = [];
    const cr = rng(99);
    for (let k = 0; k < th.constellations.length; k++) {
      const c0 = new V3(cr() * 2 - 1, cr() * 1.6 - 0.6, cr() * 2 - 1).normalize();
      const pts = [c0.clone()];
      const m = 5 + Math.floor(cr() * 4);
      for (let i = 1; i < m; i++) {
        const prev = pts[i - 1];
        const off = new V3(cr() - 0.5, cr() - 0.5, cr() - 0.5).multiplyScalar(0.16);
        pts.push(prev.clone().add(off).normalize());
      }
      for (let i = 1; i < m; i++) {
        lines.push(pts[i - 1].clone().multiplyScalar(3500), pts[i].clone().multiplyScalar(3500));
        if (i === 3 && m > 5) lines.push(pts[1].clone().multiplyScalar(3500), pts[i + 1].clone().multiplyScalar(3500));
      }
      // bright star at each node
      pts.forEach(p => bright.push(p));
    }
    const lg = new THREE.BufferGeometry().setFromPoints(lines);
    const lm = new THREE.LineBasicMaterial({ color: col(th.constellationColor), transparent: true, opacity: th.constellationOpacity, depthWrite: false, blending: THREE.AdditiveBlending, fog: false });
    const cons = new THREE.LineSegments(lg, lm);
    cons.frustumCulled = false; cons.renderOrder = -8;
    group.add(cons);
    const nodeGeo = new THREE.BufferGeometry().setFromPoints(lines);
    const nodes = new THREE.Points(nodeGeo, new THREE.PointsMaterial({ map: glowTexture(), color: col('#dff8ff'), size: 9, sizeAttenuation: false, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
    nodes.frustumCulled = false; nodes.renderOrder = -8;
    group.add(nodes);

    // a meteor every few seconds
    const metGeo = new THREE.BufferGeometry().setFromPoints([new V3(), new V3(0, 0, 1)]);
    const met = new THREE.Line(metGeo, new THREE.LineBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0, depthWrite: false, blending: THREE.AdditiveBlending }));
    met.frustumCulled = false; group.add(met);
    let metT = 3, metA = new V3(), metB = new V3();

    return {
      group,
      update(time, camPos, dt) {
        group.position.copy(camPos);
        skyMat.uniforms.uTime.value = time;
        starMat.uniforms.uTime.value = time;
        metT -= dt;
        if (metT < 0) {
          metT = 4 + Math.random() * 7;
          metA.set(Math.random() * 2 - 1, Math.random() * 0.8 + 0.1, Math.random() * 2 - 1).normalize().multiplyScalar(3400);
          metB.set(Math.random() * 2 - 1, Math.random() * 2 - 1, Math.random() * 2 - 1).normalize().multiplyScalar(500);
          met.userData.life = 0.9;
        }
        if (met.userData.life > 0) {
          met.userData.life -= dt;
          const l = met.userData.life;
          const p = metGeo.attributes.position;
          const a = metA.clone().addScaledVector(metB, 1 - l);
          const b = metA.clone().addScaledVector(metB, Math.max(0, 1 - l - 0.22));
          p.setXYZ(0, a.x, a.y, a.z); p.setXYZ(1, b.x, b.y, b.z); p.needsUpdate = true;
          met.material.opacity = Math.sin(Math.max(0, l) / 0.9 * Math.PI) * 0.9;
        }
      }
    };
  }

  // ========================================================= BLACK HOLE
  function buildBlackHole() {
    const th = T().blackHole;
    const group = new THREE.Group();
    group.name = 'blackhole';
    const tilt = new THREE.Group();
    tilt.rotation.z = th.diskTilt * Math.PI / 180;
    tilt.rotation.x = 0.12;
    group.add(tilt);

    const horizon = new THREE.Mesh(new THREE.SphereGeometry(th.horizon, 48, 32), new THREE.MeshBasicMaterial({ color: 0x000000 }));
    group.add(horizon);

    const diskGeo = new THREE.RingGeometry(th.diskInner, th.diskOuter, 220, 6);
    const diskMat = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending,
      uniforms: {
        uTime: { value: 0 }, uIn: { value: th.diskInner }, uOut: { value: th.diskOuter },
        uHot: { value: col(th.hot) }, uMid: { value: col(th.mid) }, uCool: { value: col(th.cool) }, uEdge: { value: col(th.edge) },
        uSpin: { value: th.spin }
      },
      vertexShader: `varying vec2 vP; varying vec3 vW; varying vec3 vT;
        void main(){ vP = position.xy; vec4 w = modelMatrix*vec4(position,1.0); vW = w.xyz;
          vec3 tl = normalize(vec3(-position.y, position.x, 0.0)); vT = normalize(mat3(modelMatrix)*tl);
          gl_Position = projectionMatrix*viewMatrix*w; }`,
      fragmentShader: GLSL_NOISE + `
        varying vec2 vP; varying vec3 vW; varying vec3 vT; uniform float uTime,uIn,uOut,uSpin; uniform vec3 uHot,uMid,uCool,uEdge;
        void main(){
          float r = length(vP); float a = atan(vP.y,vP.x);
          float x = (r-uIn)/(uOut-uIn);
          float sw = a + uSpin*uTime*(2.2/(0.25+x)) ;
          float n = fbm(vec3(cos(sw)*3.0, sin(sw)*3.0, log(r)*6.0));
          float n2 = fbm(vec3(cos(sw)*9.0, sin(sw)*9.0, r*0.08));
          float bands = 0.55+0.45*sin(log(r)*38.0 + n*6.0);
          vec3 c = mix(uHot, uMid, smoothstep(0.0,0.35,x));
          c = mix(c, uCool, smoothstep(0.3,0.75,x));
          c = mix(c, uEdge, smoothstep(0.75,1.0,x));
          float inten = (1.0-smoothstep(0.0,1.0,x))*1.6 + 0.15;
          inten *= (0.45 + 0.9*n*bands + 0.3*n2);
          inten *= smoothstep(0.0,0.04,x) * (1.0-smoothstep(0.88,1.0,x));
          vec3 v = normalize(cameraPosition - vW);
          float dop = 1.0 + 0.65*dot(vT, v);
          inten *= dop*dop;
          gl_FragColor = vec4(c*inten, 1.0);
        }`
    });
    const disk = new THREE.Mesh(diskGeo, diskMat);
    disk.rotation.x = -Math.PI / 2;
    tilt.add(disk);

    // billboard: photon ring, halo and lensed arcs of the far side of the disk
    const bbSize = th.horizon * 8;
    const bbMat = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false, blending: THREE.AdditiveBlending,
      uniforms: {
        uTime: { value: 0 }, uRh: { value: th.horizon / bbSize }, uRing: { value: col(th.photonRing) }, uHalo: { value: col(th.halo) },
        uHot: { value: col(th.hot) }, uMid: { value: col(th.mid) }, uN2: { value: new THREE.Vector2(0, 1) }
      },
      vertexShader: `varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0); }`,
      fragmentShader: GLSL_NOISE + `
        varying vec2 vUv; uniform float uTime,uRh; uniform vec3 uRing,uHalo,uHot,uMid; uniform vec2 uN2;
        void main(){
          vec2 p = vUv-0.5; float r = length(p)/uRh; float a = atan(p.y,p.x);
          float ring = exp(-pow((r-1.55)/0.07,2.0))*1.6 + exp(-pow((r-1.62)/0.25,2.0))*0.35;
          float halo = exp(-max(0.0,r-1.4)*0.9)*0.22*smoothstep(1.0,1.5,r);
          float side = abs(dot(normalize(p), uN2));
          float n = fbm(vec3(cos(a+uTime*0.3)*4.0, sin(a+uTime*0.3)*4.0, r*2.0));
          float arc = smoothstep(0.25,0.95,side)*exp(-pow((r-1.95)/0.35,2.0))*(0.5+n)*1.0;
          vec3 c = uRing*ring + uHalo*halo + mix(uMid,uHot,n)*arc;
          float edge = 1.0-smoothstep(0.38,0.5,length(p));
          gl_FragColor = vec4(c*edge, 1.0);
        }`
    });
    const bb = new THREE.Mesh(new THREE.PlaneGeometry(bbSize, bbSize), bbMat);
    group.add(bb);

    const light = new THREE.PointLight(col(th.light.color), th.light.intensity, 0, 0);
    group.add(light);

    const tmpN = new V3();
    return {
      group, light,
      update(time, camera) {
        diskMat.uniforms.uTime.value = time;
        bbMat.uniforms.uTime.value = time;
        bb.quaternion.copy(camera.quaternion);
        // disk normal in screen space → where the lensed arcs bulge
        tmpN.set(0, 1, 0).applyQuaternion(tilt.quaternion).transformDirection(camera.matrixWorldInverse);
        const v = bbMat.uniforms.uN2.value.set(tmpN.x, tmpN.y);
        if (v.lengthSq() < 1e-4) v.set(0, 1); else v.normalize();
      }
    };
  }

  // ====================================================== ORBIT LINES
  function buildOrbitLines(planets) {
    const th = T().fx;
    const group = new THREE.Group();
    planets.forEach(P => {
      const pts = [];
      const per = Math.PI * 2 / Math.abs(P.orbit.w);
      for (let i = 0; i <= 256; i++) pts.push(W().orbitPos(P, per * i / 256 - P.orbit.phase / P.orbit.w));
      const g = new THREE.BufferGeometry().setFromPoints(pts);
      const m = new THREE.LineBasicMaterial({ color: col(T().planets[P.id].accent || th.orbitLines), transparent: true, opacity: th.orbitOpacity, depthWrite: false, blending: THREE.AdditiveBlending });
      group.add(new THREE.Line(g, m));
    });
    return group;
  }

  // ========================================================== PLANETS
  function patchGlow(mat) {
    mat.onBeforeCompile = (sh) => {
      sh.vertexShader = sh.vertexShader
        .replace('#include <common>', '#include <common>\nattribute float aGlow;\nvarying float vGlow;')
        .replace('#include <begin_vertex>', '#include <begin_vertex>\nvGlow = aGlow;');
      sh.fragmentShader = sh.fragmentShader
        .replace('#include <common>', '#include <common>\nvarying float vGlow;')
        .replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\n#ifdef USE_COLOR\ntotalEmissiveRadiance += vColor.rgb * vGlow;\n#endif');
    };
    return mat;
  }

  function terrainDetail(R) { return Math.round(Math.min(68, Math.max(26, R / (0.95 + R * 0.0095)))); }

  function buildTerrain(P) {
    const pal = T().planets[P.id];
    const detail = terrainDetail(P.radius);
    const geo = new THREE.IcosahedronGeometry(1, detail);
    const pos = geo.attributes.position;
    const cache = new Map();
    const d = new V3();
    for (let i = 0; i < pos.count; i++) {
      d.set(pos.getX(i), pos.getY(i), pos.getZ(i)).normalize();
      const key = Math.round(d.x * 1e5) + ',' + Math.round(d.y * 1e5) + ',' + Math.round(d.z * 1e5);
      let h = cache.get(key);
      if (h === undefined) { h = W().heightAt(P, d); cache.set(key, h); }
      pos.setXYZ(i, d.x * h, d.y * h, d.z * h);
    }
    geo.computeVertexNormals();
    // per-face colour + glow
    const n = pos.count;
    const colors = new Float32Array(n * 3);
    const glow = new Float32Array(n);
    const info = {};
    const ground = pal.ground.map(col), low = col(pal.low), ramp = col(pal.ramp), edge = col(pal.rampEdge);
    const bowl = col(pal.bowl), deep = col(pal.bowlDeep), pad = col(pal.pad), snake = col(pal.snake || pal.bowlDeep), accent = col(pal.accent);
    const c = new THREE.Color(), cd = new V3(), a = new V3(), b = new V3(), e = new V3();
    const r = rng(P.idx * 17 + 5);
    for (let f = 0; f < n; f += 3) {
      a.set(pos.getX(f), pos.getY(f), pos.getZ(f));
      b.set(pos.getX(f + 1), pos.getY(f + 1), pos.getZ(f + 1));
      e.set(pos.getX(f + 2), pos.getY(f + 2), pos.getZ(f + 2));
      cd.copy(a).add(b).add(e).divideScalar(3);
      const rad = cd.length();
      cd.normalize();
      W().heightAt(P, cd, info);
      const h = rad - P.radius;
      const fn = b.clone().sub(a).cross(e.clone().sub(a)).normalize();
      const slope = 1 - Math.abs(fn.dot(cd));
      let g = 0.07;
      if (info.kind === 'ramp') {
        c.copy(ramp).lerp(edge, Math.min(1, slope * 1.4) * 0.45);
        g = 0.05 + slope * 0.25 + (info.gyre ? 0.25 : 0);
        if (info.gyre) c.lerp(accent, 0.35);
      } else if (info.kind === 'bowl' || info.kind === 'pipe') {
        const depth = Math.min(1, -info.dig / 6);
        c.copy(bowl).lerp(deep, depth * 0.75);
        g = 0.05 + depth * 0.32;
      } else if (info.kind === 'snake') {
        const depth = Math.min(1, -info.dig / 3);
        c.copy(ground[1]).lerp(snake, 0.35 + depth * 0.5);
        g = 0.12 + depth * 0.5;
      } else if (info.kind === 'pad') {
        c.copy(pad);
        g = 0.08;
      } else {
        const t = W().fbm(cd.x * 3 + 7, cd.y * 3, cd.z * 3, P.seed + 2) * 0.5 + 0.5;
        c.copy(ground[0]).lerp(ground[1], t);
        if (h < -P.hillAmp * 0.2) c.lerp(low, Math.min(1, (-h - P.hillAmp * 0.2) / Math.max(1, P.hillAmp)));
        c.lerp(ground[2], slope * 0.8);
        // psychedelic contour lines
        const contour = Math.abs(((h / 2.2) % 1 + 1) % 1 - 0.5);
        if (contour > 0.43) { c.lerp(accent, 0.55); g = 0.3; }
      }
      const j = 0.92 + r() * 0.16;
      c.multiplyScalar(j);
      for (let k = 0; k < 3; k++) {
        colors[(f + k) * 3] = c.r; colors[(f + k) * 3 + 1] = c.g; colors[(f + k) * 3 + 2] = c.b;
        glow[f + k] = g;
      }
    }
    geo.setAttribute('color', new THREE.BufferAttribute(colors, 3));
    geo.setAttribute('aGlow', new THREE.BufferAttribute(glow, 1));
    const mat = patchGlow(new THREE.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 0.88, metalness: 0.04 }));
    const mesh = new THREE.Mesh(geo, mat);
    mesh.name = 'terrain';
    return mesh;
  }

  function tubeAlong(points, radius, material, closed) {
    const curve = new THREE.CatmullRomCurve3(points, !!closed);
    const segs = Math.min(1200, Math.max(8, points.length * 2));
    return new THREE.Mesh(new THREE.TubeGeometry(curve, segs, radius, 6, !!closed), material);
  }

  function buildRails(P, group) {
    const pal = T().planets[P.id];
    const railMat = new THREE.MeshStandardMaterial({ color: col('#cfc6d8'), metalness: 0.85, roughness: 0.3, emissive: col(pal.accent), emissiveIntensity: 0.35 });
    const copMat = new THREE.MeshStandardMaterial({ color: col('#e8e0f0'), metalness: 0.9, roughness: 0.25, emissive: col(pal.rampEdge), emissiveIntensity: 0.55 });
    const postGeo = new THREE.CylinderGeometry(0.035, 0.045, 1, 5);
    const postMat = new THREE.MeshStandardMaterial({ color: col('#4b4058'), metalness: 0.6, roughness: 0.5 });
    P.rails.forEach(rl => {
      group.add(tubeAlong(rl.pts, rl.kind === 'coping' ? 0.07 : 0.055, rl.kind === 'coping' ? copMat : railMat, rl.closed));
      if (rl.kind === 'rail') {
        const step = Math.max(1, Math.floor(rl.pts.length / Math.max(2, Math.round(rl.total / 3))));
        for (let i = 0; i < rl.pts.length; i += step) {
          const p = rl.pts[i];
          const up = p.clone().normalize();
          const post = new THREE.Mesh(postGeo, postMat);
          post.scale.y = rl.h + 0.3;
          post.position.copy(p).addScaledVector(up, -(rl.h + 0.3) / 2);
          post.quaternion.setFromUnitVectors(new V3(0, 1, 0), up);
          group.add(post);
        }
      }
    });
  }

  // glowing lips on kickers and quarters; gyre ramps get a beacon
  function buildRampLights(P, group) {
    const pal = T().planets[P.id];
    const fx = T().fx;
    const gyres = [];
    const lipMat = new THREE.MeshBasicMaterial({ color: col(pal.rampEdge) });
    P.feats.forEach(f => {
      if (!(f.type === 'kicker' || f.type === 'quarter' || f.type === 'bank')) return;
      const u = f.type === 'kicker' ? f.L - 0.05 : f.L + (f.type === 'quarter' ? 0.02 : 0);
      const pts = [];
      for (let k = -f.w; k <= f.w + 1e-6; k += f.w / 6) {
        const d = W().localToDir(f, P.radius, u, k, new V3());
        pts.push(d.multiplyScalar(W().heightAt(P, d) + 0.04));
      }
      const m = f.gyre ? new THREE.MeshBasicMaterial({ color: col(fx.gyreIdle) }) : lipMat;
      group.add(tubeAlong(pts, f.gyre ? 0.09 : 0.05, m, false));
      if (f.gyre) {
        const base = W().localToDir(f, P.radius, f.L * 0.6, 0, new V3());
        const beamMat = new THREE.MeshBasicMaterial({ color: col(fx.gyreIdle), transparent: true, opacity: 0.12, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide });
        const beam = new THREE.Mesh(new THREE.CylinderGeometry(0.9, 2.4, 60, 10, 1, true), beamMat);
        beam.position.copy(base).multiplyScalar(W().heightAt(P, base) + 30);
        beam.quaternion.setFromUnitVectors(new V3(0, 1, 0), base);
        group.add(beam);
        gyres.push({ lip: m, beam: beamMat, f });
      }
    });
    return gyres;
  }

  // ------------------------------------------------------------ props
  function propKit(style, pal) {
    const acc = col(pal.accent);
    const std = (c, e, ei) => new THREE.MeshStandardMaterial({ color: col(c), flatShading: true, roughness: 0.8, emissive: col(e || '#000'), emissiveIntensity: ei || 0 });
    switch (style) {
      case 'ossuary': return [
        { geo: new THREE.TorusGeometry(2.4, 0.22, 5, 9, Math.PI), mat: std('#efe5d2', pal.accent, 0.08), scale: [0.8, 1.6], sink: 0.3, w: 2 },
        { geo: new THREE.DodecahedronGeometry(0.9, 0), mat: std('#d9ccb4'), scale: [0.5, 1.4], sink: 0.2, w: 3 },
        { geo: new THREE.CylinderGeometry(0.08, 0.12, 1.1, 5), mat: std('#fff1d6', '#ffb766', 0.9), scale: [0.8, 1.4], sink: -0.5, w: 2, glow: '#ffb766' }
      ];
      case 'vesper': return [
        { geo: new THREE.ConeGeometry(1.1, 9, 6), mat: std('#2b2442', '#8f86b8', 0.08), scale: [0.6, 1.4], sink: -3.5, w: 3 },
        { geo: new THREE.CylinderGeometry(0.1, 0.14, 4, 6), mat: std('#1d1830', '#ffcf6a', 0.0), scale: [0.9, 1.2], sink: -1.9, w: 2, glow: '#ffcf6a', glowUp: 2.1 },
        { geo: new THREE.TorusGeometry(3.2, 0.35, 5, 12, Math.PI), mat: std('#3d3557', pal.accent, 0.1), scale: [0.8, 1.3], sink: 0.2, w: 1 }
      ];
      case 'prism': return [
        { geo: new THREE.OctahedronGeometry(1, 0), mat: std('#7ff6ff', '#7ff6ff', 0.55), scale: [0.9, 2.4], stretch: 3.2, sink: 0.6, w: 3 },
        { geo: new THREE.OctahedronGeometry(1, 0), mat: std('#ff5cf0', '#ff5cf0', 0.5), scale: [0.6, 1.6], stretch: 2.5, sink: 0.5, w: 2 },
        { geo: new THREE.IcosahedronGeometry(1.2, 0), mat: std('#12384f'), scale: [0.6, 1.5], sink: 0.4, w: 2 }
      ];
      case 'cinder': return [
        { geo: new THREE.TetrahedronGeometry(1.4, 0), mat: std('#0d0608', '#ff3d00', 0.05), scale: [0.7, 2.2], stretch: 2.4, sink: 0.5, w: 3 },
        { geo: new THREE.ConeGeometry(1.4, 1.6, 7), mat: std('#2a1a1e', '#ff5a1f', 0.6), scale: [0.8, 1.5], sink: 0.3, w: 2, glow: '#ff5a1f', glowUp: 1.0 },
        { geo: new THREE.DodecahedronGeometry(1.1, 0), mat: std('#3b1712'), scale: [0.6, 1.6], sink: 0.4, w: 2 }
      ];
      default: return [ // hush
        { tree: true, mat: std('#c8d6f0', '#7dfcff', 0.05), trunk: std('#2b3458'), scale: [0.8, 1.8], sink: 0, w: 4 },
        { geo: new THREE.DodecahedronGeometry(1.3, 0), mat: std('#6f84b0'), scale: [0.7, 2.0], stretch: 1.8, sink: 0.6, w: 1 },
        { geo: new THREE.SphereGeometry(0.25, 6, 4), mat: std('#e9fbff', '#7dfcff', 1.2), scale: [0.8, 1.4], sink: -2.4, w: 1, glow: '#7dfcff' }
      ];
    }
  }

  function treeGeometry() {
    const parts = [];
    const add = (g, y) => { g.translate(0, y, 0); parts.push(g); };
    add(new THREE.ConeGeometry(1.6, 2.6, 6), 2.2);
    add(new THREE.ConeGeometry(1.25, 2.2, 6), 3.6);
    add(new THREE.ConeGeometry(0.85, 1.8, 6), 4.8);
    return mergeGeos(parts);
  }
  function mergeGeos(geos) {
    let total = 0;
    const flat = geos.map(g => g.index ? g.toNonIndexed() : g);
    flat.forEach(g => { total += g.attributes.position.count; });
    const pos = new Float32Array(total * 3);
    let o = 0;
    flat.forEach(g => { pos.set(g.attributes.position.array, o); o += g.attributes.position.array.length; });
    const out = new THREE.BufferGeometry();
    out.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    out.computeVertexNormals();
    return out;
  }

  function buildProps(P, group) {
    const pal = T().planets[P.id];
    const kit = propKit(pal.props, pal);
    const r = rng(P.idx * 131 + 9);
    const count = Math.min(520, Math.round(P.radius * P.radius * 0.045));
    const wsum = kit.reduce((s, k) => s + k.w, 0);
    const picks = kit.map(() => []);
    const info = {};
    const d = new V3();
    const railNear = (p) => P.rails.some(rl => rl.center.distanceTo(p) < rl.rad + 4 && rl.pts.some(q => q.distanceTo(p) < 4));
    let tries = 0;
    while (picks.reduce((s, a) => s + a.length, 0) < count && tries < count * 8) {
      tries++;
      d.set(r() * 2 - 1, r() * 2 - 1, r() * 2 - 1);
      if (d.lengthSq() > 1 || d.lengthSq() < 0.01) continue;
      d.normalize();
      const h = W().heightAt(P, d, info);
      if (info.mask > 0.02 || info.kind !== 'ground') continue;
      if (d.angleTo(P.spawnDir) * P.radius < 10) continue;
      const p = d.clone().multiplyScalar(h);
      if (railNear(p)) continue;
      let x = r() * wsum, k = 0;
      while (x > kit[k].w) { x -= kit[k].w; k++; }
      picks[k].push({ d: d.clone(), h, s: kit[k].scale[0] + r() * (kit[k].scale[1] - kit[k].scale[0]), yaw: r() * Math.PI * 2, tilt: (r() - 0.5) * 0.25 });
    }
    const glows = [];
    const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), q2 = new THREE.Quaternion(), sc = new V3();
    kit.forEach((k, i) => {
      const list = picks[i];
      if (!list.length) return;
      const geo = k.tree ? treeGeometry() : k.geo;
      const im = new THREE.InstancedMesh(geo, k.mat, list.length);
      list.forEach((it, j) => {
        q.setFromUnitVectors(new V3(0, 1, 0), it.d);
        q2.setFromAxisAngle(new V3(0, 1, 0), it.yaw);
        const qt = new THREE.Quaternion().setFromAxisAngle(new V3(1, 0, 0), it.tilt);
        q.multiply(q2).multiply(qt);
        sc.set(it.s, it.s * (k.stretch || 1), it.s);
        const p = it.d.clone().multiplyScalar(it.h - (k.sink || 0) * it.s);
        m4.compose(p, q, sc);
        im.setMatrixAt(j, m4);
        if (k.glow) glows.push({ p: it.d.clone().multiplyScalar(it.h + (k.glowUp || 0.7) * it.s), c: col(k.glow) });
      });
      im.instanceMatrix.needsUpdate = true;
      group.add(im);
      if (k.tree) {
        const trunk = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.18, 0.26, 1.4, 5).translate(0, 0.7, 0), k.trunk, list.length);
        for (let j = 0; j < list.length; j++) { im.getMatrixAt(j, m4); trunk.setMatrixAt(j, m4); }
        group.add(trunk);
      }
    });
    // floating motes / candle glows
    const r2 = rng(P.idx * 7 + 3);
    for (let i = 0; i < count * 0.5; i++) {
      d.set(r2() * 2 - 1, r2() * 2 - 1, r2() * 2 - 1).normalize();
      glows.push({ p: d.clone().multiplyScalar(W().heightAt(P, d) + 1.5 + r2() * 7), c: col(pal.accent), mote: true });
    }
    if (glows.length) {
      const gp = new Float32Array(glows.length * 3), gc = new Float32Array(glows.length * 3);
      glows.forEach((g, i) => { gp.set([g.p.x, g.p.y, g.p.z], i * 3); const m = g.mote ? 0.55 : 1; gc.set([g.c.r * m, g.c.g * m, g.c.b * m], i * 3); });
      const gg = new THREE.BufferGeometry();
      gg.setAttribute('position', new THREE.BufferAttribute(gp, 3));
      gg.setAttribute('color', new THREE.BufferAttribute(gc, 3));
      const pts = new THREE.Points(gg, new THREE.PointsMaterial({ map: glowTexture(), size: 1.6, vertexColors: true, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
      group.add(pts);
    }
  }

  // ----------------------------------------------------------- aurora
  function buildAurora(P, group) {
    const th = T().aurora;
    const R = P.radius;
    const mats = [];
    [1, -1].forEach((sgn, i) => {
      const h = th.height * R + 10;
      const geo = new THREE.CylinderGeometry(th.ringScale * R, th.ringScale * R * 1.2, h, 96, 8, true);
      const mat = new THREE.ShaderMaterial({
        transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending,
        uniforms: { uTime: { value: 0 }, uA: { value: col(th.colors[0]) }, uB: { value: col(th.colors[1]) }, uC: { value: col(th.colors[2]) }, uS: { value: th.strength }, uSeed: { value: P.idx * 3.7 + i } },
        vertexShader: `varying vec2 vUv; uniform float uTime,uSeed; void main(){ vUv = uv; vec3 p = position;
          float a = uv.x*6.2831; float w = sin(a*5.0+uTime*0.35+uSeed)*0.08 + sin(a*11.0-uTime*0.5)*0.04;
          p.xz *= 1.0 + w; gl_Position = projectionMatrix*modelViewMatrix*vec4(p,1.0); }`,
        fragmentShader: `varying vec2 vUv; uniform float uTime,uS,uSeed; uniform vec3 uA,uB,uC;
          void main(){ float x = vUv.x*6.2831; float y = vUv.y;
            float s = 0.5+0.5*sin(x*40.0 + sin(x*7.0+uTime*0.6+uSeed)*3.0 + uTime*0.25);
            s *= 0.55+0.45*sin(x*13.0 - uTime*0.4 + uSeed*2.0);
            float curtain = pow(s, 2.2);
            float fade = smoothstep(0.0,0.12,y)*pow(1.0-y,1.6);
            vec3 c = mix(uA, uB, smoothstep(0.1,0.55,y)); c = mix(c, uC, smoothstep(0.5,1.0,y));
            float pulse = 0.75+0.25*sin(uTime*0.7+uSeed+x*2.0);
            gl_FragColor = vec4(c*curtain*fade*uS*pulse*0.9, 1.0); }`
      });
      const m = new THREE.Mesh(geo, mat);
      const base = R * Math.cos(Math.asin(Math.min(0.95, th.ringScale))) + 4;
      m.position.set(0, sgn * (base + h / 2 + R * 0.05), 0);
      if (sgn < 0) m.rotation.x = Math.PI;
      group.add(m);
      mats.push(mat);
    });
    return mats;
  }

  function buildAtmosphere(P, group) {
    const pal = T().planets[P.id];
    const mat = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false, blending: THREE.AdditiveBlending,
      uniforms: { uC: { value: col(pal.accent) } },
      vertexShader: `varying vec3 vN; varying vec3 vV; void main(){ vec4 w = modelMatrix*vec4(position,1.0); vN = normalize(mat3(modelMatrix)*normal); vV = normalize(cameraPosition-w.xyz); gl_Position = projectionMatrix*viewMatrix*w; }`,
      fragmentShader: `varying vec3 vN; varying vec3 vV; uniform vec3 uC; void main(){ float f = pow(1.0-max(0.0,dot(vN,vV)),3.0); gl_FragColor = vec4(uC*f*0.9,1.0); }`
    });
    const m = new THREE.Mesh(new THREE.SphereGeometry(P.radius * 1.12 + 6, 48, 32), mat);
    group.add(m);
    return m;
  }

  function buildPlanet(P) {
    const group = new THREE.Group();
    group.name = 'planet-' + P.id;
    group.add(buildTerrain(P));
    buildRails(P, group);
    const gyres = buildRampLights(P, group);
    buildProps(P, group);
    const auroraMats = buildAurora(P, group);
    buildAtmosphere(P, group);
    const fx = T().fx;
    const ready = col(fx.gyreReady), idle = col(fx.gyreIdle);
    return {
      group,
      update(time, windowOpen) {
        auroraMats.forEach(m => { m.uniforms.uTime.value = time; });
        const k = windowOpen ? 0.5 + 0.5 * Math.sin(time * 8) : 0;
        gyres.forEach(g => {
          g.lip.color.copy(idle).lerp(ready, windowOpen ? 0.6 + 0.4 * k : 0);
          g.beam.color.copy(g.lip.color);
          g.beam.opacity = windowOpen ? 0.28 + 0.2 * k : 0.07;
        });
      }
    };
  }

  // ============================================================ BOARDS
  function boardTexture(recipe, variant) {
    const c = document.createElement('canvas');
    c.width = 128; c.height = 512;
    const g = c.getContext('2d');
    const A = variant ? recipe.b : recipe.a, B = variant ? recipe.a : recipe.b;
    g.fillStyle = recipe.deck; g.fillRect(0, 0, 128, 512);
    g.lineWidth = 6;
    const r = rng(recipe.name.length * 31 + (variant || 0) * 7);
    switch (recipe.motif) {
      case 'spiral':
        for (let i = 0; i < 260; i++) { const a = i * 0.22, rr = i * 0.22; g.fillStyle = i % 2 ? A : B; g.beginPath(); g.arc(64 + Math.cos(a) * rr, 256 + Math.sin(a) * rr * 2.4, 5, 0, 7); g.fill(); }
        break;
      case 'ribs':
        g.strokeStyle = A; for (let y = 90; y < 430; y += 34) { g.beginPath(); g.ellipse(64, y, 46, 14, 0, Math.PI, 0); g.stroke(); }
        g.fillStyle = B; g.fillRect(58, 70, 12, 380); break;
      case 'bell':
        g.fillStyle = A; g.beginPath(); g.moveTo(64, 140); g.quadraticCurveTo(10, 330, 20, 360); g.lineTo(108, 360); g.quadraticCurveTo(118, 330, 64, 140); g.fill();
        g.fillStyle = B; g.beginPath(); g.arc(64, 380, 14, 0, 7); g.fill(); break;
      case 'waves':
        g.strokeStyle = A; for (let y = 40; y < 500; y += 28) { g.beginPath(); for (let x = 0; x <= 128; x += 8) g.lineTo(x, y + Math.sin(x * 0.1 + y) * 10); g.stroke(); }
        g.strokeStyle = B; g.lineWidth = 3; for (let y = 54; y < 500; y += 56) { g.beginPath(); for (let x = 0; x <= 128; x += 8) g.lineTo(x, y + Math.cos(x * 0.12 + y) * 8); g.stroke(); } break;
      case 'flame':
        for (let i = 0; i < 9; i++) { g.fillStyle = i % 2 ? A : B; g.beginPath(); const x = 14 + i * 12.5; g.moveTo(x - 12, 470); g.quadraticCurveTo(x - 20, 300 - r() * 120, x, 120 + r() * 100); g.quadraticCurveTo(x + 20, 300, x + 12, 470); g.fill(); } break;
      case 'stars':
        for (let i = 0; i < 90; i++) { g.fillStyle = r() < 0.5 ? A : B; g.beginPath(); g.arc(r() * 128, r() * 512, 1 + r() * 4, 0, 7); g.fill(); }
        g.strokeStyle = B; g.lineWidth = 2; g.beginPath(); g.arc(64, 256, 40, 0, 7); g.stroke(); break;
      case 'visor':
        g.fillStyle = A; g.beginPath(); g.ellipse(64, 256, 46, 120, 0, 0, 7); g.fill();
        g.fillStyle = B; for (let y = 200; y < 320; y += 18) g.fillRect(28, y, 72, 6); break;
      case 'feather':
        g.strokeStyle = A; g.lineWidth = 4; g.beginPath(); g.moveTo(64, 460); g.lineTo(64, 60); g.stroke();
        for (let y = 80; y < 440; y += 12) { g.strokeStyle = (y / 12) % 2 ? A : B; g.beginPath(); g.moveTo(64, y); g.lineTo(18, y - 30); g.moveTo(64, y); g.lineTo(110, y - 30); g.stroke(); } break;
      case 'crown':
        g.fillStyle = A; g.beginPath(); g.moveTo(20, 320); g.lineTo(20, 220); g.lineTo(42, 260); g.lineTo(64, 200); g.lineTo(86, 260); g.lineTo(108, 220); g.lineTo(108, 320); g.fill();
        g.strokeStyle = B; for (let y = 340; y < 500; y += 22) { g.beginPath(); for (let x = 0; x <= 128; x += 8) g.lineTo(x, y + Math.sin(x * 0.15 + y) * 6); g.stroke(); } break;
      case 'moth':
        g.fillStyle = A; g.beginPath(); g.ellipse(36, 230, 30, 70, -0.4, 0, 7); g.ellipse(92, 230, 30, 70, 0.4, 0, 7); g.fill();
        g.fillStyle = B; g.beginPath(); g.ellipse(64, 260, 8, 60, 0, 0, 7); g.fill(); g.beginPath(); g.arc(36, 220, 10, 0, 7); g.arc(92, 220, 10, 0, 7); g.fill(); break;
      case 'orbits':
        g.strokeStyle = A; g.lineWidth = 3; for (let i = 1; i < 6; i++) { g.beginPath(); g.ellipse(64, 256, i * 11, i * 40, 0, 0, 7); g.stroke(); }
        g.fillStyle = B; for (let i = 1; i < 6; i++) { const a = r() * 7; g.beginPath(); g.arc(64 + Math.cos(a) * i * 11, 256 + Math.sin(a) * i * 40, 6, 0, 7); g.fill(); }
        g.fillStyle = '#000'; g.beginPath(); g.arc(64, 256, 9, 0, 7); g.fill(); break;
      case 'rails':
        g.strokeStyle = A; g.lineWidth = 5; g.beginPath(); g.moveTo(40, 0); g.lineTo(40, 512); g.moveTo(88, 0); g.lineTo(88, 512); g.stroke();
        g.strokeStyle = B; g.lineWidth = 8; for (let y = 10; y < 512; y += 30) { g.beginPath(); g.moveTo(26, y); g.lineTo(102, y); g.stroke(); } break;
    }
    g.fillStyle = 'rgba(0,0,0,0.25)'; g.fillRect(0, 0, 128, 30); g.fillRect(0, 482, 128, 30);
    const t = new THREE.CanvasTexture(c);
    t.anisotropy = 4;
    return t;
  }

  // popsicle deck outline, length along +Z (nose = +Z)
  function deckShape(len, wid) {
    const s = new THREE.Shape();
    const hl = len / 2, hw = wid / 2, r = hw;
    s.moveTo(-hw, -hl + r);
    s.lineTo(-hw, hl - r);
    s.absarc(0, hl - r, hw, Math.PI, 0, true);
    s.lineTo(hw, -hl + r);
    s.absarc(0, -hl + r, hw, 0, Math.PI, true);
    return s;
  }
  function kickBend(geo, len) {
    const p = geo.attributes.position;
    for (let i = 0; i < p.count; i++) {
      const z = p.getZ(i), az = Math.abs(z), k = len * 0.33;
      if (az > k) p.setY(i, p.getY(i) + (az - k) * 0.38);
    }
    p.needsUpdate = true;
    geo.computeVertexNormals();
  }
  function shapeUV(geo, len, wid) {
    const p = geo.attributes.position, uv = geo.attributes.uv;
    for (let i = 0; i < p.count; i++) uv.setXY(i, p.getX(i) / wid + 0.5, p.getZ(i) / len + 0.5);
    uv.needsUpdate = true;
  }

  function buildDeck(recipe, variant, scale) {
    const len = 0.82, wid = 0.215;
    const g = new THREE.Group();
    const shape = deckShape(len, wid);
    const ext = new THREE.ExtrudeGeometry(shape, { depth: 0.022, bevelEnabled: true, bevelSize: 0.006, bevelThickness: 0.006, bevelSegments: 1, curveSegments: 8 });
    ext.rotateX(Math.PI / 2); ext.translate(0, 0.011, 0);
    kickBend(ext, len);
    const side = new THREE.Mesh(ext, new THREE.MeshStandardMaterial({ color: col(recipe.deck), roughness: 0.7 }));
    g.add(side);
    const top = new THREE.ShapeGeometry(shape, 8); top.rotateX(-Math.PI / 2); top.translate(0, 0.0235, 0); kickBend(top, len);
    g.add(new THREE.Mesh(top, new THREE.MeshStandardMaterial({ color: col('#0e0a12'), roughness: 1 })));
    const bot = new THREE.ShapeGeometry(shape, 8); bot.rotateX(Math.PI / 2); bot.translate(0, -0.0185, 0); kickBend(bot, len); shapeUV(bot, len, wid);
    g.add(new THREE.Mesh(bot, new THREE.MeshStandardMaterial({ map: boardTexture(recipe, variant), roughness: 0.6, emissive: col('#ffffff'), emissiveIntensity: 0.12, emissiveMap: null })));
    // trucks + wheels
    const truckMat = new THREE.MeshStandardMaterial({ color: col('#b9b4c4'), metalness: 0.8, roughness: 0.35 });
    const wheelMat = new THREE.MeshStandardMaterial({ color: col(recipe.wheels), roughness: 0.5, emissive: col(recipe.wheels), emissiveIntensity: 0.25 });
    const wheelGeo = new THREE.CylinderGeometry(0.028, 0.028, 0.032, 10); wheelGeo.rotateZ(Math.PI / 2);
    const axleGeo = new THREE.CylinderGeometry(0.008, 0.008, 0.2, 6); axleGeo.rotateZ(Math.PI / 2);
    const hangGeo = new THREE.CylinderGeometry(0.018, 0.024, 0.035, 6);
    [0.25, -0.25].forEach(z => {
      const hg = new THREE.Mesh(hangGeo, truckMat); hg.position.set(0, -0.03, z); g.add(hg);
      const ax = new THREE.Mesh(axleGeo, truckMat); ax.position.set(0, -0.05, z); g.add(ax);
      [-0.09, 0.09].forEach(x => { const w = new THREE.Mesh(wheelGeo, wheelMat); w.position.set(x, -0.05, z); g.add(w); });
    });
    if (scale) g.scale.setScalar(scale);
    return g;
  }

  // ============================================================= RIDER
  // A hooded warlock standing sideways on the board. Built facing +X (chest)
  // with the board along Z; regular stance turns the body half round so the
  // left foot leads at the nose. Legs and arms are simple two-point limbs
  // re-aimed every frame, so crouch, lean and grabs read clearly.
  function buildRider(renderer) {
    const th = T().rider;
    const root = new THREE.Group(); root.name = 'rider';
    const scaled = new THREE.Group(); scaled.scale.setScalar(1.25); root.add(scaled);
    const boardPivot = new THREE.Group(); boardPivot.position.y = 0.078; scaled.add(boardPivot);
    const boardSpin = new THREE.Group(); boardPivot.add(boardSpin);
    let deck = null;
    const body = new THREE.Group(); scaled.add(body);
    const std = (c, e, ei) => new THREE.MeshStandardMaterial({ color: col(c), flatShading: true, roughness: 0.7, emissive: col(e || '#000'), emissiveIntensity: ei || 0 });
    const mCloak = std(th.cloak, th.cloakTrim, 0.12), mTrous = std(th.trousers, th.cloakTrim, 0.05), mSkin = std(th.skin), mShoe = std(th.shoes, th.shoes, 0.15), mHood = std(th.hood, th.cloakTrim, 0.1);
    const limb = (r0, r1, m) => { const g = new THREE.CylinderGeometry(r1, r0, 1, 6); g.translate(0, 0.5, 0); const mesh = new THREE.Mesh(g, m); body.add(mesh); return mesh; };
    const Y = new V3(0, 1, 0);
    function aim(mesh, a, b) { const d = tmpL.subVectors(b, a); const L = d.length(); mesh.position.copy(a); mesh.scale.set(1, L, 1); mesh.quaternion.setFromUnitVectors(Y, d.divideScalar(L)); }
    const tmpL = new V3();
    const thighs = [limb(0.07, 0.06, mTrous), limb(0.07, 0.06, mTrous)];
    const shins = [limb(0.055, 0.045, mTrous), limb(0.055, 0.045, mTrous)];
    const shoes = [0, 1].map(() => { const g = new THREE.SphereGeometry(0.065, 7, 5); g.scale(1.8, 0.7, 1.0); const m = new THREE.Mesh(g, mShoe); body.add(m); return m; });
    const torso = limb(0.15, 0.2, mCloak);
    const pelvis = new THREE.Mesh(new THREE.SphereGeometry(0.15, 7, 5), mTrous); body.add(pelvis);
    const uarms = [limb(0.05, 0.045, mCloak), limb(0.05, 0.045, mCloak)];
    const hands = [0, 1].map(() => { const m = new THREE.Mesh(new THREE.SphereGeometry(0.045, 6, 4), mSkin); body.add(m); return m; });
    // cape: half cone hanging behind the shoulders (−X)
    const capeG = new THREE.ConeGeometry(0.34, 0.95, 9, 1, true, Math.PI * 0.5, Math.PI);
    const cape = new THREE.Mesh(capeG, std(th.cloak, th.cloakTrim, 0.18)); cape.material.side = THREE.DoubleSide; body.add(cape);
    const trim = new THREE.Mesh(new THREE.TorusGeometry(0.3, 0.014, 4, 16, Math.PI), std(th.cloakTrim, th.cloakTrim, 1.2)); body.add(trim);
    const headG = new THREE.Group(); body.add(headG);
    const hood = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 6), mHood); hood.scale.set(1, 1.12, 1); headG.add(hood);
    const tip = new THREE.Mesh(new THREE.ConeGeometry(0.1, 0.34, 6), mHood); tip.position.set(-0.17, 0.12, 0); tip.rotation.z = 1.25; headG.add(tip);
    const face = new THREE.Mesh(new THREE.SphereGeometry(0.115, 8, 6), new THREE.MeshBasicMaterial({ color: 0x07020c })); face.position.set(0.07, -0.01, 0); face.scale.set(0.6, 1, 1); headG.add(face);
    [0.045, -0.045].forEach(z => { const e = new THREE.Mesh(new THREE.SphereGeometry(0.016, 5, 4), new THREE.MeshBasicMaterial({ color: col(th.glow) })); e.position.set(0.14, 0.01, z); headG.add(e); });
    // lantern orb in the back hand
    const orb = new THREE.Mesh(new THREE.SphereGeometry(0.055, 8, 6), new THREE.MeshBasicMaterial({ color: col(th.lantern) }));
    body.add(orb);
    const orbGlow = new THREE.Sprite(new THREE.SpriteMaterial({ map: glowTexture(), color: col(th.lantern), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
    orbGlow.scale.setScalar(0.6); orb.add(orbGlow);
    const lantern = new THREE.PointLight(col(th.lantern), th.lanternIntensity, th.lanternRange, 1.8);
    lantern.position.set(0, 1.6, 0); root.add(lantern);

    function setBoard(recipe, variant) {
      if (deck) boardSpin.remove(deck);
      deck = buildDeck(recipe, variant);
      boardSpin.add(deck);
    }

    const P = (x, y, z) => new V3(x, y, z);
    const hip = [P(0, 0, 0), P(0, 0, 0)], foot = [P(0, 0, 0), P(0, 0, 0)], knee = [P(0, 0, 0), P(0, 0, 0)];
    const sh = [P(0, 0, 0), P(0, 0, 0)], hand = [P(0, 0, 0), P(0, 0, 0)];
    const neck = new V3(), pel = new V3(), tmpK = new V3();
    const THIGH = 0.43, SHIN = 0.43;
    // two-bone leg: knee pushed toward the chest (+X)
    function solveKnee(h, f, out) {
      const d = tmpK.subVectors(f, h); const L = Math.min(d.length(), THIGH + SHIN - 1e-3);
      const a = (THIGH * THIGH - SHIN * SHIN + L * L) / (2 * L);
      const hgt = Math.sqrt(Math.max(0, THIGH * THIGH - a * a));
      const dir = d.clone().normalize();
      const side = new V3(1, 0, 0).addScaledVector(dir, -dir.x).normalize();
      out.copy(h).addScaledVector(dir, a).addScaledVector(side, hgt);
    }

    // pose: stance (1 regular, -1 goofy), crouch 0..1, lean -1..1, grab 0..1,
    // flip {roll, yaw, pitch, lift}, bail 0..1, headDir ±1 (+1 = towards the nose)
    function pose(o) {
      const reg = o.stance > 0;
      body.rotation.set(0, reg ? Math.PI : 0, 0);
      const cr = o.crouch || 0, gr = o.grab || 0;
      const zN = reg ? -1 : 1; // body-frame sign of the board's nose
      const deckY = 0.1 + (o.flip && o.flip.lift ? o.flip.lift * 0.6 : 0);
      foot[0].set(0.0, deckY + 0.02, 0.21 * zN); foot[1].set(0.0, deckY + 0.02, -0.2 * zN);
      const hy = 0.86 - cr * 0.3 - gr * 0.12;
      const lean = (o.lean || 0) * 0.12 * (reg ? -1 : 1);
      pel.set(lean - cr * 0.04, hy, 0);
      hip[0].set(pel.x, hy, 0.1 * zN); hip[1].set(pel.x, hy, -0.1 * zN);
      for (let i = 0; i < 2; i++) {
        solveKnee(hip[i], foot[i], knee[i]);
        aim(thighs[i], hip[i], knee[i]); aim(shins[i], knee[i], foot[i]);
        shoes[i].position.copy(foot[i]).add(tmpK.set(0.02, 0.02, 0)); shoes[i].rotation.y = 0;
      }
      pelvis.position.copy(pel);
      const bend = 0.12 + cr * 0.45 + gr * 0.35;
      neck.set(pel.x + Math.sin(bend) * 0.52, pel.y + Math.cos(bend) * 0.52, 0);
      aim(torso, pel, neck);
      // cape hangs from the shoulders, swept back
      cape.position.set(neck.x - 0.06, neck.y - 0.42, 0); cape.rotation.set(0, 0, -bend * 0.6 - 0.12 - (o.airy ? 0.35 : 0));
      trim.position.set(neck.x - 0.1, neck.y - 0.86, 0); trim.rotation.set(Math.PI / 2, 0, Math.PI / 2);
      headG.position.set(neck.x + 0.04, neck.y + 0.15, 0);
      const look = (o.headDir || 1) > 0 ? zN : -zN;
      headG.rotation.set(0, -look * Math.PI / 2 * 0.8, 0);
      // arms out for balance along the board; front hand dips to grab
      sh[0].set(neck.x - 0.02, neck.y - 0.05, 0.19 * zN); sh[1].set(neck.x - 0.02, neck.y - 0.05, -0.19 * zN);
      const swing = o.armSwing || 0;
      hand[0].set(sh[0].x + 0.12, sh[0].y - 0.38 + swing * 0.25, sh[0].z + 0.28 * zN);
      hand[1].set(sh[1].x - 0.06, sh[1].y - 0.34 + swing * 0.3, sh[1].z - 0.3 * zN);
      if (gr) hand[0].lerp(tmpK.set(0.12, deckY + 0.05, 0.05 * zN), gr);
      for (let i = 0; i < 2; i++) { aim(uarms[i], sh[i], hand[i]); hands[i].position.copy(hand[i]); }
      orb.position.copy(hand[1]).add(tmpK.set(0, -0.08, 0));
      // board
      const f = o.flip || { roll: 0, yaw: 0, pitch: 0, lift: 0 };
      boardSpin.rotation.set(f.pitch, f.yaw, f.roll, 'YXZ');
      boardPivot.position.y = 0.078 + (f.lift || 0);
      // bail: topple sideways
      const b = o.bail || 0;
      body.rotation.z = b * 1.3 * (reg ? -1 : 1);
      body.position.y = -b * 0.35;
    }
    // The Commuter (Elsewhere's warlock, the same model as the Unity game: nightcap, newspaper,
    // detached feet) rides in place of the stand-in limbs once his model loads; the lantern orb
    // stays in his back hand. See preview/shared/commuter.js.
    const standIn = thighs.concat(shins, shoes, uarms, hands, [torso, pelvis, cape, trim, headG]);
    const commuter = (window.ElsewhereCommuter && THREE.GLTFLoader)
      ? window.ElsewhereCommuter.create(THREE, THREE.GLTFLoader, { height: 1.3, renderer, onReady: () => { standIn.forEach(o => { o.visible = false; }); } })
      : null;
    if (commuter) {
      commuter.root.rotation.y = Math.PI / 2;   // he faces +Z; the rider's chest faces +X
      commuter.root.visible = false;
      commuter.whenReady.then(c => { c.root.visible = c.ready; });
      body.add(commuter.root);
    }
    let lastPose = 0;
    const basePose = pose;
    function poseAll(o) {
      basePose(o);
      if (!commuter || !commuter.ready) return;
      const now = performance.now() / 1000, dt = lastPose ? Math.min(0.1, now - lastPose) : 0; lastPose = now;
      const cr = Math.max(o.crouch || 0, (o.grab || 0) * 0.8);
      commuter.root.scale.set(1, 1 - cr * 0.3, 1);
      commuter.root.position.set((o.lean || 0) * 0.08 * (o.stance > 0 ? -1 : 1), (o.flip && o.flip.lift ? o.flip.lift * 0.6 : 0) + 0.06, 0);
      commuter.update(dt, o.airy ? { pose: 'run', rate: 0.8 } : { pose: 'ride' });
      orb.position.set(-0.05, 0.62 - cr * 0.2, (o.stance > 0 ? 1 : -1) * -0.32);
    }
    return { root, body, boardPivot, setBoard, pose: poseAll, lantern, commuter };
  }

  // ================================================================ FX
  function buildFx(scene) {
    const fx = T().fx;
    const rings = [];
    const ringGeo = new THREE.RingGeometry(0.6, 1, 40);
    function ring(pos, up, color, size, life) {
      const m = new THREE.Mesh(ringGeo, new THREE.MeshBasicMaterial({ color: col(color), transparent: true, opacity: 0.9, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide }));
      m.position.copy(pos); m.quaternion.setFromUnitVectors(new V3(0, 0, 1), up);
      scene.add(m); rings.push({ m, t: 0, life: life || 0.5, size: size || 3 });
    }
    // sparks
    const SP = 160;
    const spPos = new Float32Array(SP * 3), spVel = [], spLife = new Float32Array(SP);
    for (let i = 0; i < SP; i++) spVel.push(new V3());
    const spGeo = new THREE.BufferGeometry(); spGeo.setAttribute('position', new THREE.BufferAttribute(spPos, 3));
    const sparks = new THREE.Points(spGeo, new THREE.PointsMaterial({ map: glowTexture(), color: col(fx.grindSpark), size: 0.35, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
    sparks.frustumCulled = false; scene.add(sparks);
    let spI = 0;
    function spark(pos, dir, n) {
      for (let k = 0; k < n; k++) {
        const i = spI = (spI + 1) % SP;
        spPos[i * 3] = pos.x; spPos[i * 3 + 1] = pos.y; spPos[i * 3 + 2] = pos.z;
        spVel[i].copy(dir).multiplyScalar(-2 - Math.random() * 3).add(new V3(Math.random() - 0.5, Math.random() - 0.5, Math.random() - 0.5).multiplyScalar(4));
        spLife[i] = 0.25 + Math.random() * 0.3;
      }
    }
    // speed trail
    const TR = 48;
    const trPos = new Float32Array(TR * 3);
    const trGeo = new THREE.BufferGeometry(); trGeo.setAttribute('position', new THREE.BufferAttribute(trPos, 3));
    const trail = new THREE.Line(trGeo, new THREE.LineBasicMaterial({ color: col(fx.trail), transparent: true, opacity: 0.5, depthWrite: false, blending: THREE.AdditiveBlending }));
    trail.frustumCulled = false; scene.add(trail);
    // tether to the target planet during a launch window
    const tetGeo = new THREE.BufferGeometry().setFromPoints([new V3(), new V3()]);
    const tether = new THREE.Line(tetGeo, new THREE.LineDashedMaterial({ color: col(fx.tether), dashSize: 3, gapSize: 2, transparent: true, opacity: 0, depthWrite: false, blending: THREE.AdditiveBlending }));
    tether.frustumCulled = false; scene.add(tether);

    return {
      ring, spark,
      trailPush(p) {
        trPos.copyWithin(3, 0, (TR - 1) * 3);
        trPos[0] = p.x; trPos[1] = p.y; trPos[2] = p.z;
        trGeo.attributes.position.needsUpdate = true;
      },
      trailReset(p) { for (let i = 0; i < TR; i++) { trPos[i * 3] = p.x; trPos[i * 3 + 1] = p.y; trPos[i * 3 + 2] = p.z; } trGeo.attributes.position.needsUpdate = true; },
      trailOpacity(o) { trail.material.opacity = o; },
      tether(a, b, on, time) {
        const p = tetGeo.attributes.position;
        p.setXYZ(0, a.x, a.y, a.z); p.setXYZ(1, b.x, b.y, b.z); p.needsUpdate = true;
        tether.computeLineDistances();
        tether.material.opacity = on ? 0.35 + 0.25 * Math.sin(time * 6) : 0;
      },
      update(dt) {
        for (let i = rings.length - 1; i >= 0; i--) {
          const r = rings[i]; r.t += dt;
          const k = r.t / r.life;
          r.m.scale.setScalar(0.3 + k * r.size);
          r.m.material.opacity = 0.9 * (1 - k);
          if (k >= 1) { scene.remove(r.m); r.m.material.dispose(); rings.splice(i, 1); }
        }
        for (let i = 0; i < SP; i++) {
          if (spLife[i] <= 0) { spPos[i * 3 + 1] = 1e6; continue; }
          spLife[i] -= dt;
          spPos[i * 3] += spVel[i].x * dt; spPos[i * 3 + 1] += spVel[i].y * dt; spPos[i * 3 + 2] += spVel[i].z * dt;
        }
        spGeo.attributes.position.needsUpdate = true;
      }
    };
  }

  // ============================================================== ROOM
  // The skateboard room: a garage annex to the boat shed, by the water,
  // walls packed with boards. Returns the selectable boards and portal.
  function buildRoom(scene) {
    const th = T().room;
    const boards = T().boards;
    const std = (c, e, ei, rough) => new THREE.MeshStandardMaterial({ color: col(c), flatShading: true, roughness: rough || 0.85, emissive: col(e || '#000'), emissiveIntensity: ei || 0 });
    const room = new THREE.Group();
    scene.add(room);
    // room: x -6..6, z -5..5, y 0..4.4; open side (+z) faces the water
    const wood = std(th.wood), dark = std(th.woodDark), beam = std(th.beam);
    const plank = (w, h, mat) => new THREE.Mesh(new THREE.PlaneGeometry(w, h), mat);
    const r = rng(5);
    // floor planks
    for (let i = 0; i < 24; i++) {
      const p = plank(12, 0.42, std(new THREE.Color(th.floor).multiplyScalar(0.85 + r() * 0.3).getStyle()));
      p.rotation.x = -Math.PI / 2; p.position.set(0, 0, -5 + 0.21 + i * 0.43); room.add(p);
    }
    // back wall (z=-5) and side walls (x=±6): vertical planks
    const wallPlanks = (x0, z0, dirx, dirz, len, rotY) => {
      const n = Math.round(len / 0.36);
      for (let i = 0; i < n; i++) {
        const m = std(new THREE.Color(th.wood).multiplyScalar(0.75 + r() * 0.45).getStyle());
        const p = plank(0.35, 4.4, m);
        p.position.set(x0 + dirx * (i + 0.5) * (len / n), 2.2, z0 + dirz * (i + 0.5) * (len / n));
        p.rotation.y = rotY; room.add(p);
      }
    };
    wallPlanks(-6, -5, 1, 0, 12, 0);
    wallPlanks(-6, -5, 0, 1, 10, Math.PI / 2);
    wallPlanks(6, -5, 0, 1, 10, -Math.PI / 2);
    // roof beams (cylinders, rough-hewn)
    for (let i = 0; i < 6; i++) {
      const b = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.14, 12.2, 6), beam);
      b.rotation.z = Math.PI / 2; b.position.set(0, 4.3, -4.5 + i * 1.8); room.add(b);
    }
    const ceil = plank(12.4, 10.4, dark); ceil.rotation.x = Math.PI / 2; ceil.position.y = 4.42; room.add(ceil);
    // open doorway frame to the water
    [-6, 6].forEach(x => { const p = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.18, 4.4, 6), beam); p.position.set(x * 0.98, 2.2, 5); room.add(p); });
    // the water and a jetty outside
    const water = new THREE.Mesh(new THREE.CircleGeometry(400, 48), new THREE.MeshStandardMaterial({ color: col(th.water), roughness: 0.15, metalness: 0.6, emissive: col('#05142a'), emissiveIntensity: 0.4 }));
    water.rotation.x = -Math.PI / 2; water.position.set(0, -0.6, 200); room.add(water);
    const moonGlow = new THREE.Sprite(new THREE.SpriteMaterial({ map: glowTexture(), color: col(th.moon), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
    moonGlow.scale.setScalar(60); moonGlow.position.set(-80, 70, 300); room.add(moonGlow);

    // boards on the walls: a dense grid on the back wall and both sides
    const slots = [];
    const addWall = (origin, along, normal, cols, rows, spacing) => {
      for (let rI = 0; rI < rows; rI++) {
        for (let cI = 0; cI < cols; cI++) {
          const idx = slots.length;
          const recipe = boards[idx % boards.length];
          const variant = Math.floor(idx / boards.length) % 2;
          const d = buildDeck(recipe, variant, 1.45);
          const holder = new THREE.Group();
          // stand the deck up: nose up, graphic facing out of the wall
          d.rotation.x = -Math.PI / 2;
          holder.add(d);
          const p = origin.clone().addScaledVector(along, (cI - (cols - 1) / 2) * spacing).add(new V3(0, 0.85 + rI * 1.42, 0));
          holder.position.copy(p).addScaledVector(normal, 0.06);
          holder.lookAt(p.clone().add(normal));
          room.add(holder);
          slots.push({ holder, recipe, variant, base: holder.position.clone(), normal: normal.clone(), name: recipe.name + (variant ? ' (alt)' : '') });
        }
      }
    };
    addWall(new V3(0, 0, -5), new V3(1, 0, 0), new V3(0, 0, 1), 16, 3, 0.62);
    addWall(new V3(-6, 0, -0.6), new V3(0, 0, 1), new V3(1, 0, 0), 12, 3, 0.62);
    // pegs (little cylinders) under each board
    const pegGeo = new THREE.CylinderGeometry(0.02, 0.02, 0.18, 5);
    slots.forEach(s => { const pg = new THREE.Mesh(pegGeo, beam); pg.position.copy(s.base).add(new V3(0, -0.72, 0)).addScaledVector(s.normal, 0.05); pg.quaternion.setFromUnitVectors(new V3(0, 1, 0), s.normal); room.add(pg); });

    // workbench, bins of wheels, lanterns
    const bench = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 2.6, 5), beam);
    bench.rotation.z = Math.PI / 2; bench.position.set(4.5, 0.9, -2); room.add(bench);
    const top = plank(2.8, 0.9, dark); top.rotation.x = -Math.PI / 2; top.position.set(4.5, 0.95, -2); room.add(top);
    for (let i = 0; i < 18; i++) {
      const w = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.05, 8), std(boards[i % boards.length].wheels, boards[i % boards.length].wheels, 0.3));
      w.position.set(3.6 + r() * 1.8, 1.0, -2.3 + r() * 0.6); w.rotation.set(r() * 3, r() * 3, r() * 3); room.add(w);
    }
    const lights = [];
    [[-3, -2], [3, 1]].forEach(([x, z]) => {
      const l = new THREE.PointLight(col(th.lantern), 1.6, 16, 1.2); l.position.set(x, 3.6, z); room.add(l); lights.push(l);
      const g = new THREE.Sprite(new THREE.SpriteMaterial({ map: glowTexture(), color: col(th.lantern), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
      g.scale.setScalar(1.2); g.position.copy(l.position); room.add(g);
      const shade = new THREE.Mesh(new THREE.ConeGeometry(0.25, 0.3, 6, 1, true), std('#2a1a10', th.lantern, 0.4)); shade.position.copy(l.position).add(new V3(0, 0.2, 0)); room.add(shade);
    });
    room.add(new THREE.HemisphereLight(col('#8a7ac0'), col('#2a1a10'), 0.75));
    const wallLight = new THREE.PointLight(col('#ffd7a8'), 0.9, 12, 1.2); wallLight.position.set(0, 2.4, -1.5); room.add(wallLight);
    const sideLight = new THREE.PointLight(col('#ffd7a8'), 0.7, 10, 1.2); sideLight.position.set(-3.8, 2.4, -0.6); room.add(sideLight);

    // the skate portal on the right wall
    const portal = new THREE.Group();
    portal.position.set(5.9, 1.9, 1.6); portal.rotation.y = -Math.PI / 2;
    const pMat = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false, side: THREE.DoubleSide,
      uniforms: { uTime: { value: 0 }, uA: { value: col(th.portalA) }, uB: { value: col(th.portalB) }, uC: { value: col(th.portalC) }, uHot: { value: 0 } },
      vertexShader: `varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0); }`,
      fragmentShader: GLSL_NOISE + `varying vec2 vUv; uniform float uTime,uHot; uniform vec3 uA,uB,uC;
        void main(){ vec2 p = vUv-0.5; float r = length(p)*2.0; float a = atan(p.y,p.x);
          float sw = a*3.0 + 6.0/(r+0.25) - uTime*(2.0+uHot*6.0);
          float n = fbm(vec3(cos(sw)*2.0, sin(sw)*2.0, r*3.0 + uTime*0.3));
          vec3 c = mix(uA, uB, n); c = mix(c, uC, smoothstep(0.55,0.9,sin(sw)*0.5+0.5));
          float core = exp(-r*r*6.0)*(1.0+uHot*2.0);
          float edge = 1.0-smoothstep(0.85,1.0,r);
          gl_FragColor = vec4(c*(0.6+n)+vec3(core), edge); }`
    });
    const disc = new THREE.Mesh(new THREE.CircleGeometry(1.5, 64), pMat); portal.add(disc);
    const rim = new THREE.Mesh(new THREE.TorusGeometry(1.55, 0.09, 6, 40), std('#1a0f22', th.portalB, 1.2)); portal.add(rim);
    const pl = new THREE.PointLight(col(th.portalA), 1.6, 10, 1.5); pl.position.set(0, 0, 0.8); portal.add(pl);
    room.add(portal);

    const selLight = new THREE.PointLight(col(th.portalB), 0, 3.2, 1.5); room.add(selLight);
    return {
      group: room, slots, portal,
      update(time, sel, hot) {
        if (sel >= 0) { const s = slots[sel]; selLight.position.copy(s.base).addScaledVector(s.normal, 1.0); selLight.intensity = 1.1 + 0.2 * Math.sin(time * 3); } else selLight.intensity = 0;
        pMat.uniforms.uTime.value = time;
        pMat.uniforms.uHot.value = hot || 0;
        slots.forEach((s, i) => {
          const on = i === sel;
          const tgt = s.base.clone().addScaledVector(s.normal, on ? 0.35 + 0.04 * Math.sin(time * 4) : 0);
          s.holder.position.lerp(tgt, 0.2);
        });
        lights.forEach((l, i) => { l.intensity = 1.1 + 0.12 * Math.sin(time * 9 + i * 3) * Math.sin(time * 3.3 + i); });
      }
    };
  }

  window.SkateArt = { buildSky, buildBlackHole, buildOrbitLines, buildPlanet, buildRider, buildFx, buildRoom, buildDeck, glowTexture };
})();
