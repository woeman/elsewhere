// The Veil's sky, dressed for television. Watch mode only: real volumetric clouds in the
// same coverage field as the game's cloud deck (the flat slices and puffs step aside),
// shafts of sunlight, shadows on the ship and a gentle film finish.
import { ATMO, CLOUDS } from '../shaders.js';
export function dressSky(g) {
  const T = g.THREE, { scene, camera, renderer, U, R, C } = g, look = { cloudScale: 0.5, shafts: 1 };
  const small = o => Object.assign({ depthBuffer: false, stencilBuffer: false, generateMipmaps: false, minFilter: T.LinearFilter, magFilter: T.LinearFilter }, o);
  const S = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  const N = 64, CELLP = N + 2, ATLAS = CELLP * 8;
  function volume() {
    let s = 9137; const rnd = () => ((s = Math.imul(s ^ (s >>> 15), 2246822519) + 374761393 | 0) >>> 0) / 4294967296;
    const out = (f, fill) => { const a = new Float32Array(N * N * N); fill(a, f); return a; };
    const worley = f => out(f, a => {
      const P = new Float32Array(f * f * f * 3); for (let i = 0; i < P.length; i++) P[i] = rnd();
      const c = N / f;
      for (let z = 0, k = 0; z < N; z++) for (let y = 0; y < N; y++) for (let x = 0; x < N; x++, k++) {
        const X = x / c, Y = y / c, Z = z / c, ix = X | 0, iy = Y | 0, iz = Z | 0; let m = 9;
        for (let dz = -1; dz < 2; dz++) for (let dy = -1; dy < 2; dy++) for (let dx = -1; dx < 2; dx++) {
          const q = (((iz + dz + f) % f) * f + (iy + dy + f) % f) * f + (ix + dx + f) % f;
          const ax = ix + dx + P[q * 3] - X, ay = iy + dy + P[q * 3 + 1] - Y, az = iz + dz + P[q * 3 + 2] - Z, d = ax * ax + ay * ay + az * az; if (d < m) m = d; }
        a[k] = 1 - Math.min(1, Math.sqrt(m)); } });
    const value = f => out(f, a => {
      const P = new Float32Array(f * f * f); for (let i = 0; i < P.length; i++) P[i] = rnd(); const c = N / f, S = t => t * t * (3 - 2 * t);
      for (let z = 0, k = 0; z < N; z++) for (let y = 0; y < N; y++) for (let x = 0; x < N; x++, k++) {
        const X = x / c, Y = y / c, Z = z / c, i = X | 0, j = Y | 0, l = Z | 0, u = S(X - i), v = S(Y - j), w = S(Z - l), i1 = (i + 1) % f, j1 = (j + 1) % f, l1 = (l + 1) % f;
        const A = (q, r, t) => P[(t * f + r) * f + q], L = (p, q, t) => p + (q - p) * t;
        a[k] = L(L(L(A(i, j, l), A(i1, j, l), u), L(A(i, j1, l), A(i1, j1, l), u), v), L(L(A(i, j, l1), A(i1, j, l1), u), L(A(i, j1, l1), A(i1, j1, l1), u), v), w); } });
    const w4 = worley(4), w8 = worley(8), w14 = worley(16), v4 = value(4), v8 = value(8);
    const base = new Float32Array(N * N * N), det = new Float32Array(N * N * N); let b0 = 9, b1 = -9, d0 = 9, d1 = -9;
    for (let i = 0; i < base.length; i++) { const b = base[i] = w4[i] * 0.5 + w8[i] * 0.24 + v4[i] * 0.2 + v8[i] * 0.1, d = det[i] = w8[i] * 0.55 + w14[i] * 0.45; if (b < b0) b0 = b; if (b > b1) b1 = b; if (d < d0) d0 = d; if (d > d1) d1 = d; }
    const px = new Uint8Array(ATLAS * ATLAS * 4), wr = v => (v + N) % N;
    for (let z = 0; z < N; z++) { const ox = (z % 8) * CELLP, oy = (z >> 3) * CELLP, z1 = (z + 1) % N;
      for (let y = 0; y < CELLP; y++) for (let x = 0; x < CELLP; x++) { const i = wr(y - 1) * N + wr(x - 1), p = ((oy + y) * ATLAS + ox + x) * 4;
        px[p] = (base[z * N * N + i] - b0) / (b1 - b0) * 255; px[p + 1] = (base[z1 * N * N + i] - b0) / (b1 - b0) * 255; px[p + 2] = (det[z * N * N + i] - d0) / (d1 - d0) * 255; px[p + 3] = (det[z1 * N * N + i] - d0) / (d1 - d0) * 255; } }
    const t = new T.DataTexture(px, ATLAS, ATLAS, T.RGBAFormat); t.magFilter = t.minFilter = T.LinearFilter; t.wrapS = t.wrapT = T.ClampToEdgeWrapping; t.generateMipmaps = false; t.needsUpdate = true; return t;
  }
  const VOL = { value: volume() };
  const GLSL_VOL = `uniform sampler2D uVol;
  vec2 vol(vec3 p){ p=fract(p)*64.; float z=min(floor(p.z),63.); vec2 c=vec2(mod(z,8.),floor(z/8.)); vec4 s=texture2D(uVol,(c*66.+1.+p.xy)/528.); return mix(s.rb,s.ga,p.z-z); }`;


  const quadCam = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1), quadScene = new T.Scene(), quad = new T.Mesh(new T.PlaneGeometry(2, 2)); quad.frustumCulled = false; quadScene.add(quad);
  const VS = 'varying vec2 vUv; void main(){ vUv=uv; gl_Position=vec4(position.xy,0.,1.); }';
  const pass = (mat, to) => { const old = renderer.getRenderTarget(), ac = renderer.autoClear; renderer.autoClear = true; quad.material = mat; renderer.setRenderTarget(to); renderer.render(quadScene, quadCam); renderer.setRenderTarget(old); renderer.autoClear = ac; };
  // how far away the solid things are (ship, isles, relay), packed into a picture
  const FARM = 90000, depthMat = new T.ShaderMaterial({ side: T.DoubleSide, vertexShader: '#include <common>\n#include <logdepthbuf_pars_vertex>\nvarying vec3 vP; void main(){ vec4 p=vec4(position,1.);\n#ifdef USE_INSTANCING\n p=instanceMatrix*p;\n#endif\n vec4 w=modelMatrix*p; vP=w.xyz-cameraPosition; gl_Position=projectionMatrix*viewMatrix*w;\n#include <logdepthbuf_vertex>\n}',
    fragmentShader: '#include <common>\n#include <packing>\n#include <logdepthbuf_pars_fragment>\nvarying vec3 vP; void main(){\n#include <logdepthbuf_fragment>\n gl_FragColor=packDepthToRGBA(min(length(vP)/' + FARM.toFixed(1) + ',.99998)); }' });
  let depthRT = null, cloudRT = null, shaftRT = null; const white = new T.Color(1, 1, 1), oldC = new T.Color();
  look.solid = o => o.traverse(m => { if (m.isMesh) m.layers.enable(1); });
  function depthPass() { const old = renderer.getRenderTarget(), a = renderer.getClearAlpha(), sm = renderer.shadowMap.autoUpdate; renderer.getClearColor(oldC); renderer.setClearColor(white, 1); scene.overrideMaterial = depthMat; camera.layers.set(1); renderer.shadowMap.autoUpdate = false; renderer.setRenderTarget(depthRT); renderer.clear(); renderer.render(scene, camera); camera.layers.set(0); scene.overrideMaterial = null; renderer.shadowMap.autoUpdate = sm; renderer.setClearColor(oldC, a); renderer.setRenderTarget(old); }
  const DIST = '#include <packing>\nuniform sampler2D uDepth; float far(vec2 uv){ float d=unpackRGBAToDepth(texture2D(uDepth,uv)); return d>.9999?1e9:d*' + FARM.toFixed(1) + '; }\n';
  const cu = { ...U, uVol: VOL, uDepth: { value: null }, uCam: { value: new T.Vector3() }, uInv: { value: new T.Matrix4() }, uFade: { value: 1 }, uLow: { value: 0 } };
  const STEPS = 96;
  const cloudMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, uniforms: cu, vertexShader: VS, fragmentShader: '#include <common>\n' + DIST + ATMO + CLOUDS + GLSL_VOL + `
    uniform vec3 uCam; uniform mat4 uInv; uniform float uFade; varying vec2 vUv; float hgt, topH;
    float shape(vec3 p){ hgt=length(p-uPC)-PR; float c=cloudCov(p.xz); topH=1500.+520.+mix(-260.,1150.,smoothstep(.60,.98,c)); float h=(hgt-1460.)/(topH-1460.); if(h<=0.||h>=1.) return 0.; return smoothstep(.50,.72,c)*smoothstep(0.,.13,h)*(1.-smoothstep(.45,1.,h))*1.16; }
    float cloud(vec3 p,float s,float fine){ if(s<=.02) return 0.; vec3 q=p+vec3(uTime*5.,uTime*-1.5,uTime*2.); float d=s*(.74+.5*vol(q/6100.+.21).x)-(1.-vol(q/2050.).x)*.92; if(d<=0.) return 0.; if(fine>.02){ float e=(1.-vol(q/455.+.37).y)*.42; if(fine>.5) e+=(1.-vol(q/127.).y)*.17*fine; d-=e*fine*(1.-smoothstep(0.,.75,d)); } return clamp(d*2.6,0.,1.); }
    float ign(vec2 p){ return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715)))); }
    void main(){ gl_FragColor=vec4(0.,0.,0.,1.); if(uFade<.01) return; vec4 f=uInv*vec4(vUv*2.-1.,1.,1.); vec3 rd=normalize(f.xyz/f.w-uCam), ro=uCam-uPC; float tmax=min(far(vUv),36000.);
      vec2 pl=rsph(ro,rd,PR); if(pl.x>0.) tmax=min(tmax,pl.x); float alt=length(ro)-PR; vec2 hi=rsph(ro,rd,PR+3180.), lo=rsph(ro,rd,PR+1450.); if(hi.y<0.) return; float t0=max(hi.x,0.), t1=min(tmax,hi.y); if(alt<1450.) t0=max(t0,lo.y); else if(lo.x>0.) t1=min(t1,lo.x); if(t1<=t0) return;
      float mu=dot(rd,uSunDir), ph=mix(.6,1.,.5+.5*mu)+pow(max(mu,0.),7.)*.55+pow(max(mu,0.),60.)*1.6; float Tr=1., t=t0+max(26.,t0*.026)*ign(gl_FragCoord.xy), md=0., mw=0.; vec3 A=vec3(0.); vec3 sun=vec3(-1.), sky=vec3(0.);
      for(int i=0;i<${STEPS};i++){ if(t>t1||Tr<.025) break; vec3 p=uCam+rd*t; float ds=max(30.,t*.026), s=shape(p), fine=1.-smoothstep(1500.,11000.,t)*.8, d=cloud(p,s,fine);
        if(d>.004){ if(sun.x<0.){ sun=sunTrans(p-uPC); sky=skyAmbient(p-uPC,normalize(p-uPC)); } float h0=hgt, o=0.; vec3 lp=p; float ls=45.; for(int k=0;k<4;k++){ lp+=uSunDir*ls; o+=cloud(lp,shape(lp),k<2?fine*.6:0.)*ls; ls*=2.1; } float hh=clamp((h0-1460.)/900.,0.,1.); float beer=exp(-o*.0105)*.80+exp(-o*.0021)*.20, powder=1.-.45*exp(-d*7.);
          vec3 L=sun*uSunI*beer*powder*ph*.185+sky*(.55+.9*hh)*(1.-.3*d); float al=1.-exp(-d*ds*.0125); al*=1.-smoothstep(19000.,34000.,t); A+=Tr*al*L; md+=Tr*al*t; mw+=Tr*al; Tr*=1.-al; ds*=mix(1.,.75,d); }
        else if(s<=.02){ float up=-dot(rd,normalize(p-uPC)); ds=max(ds*1.5,hgt>2700.?(hgt-2700.)/max(up,.05)*.6:0.); }
        t+=ds; }
      if(mw>.002){ vec3 aL,aT; atmo(ro,rd,md/mw,6,aL,aT); A=A*aT+aL*(1.-Tr); }
      Tr=mix(1.,Tr,uFade); gl_FragColor=vec4(A*uFade,Tr); }` });
  const shaftMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, vertexShader: VS, uniforms: { uCloud: { value: null }, uDepth: { value: null }, uSunPos: { value: new T.Vector2() }, uAspect: { value: 1 }, uOn: { value: 1 } }, fragmentShader: DIST + `uniform sampler2D uCloud; uniform vec2 uSunPos; uniform float uAspect,uOn; varying vec2 vUv; void main(){ if(uOn<.01){ gl_FragColor=vec4(0.); return; } vec2 d=(uSunPos-vUv)/30.; float j=fract(52.98*fract(dot(gl_FragCoord.xy,vec2(.0671,.00584)))); vec2 q=vUv+d*j; float s=0.,w=1.,n=0.; for(int i=0;i<30;i++){ vec2 c=clamp(q,.001,.999); float m=texture2D(uCloud,c).a; m*=m; if(far(c)<8e4) m=0.; vec2 e=(c-uSunPos)*vec2(uAspect,1.); s+=m*w*exp(-dot(e,e)*9.); n+=w; w*=.965; q+=d; } vec2 e=(vUv-uSunPos)*vec2(uAspect,1.); gl_FragColor=vec4(vec3(s/n*uOn*exp(-dot(e,e)*1.4)),1.); }` });
  const joinMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, vertexShader: VS, uniforms: { uScene: { value: null }, uCloud: { value: null }, uShaft: { value: null }, uDepth: { value: null }, uPix2: { value: new T.Vector2() }, uSunCol: { value: new T.Color() } }, fragmentShader: DIST + `uniform sampler2D uScene,uCloud,uShaft; uniform vec2 uPix2; uniform vec3 uSunCol; varying vec2 vUv; void main(){ float z=far(vUv); vec4 c=vec4(0.); float w=0.; vec2 b=(floor(vUv/uPix2)+.5)*uPix2; for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++){ vec2 q=b+vec2(float(x),float(y))*uPix2, o=(vUv-q)/uPix2; float k=exp(-dot(o,o)*.85), zz=far(q); k*=1./(1.+abs(log(zz/z))*220.); c+=texture2D(uCloud,q)*k; w+=k; } c/=max(w,1e-5); vec3 s=texture2D(uScene,vUv).rgb; s=(s.r+s.g+s.b<1e5)?clamp(s,0.,14.):vec3(0.); /* a broken pixel would bloom into a flash */ gl_FragColor=vec4(s*c.a+c.rgb+uSunCol*texture2D(uShaft,vUv).r,1.); }` });
  const joinPass = { enabled: true, needsSwap: true, clear: false, renderToScreen: false, dispose() {}, setSize() {}, render(r, write, read) { joinMat.uniforms.uScene.value = read.texture; pass(joinMat, this.renderToScreen ? null : write); } };
  g.composer.insertPass(joinPass, 1); if (renderer.capabilities.isWebGL2) { g.composer.renderTarget1.samples = 4; g.composer.renderTarget2.samples = 4; }
  // the isles up close: rock, turf and scrub instead of plain painted slopes
  g.scene.traverse(o => { const m = o.material; if (!o.isMesh || !m || !m.fragmentShader || !m.fragmentShader.includes('vec3 c = vCol *') || m.userData.rich) return; m.userData.rich = true; m.fragmentShader = m.fragmentShader.replace('void main(){', `uniform sampler2D uNoise;
      float nz(vec2 p){ return texture2D(uNoise,p).b; }
      void main(){`).replace('vec3 n = normalize(vN);', `vec3 n = normalize(vN); vec3 upN=normalize(vW-uPC); float dd=length(cameraPosition-vW), slope=1.-clamp(dot(n,upN),0.,1.), hh=length(vW-uPC)-PR; vec2 q=vW.xz;
      { float far=smoothstep(15000.,30000.,dd); if(far>0.&&(hh<1.||fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))))<far)) discard; } // from high up the isles melt into the painted world
      float a1=nz(q/310.), a2=mix(nz(q/67.+.3),.5,smoothstep(6000.,16000.,dd)), a3=nz(q/15.+.7)*exp(-dd/900.)+.5*(1.-exp(-dd/900.)); float e=6.; float gx=nz((q+vec2(e,0.))/67.+.3)-a2, gz=nz((q+vec2(0.,e))/67.+.3)-a2; vec3 tx=normalize(cross(upN,vec3(0.,0.,1.))), tz=cross(tx,upN); n=normalize(n-(tx*gx+tz*gz)*1.7*exp(-dd/4500.));
      vec3 rock=mix(vec3(.10,.09,.085),vec3(.34,.30,.25),nz(vec2(hh/38.+a2*.3,q.x/900.)))*(.7+.6*a3), turf=mix(vec3(.045,.085,.025),vec3(.20,.22,.07),a1*.6+a2*.5)*(.65+.7*a3), wood=vec3(.018,.040,.016)*(.6+1.1*a3); float rk=smoothstep(.20,.40,slope+(a2-.5)*.22); vec3 vc=mix(turf,wood,smoothstep(.52,.60,a1*.65+a2*.4)*step(9.,hh)); vc=mix(vc,rock,rk); vc=mix(vec3(.55,.45,.31)*(.7+.45*a2),vc,smoothstep(2.6,6.5,hh+(a2-.5)*5.)); vc*=mix(.45,1.,smoothstep(.1,1.6,hh)); vc=mix(vc,vCol,smoothstep(.6,.8,min(vCol.r,vCol.b)));`).replace('vec3 c = vCol *', 'vec3 c = vc *'); m.needsUpdate = true; });
  // the dark: fewer, finer stars and far richer nebulas
  { const m = g.sky.material; m.fragmentShader = m.fragmentShader.replace('stars(d, 220.0, 0.962 - band * 0.05, 0.8)', 'stars(d, 220.0, 0.978 - band * 0.05, 0.6)').replace('stars(d, 520.0, 0.985 - band * 0.05, 0.5)', 'stars(d, 520.0, 0.989 - band * 0.07, 0.42)').replace('stars(d, 80.0, 0.975, 1.6)', 'stars(d, 80.0, 0.986, 1.7)')
      .replace(/smoothstep\(0\.42, 0\.8, s \+ m \* 0\.25\) \* 0\.09 \+ fil \* 0\.05 \* m/g, 'smoothstep(0.36, 0.8, s + m * 0.25) * 0.24 + fil * 0.20 * m').replace(/smoothstep\(0\.62, 0\.9, s\) \* 0\.06/g, 'smoothstep(0.55, 0.85, s) * 0.16').replace('(0.012 + 0.06 * core)', '(0.05 + 0.20 * core)'); m.needsUpdate = true; }
  g.scene.traverse(o => { const m = o.material; if (m && m.fragmentShader && m.fragmentShader.includes('float curtain')) { m.fragmentShader = m.fragmentShader.replace('x * 0.3)', 'x * 0.3141593)'); m.needsUpdate = true; } }); // the curtain joins up behind
  const fill = new T.DirectionalLight(0xbcd0ff, 0); scene.add(fill, fill.target); look.fill = fill;
  { const m = g.sea.mesh.material; m.fragmentShader = m.fragmentShader.replace('* 512.0 * sc[i].x * 18.0', '* 512.0 * sc[i].x * 10.5').replace('vec3 c = body * (', 'vec3 c = body * 1.9 * (').replace('float a = (1.0 - smoothstep(0.62', `{ float fo=smoothstep(.62,.80,wv(xz/36.+uTime*.012)*.55+wv(xz/9.-uTime*.02)*.45)*smoothstep(.45,.7,wv(xz/520.+uTime*.003)); c+=(vS*uSunI*.10+skyAmbient(vW-uPC,up)*.8)*fo*exp(-dist/1100.)*.5; }
      float a = (1.0 - smoothstep(0.62`); m.needsUpdate = true; }
  for (const c of g.clouds) c.visible = false; g.puffs.mesh.visible = false;
  const sun = g.sunLight; renderer.shadowMap.enabled = true; renderer.shadowMap.type = T.PCFSoftShadowMap; sun.castShadow = true; sun.shadow.mapSize.setScalar('redraw' in Watch ? 1024 : 2048); sun.shadow.normalBias = 0.03; sun.shadow.bias = -0.0004; const sc = sun.shadow.camera; sc.left = sc.bottom = -22; sc.right = sc.top = 22; sc.near = 10; sc.far = 220; sc.updateProjectionMatrix();
  let key = ''; look.resize = () => { key = ''; };
  function sizes() { const w = Math.max(2, renderer.domElement.width), h = Math.max(2, renderer.domElement.height), k = w + 'x' + h + 'x' + look.cloudScale; if (k === key) return; key = k; for (const t of [depthRT, cloudRT, shaftRT]) if (t) t.dispose(); const cw = Math.max(2, Math.round(w * look.cloudScale)), ch = Math.max(2, Math.round(h * look.cloudScale)); depthRT = new T.WebGLRenderTarget(w, h, { minFilter: T.NearestFilter, magFilter: T.NearestFilter, generateMipmaps: false }); cloudRT = new T.WebGLRenderTarget(cw, ch, small({ type: T.HalfFloatType })); shaftRT = new T.WebGLRenderTarget(cw >> 1, ch >> 1, small({})); for (const m of [cloudMat, shaftMat, joinMat]) m.uniforms.uDepth.value = depthRT.texture; shaftMat.uniforms.uCloud.value = joinMat.uniforms.uCloud.value = cloudRT.texture; joinMat.uniforms.uShaft.value = shaftRT.texture; joinMat.uniforms.uPix2.value.set(1 / cw, 1 / ch); }
  const p = new T.Vector3(), fwd = new T.Vector3(), col = new T.Color();
  look.step = () => { sizes(); camera.updateMatrixWorld(); camera.updateProjectionMatrix(); const alt = g.altitudeOf(camera.position); cu.uCam.value.copy(camera.position);
    p.copy(camera.position); const near = camera.near, farz = camera.far; // a gentler matrix for rays: the game's far plane is a hundred thousand km out
    camera.near = 1; camera.far = 1000; camera.updateProjectionMatrix(); cu.uInv.value.multiplyMatrices(camera.matrixWorld, camera.projectionMatrixInverse); camera.near = near; camera.far = farz; camera.updateProjectionMatrix();
    cu.uFade.value = 1 - S(26000, 40000, alt); g.fx.uniforms.uWhite.value = 0; g.hemi.intensity = 1.7; const sp = S(9000, 24000, alt); fill.intensity = .55 * sp + .1; fill.position.copy(camera.position).addScaledVector(g.upAt(g.S.pos, p), 30); fill.target.position.copy(g.S.pos); camera.getWorldDirection(fwd); const facing = fwd.dot(g.sunDir); p.copy(camera.position).addScaledVector(g.sunDir, 500); camera.near = 1; camera.far = 1000; camera.updateProjectionMatrix(); p.project(camera); camera.near = near; camera.far = farz; camera.updateProjectionMatrix();
    const u = shaftMat.uniforms; u.uSunPos.value.set(p.x * .5 + .5, p.y * .5 + .5); u.uAspect.value = camera.aspect; u.uOn.value = S(.3, .75, facing) * look.shafts; g.sunColor(camera.position, col); joinMat.uniforms.uSunCol.value.copy(col).multiplyScalar(.62 * (1 - .93 * S(4000, 20000, alt)));
    depthPass(); pass(cloudMat, cloudRT); pass(shaftMat, shaftRT); };
  return look;
}
