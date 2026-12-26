// =====================================================================
// The Welkin, dressed for television. Only loaded in watch mode.
//  - real volumetric clouds (a ray march at half size, laid back over the
//    picture by depth) in place of the soft puffs
//  - a deeper sea: swell, ripples, foam, shallows, sun glitter
//  - a richer sky: high cirrus, a coloured star river, a banded ringed moon
//  - shafts of light, vapour ribbons, soft spray, a gentle film finish
// The flight, the light presets and the shape of the weather are the game's.
// =====================================================================
export function dress(g) {
  const T = g.THREE, { scene, camera, renderer, U, W, skyU } = g, { GLSL_NOISE, GLSL_FOG, GLSL_CURVE, GLSL_GLORY, rng } = g.noise;
  const THIN = { value: 1 };
  const look = { shafts: 1, thin: THIN, cloudScale: 0.5, grade: 1, extraFog: 0 };
  const gl2 = renderer.capabilities.isWebGL2;

  // ----------------------------------------------------------- 3D noise, packed in a flat picture
  // 64 slices of billowy cloud noise, each with a one-texel border; red and green (and blue and
  // alpha) hold neighbouring slices, so one look-up gives a smooth 3D sample of both noises.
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

  // ------------------------------------------------- the weather from above: a map round the camera
  const MAP = 1024, SPAN = 26000, NT = 49;
  const small = o => Object.assign({ depthBuffer: false, stencilBuffer: false, generateMipmaps: false, minFilter: T.LinearFilter, magFilter: T.LinearFilter }, o);
  const mapRT = new T.WebGLRenderTarget(MAP, MAP, small({ type: T.HalfFloatType })); // (eight bits would show as contour lines on the cloud tops)
  const quadCam = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1), quadGeo = new T.PlaneGeometry(2, 2);
  const quadScene = new T.Scene(), quad = new T.Mesh(quadGeo); quad.frustumCulled = false; quadScene.add(quad);
  const VS = 'varying vec2 vUv; void main(){ vUv=uv; gl_Position=vec4(position.xy,0.,1.); }';
  const pass = (mat, to) => { const old = renderer.getRenderTarget(), ac = renderer.autoClear; renderer.autoClear = true; quad.material = mat; renderer.setRenderTarget(to); renderer.render(quadScene, quadCam); renderer.setRenderTarget(old); renderer.autoClear = ac; };
  const towers = Array.from({ length: NT }, () => new T.Vector4(1e7, 1e7, 1, 0));
  const mapMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, vertexShader: VS, uniforms: { uMid: { value: new T.Vector2() }, uTowers: { value: towers }, uThin: THIN },
    fragmentShader: GLSL_NOISE + `uniform float uThin; uniform vec2 uMid; uniform vec4 uTowers[${NT}]; varying vec2 vUv;
    void main(){ vec2 p=uMid+(vUv-.5)*${SPAN.toFixed(1)}; float c=cover(p)*mix(uThin,1.,smoothstep(1800.,5200.,distance(p,uMid))), b=2., h=0.; float lobe=1.+(fbm(p/210.+5.)-.47)*1.15;
      for(int i=0;i<${NT};i++){ float d=distance(p,uTowers[i].xy)/uTowers[i].z*lobe; if(d<b){ b=d; h=uTowers[i].w; } }
      float r=length(p); float s=smoothstep(.56,.74,fbm(p/520.+41.3))*smoothstep(560.,900.,r);
      gl_FragColor=vec4(c,b*.5,h/2600.,s); }` });
  const MAPU = { uMap: { value: mapRT.texture }, uMid: { value: mapMat.uniforms.uMid.value } };
  let mapAt = '';
  function weather() {
    const s = SPAN / MAP * 32, x = Math.round(camera.position.x / s) * s, z = Math.round(camera.position.z / s) * s, key = x + ',' + z + ',' + THIN.value; if (key === mapAt && !Watch.redraw) return; mapAt = key;
    mapMat.uniforms.uMid.value.set(x, z);
    // the same towers the game keeps (same seed), a little further out
    const C = g.noise.TCELL, ci = Math.floor(x / C), cj = Math.floor(z / C); const found = [];
    for (let a = -8; a <= 8; a++) for (let b = -8; b <= 8; b++) { const r = rng(ci + a, cj + b, 999); if (r() > 0.42) continue; const tx = (ci + a + 0.2 + r() * 0.6) * C, tz = (cj + b + 0.2 + r() * 0.6) * C; if (Math.hypot(tx, tz) < 1500) continue; const H = 500 + r() * 1700, rad = 220 + r() * 160; found.push([Math.hypot(tx - x, tz - z), tx, tz, rad * (1.0 + 0.95 * (H - 500) / 1700), H]); }
    found.sort((p, q) => p[0] - q[0]); for (let i = 0; i < NT; i++) found[i] ? towers[i].set(found[i][1], found[i][2], found[i][3], found[i][4]) : towers[i].set(1e7, 1e7, 1, 0);
    pass(mapMat, mapRT);
  }

  // ------------------------------------------------------------------ what stands in the way: depth
  const depthMat = new T.MeshDepthMaterial({ depthPacking: T.RGBADepthPacking, side: T.DoubleSide, blending: T.NoBlending });
  let depthRT = null, cloudRT = null, shaftRT = null;
  look.solid = o => o.traverse(m => { if (m.isMesh) m.layers.enable(1); });
  const white = new T.Color(1, 1, 1), oldClear = new T.Color();
  function depthPass() {
    const old = renderer.getRenderTarget(), a = renderer.getClearAlpha(), bg = scene.background, sm = renderer.shadowMap.autoUpdate; renderer.getClearColor(oldClear);
    renderer.setClearColor(white, 1); scene.overrideMaterial = depthMat; camera.layers.set(1); renderer.shadowMap.autoUpdate = false;
    renderer.setRenderTarget(depthRT); renderer.clear(); renderer.render(scene, camera);
    camera.layers.set(0); scene.overrideMaterial = null; renderer.shadowMap.autoUpdate = sm; renderer.setClearColor(oldClear, a); renderer.setRenderTarget(old); scene.background = bg;
  }
  const DEPTH = `#include <packing>
  uniform sampler2D uDepth; uniform float uNear,uFarZ; float zAt(vec2 uv){ float d=unpackRGBAToDepth(texture2D(uDepth,uv)); return d>.99999?1e6:-perspectiveDepthToViewZ(d,uNear,uFarZ); }`;

  // -------------------------------------------------------------------------------- the clouds
  const cloudU = { ...U, ...MAPU, uVol: VOL, uDepth: { value: null }, uNear: { value: 0.5 }, uFarZ: { value: 120000 }, uCam: { value: new T.Vector3() }, uInv: { value: new T.Matrix4() }, uFwd: { value: new T.Vector3() },
    uSize: { value: new T.Vector2() }, uZen: { value: new T.Color() }, uHaze: { value: new T.Color() }, uBright: { value: 1 }, uHazeK: { value: 1 } };
  const STEPS = 88;
  const cloudMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, uniforms: cloudU, vertexShader: VS,
    fragmentShader: DEPTH + GLSL_VOL + GLSL_FOG + GLSL_GLORY.replace('uniform vec3 uDragon', 'uniform vec3 uSun; uniform vec3 uDragon') + `
    uniform sampler2D uMap; uniform vec2 uMid,uSize; uniform vec3 uCam,uFwd,uSunCol,uCloudLit,uCloudShade,uCloudUnder,uZen,uHaze; uniform mat4 uInv; uniform float uR,uTime,uBright,uHazeK; varying vec2 vUv;
    vec4 wx; float hgt;
    float prof(float t,float h){ float a=1.05-t*.42-.35*t*t+.13*sin(t*9.+h*40.); if(h>.7) a=mix(a,.62+(t-.76)*4.6,smoothstep(.78,.9,t)); return a; }
    float shape(vec3 p){ // how much cloud there could be here, before the noise eats into it
      vec2 d=p.xz-uCam.xz; float y=p.y+dot(d,d)/(2.*uR); hgt=y;
      vec2 lean=vec2(sin(y*.0041+p.x*.0011),cos(y*.0036+p.z*.0013))*smoothstep(480.,900.,y)*85.; wx=texture2D(uMap,(p.xz+lean-uMid)/${SPAN.toFixed(1)}+.5);
      float top=mix(368.,505.,wx.r); if(y<640.&&y>250.) top+=(vol(vec3(p.x+uTime*1.2,240.,p.z)/1750.).x-.45)*190.*smoothstep(.3,.8,wx.r); float h=(y-292.)/max(top-292.,40.);
      float s=smoothstep(.1,.62,wx.r)*smoothstep(0.,.16,h)*(1.-smoothstep(.5,1.,h))*1.12;
      float H=wx.b*2600., t=(y-330.)/max(H,1.), rr=wx.g*2.;
      if(rr<1.9&&t>0.&&t<1.06){ float q=1.-rr/prof(t,wx.b); s=max(s,smoothstep(0.,.62,q)*smoothstep(0.,.05,t)*(1.-smoothstep(.93,1.06,t))*1.18); }
      float m=(y-150.)/95.; if(m>0.&&m<1.) s=max(s,wx.a*smoothstep(0.,.14,m)*(1.-smoothstep(.35,1.,m))*1.0);
      return s; }
    float cloud(vec3 p,float s,float fine){ if(s<=.02) return 0.;
      vec3 q=p+vec3(uTime*1.2,uTime*-.5,uTime*.4); vec2 a=vol(q/760.); float d=s*(.72+.5*vol(q/2300.+.21).x)-(1.-a.x)*.92; if(d<=0.) return 0.;
      if(fine>.02){ vec2 b=vol(q/171.+.37); float e=(1.-b.y)*.42; if(fine>.5) e+=(1.-vol(q/47.).y)*.17*fine; d-=e*fine*(1.-smoothstep(.0,.75,d)); }
      return clamp(d*2.6,0.,1.); }
    float ign(vec2 p){ return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715)))); }
    vec2 roots(float a,float b,float c){ float k=b*b-4.*a*c; if(k<0.) return vec2(1.,-1.); k=sqrt(k); if(a<1e-9){ float t=-c/(abs(b)<1e-6?1e-6:b); return b<0.?vec2(t,1e9):vec2(-1e9,t);} return vec2(-b-k,-b+k)/(2.*a); }
    void main(){
      vec4 f=uInv*vec4(vUv*2.-1.,1.,1.); vec3 rd=normalize(f.xyz/f.w-uCam); float z=zAt(vUv); float tmax=min(z/max(dot(rd,uFwd),.05),11500.);
      float a=dot(rd.xz,rd.xz)/(2.*uR), ylo=150., yhi=2560.; float t0=0., t1=tmax;
      vec2 hi=roots(a,rd.y,uCam.y-yhi); if(uCam.y>yhi){ if(hi.x>hi.y||hi.y<0.){ gl_FragColor=vec4(0.,0.,0.,1.); return; } t0=max(hi.x,0.); if(hi.x<0.) { gl_FragColor=vec4(0.,0.,0.,1.); return; } } t1=min(t1,hi.y>0.?hi.y:t1);
      vec2 lo=roots(a,rd.y,uCam.y-ylo); if(uCam.y<ylo){ t0=max(t0,lo.y); } else if(lo.x<lo.y&&lo.x>0.) t1=min(t1,lo.x);
      float Tr=1., t=t0; vec3 C=vec3(0.);
      if(t1>t0){
        float mu=dot(rd,uSun); float ph=mix(.62,1.,.5+.5*mu)+pow(max(mu,0.),7.)*.9+pow(max(mu,0.),60.)*2.2;
        float j=ign(gl_FragCoord.xy); t+=max(9.,t*.02)*j; float sunk=clamp(uSun.y*3.,.25,1.);
        for(int i=0;i<${STEPS};i++){
          if(t>t1||Tr<.025) break;
          vec3 p=uCam+rd*t; float ds=max(11.,t*.021); float s=shape(p); float fine=1.-smoothstep(500.,3800.,t)*.75;
          float d=cloud(p,s,fine);
          if(d>.004){
            // light: four looks toward the sun, further apart each time
            float o=0.; vec3 lp=p; float ls=16.; for(int k=0;k<4;k++){ lp+=uSun*ls; o+=cloud(lp,shape(lp),k<2?fine*.6:0.)*ls; ls*=2.1; }
            shape(p); float hh=clamp((hgt-292.)/210.,0.,1.);
            float beer=exp(-o*.030)*.80+exp(-o*.006)*.20, powder=1.-.45*exp(-d*7.);
            vec3 amb=mix(mix(uCloudUnder,uCloudShade,smoothstep(.0,.5,hh)),mix(uCloudShade,uZen,.18)*1.12,hh);
            vec3 L=uCloudLit*(.45+.55*uSunCol)*beer*powder*ph*1.30*uBright+amb*(.24+.27*hh)*(1.-.35*d);
            vec3 V=rd; if(uGlory>.01&&hgt<620.&&uCam.y>hgt){ L+=glory(p,V)*.9*(1.-smoothstep(1500.,3000.,t)); L*=1.-dragonShadow(p)*.55; }
            float fg=1.-exp(-t*uFogDensity*uHazeK*.95); L=mix(L,uHaze,clamp(fg,0.,.96));
            float al=1.-exp(-d*ds*.034); al*=1.-smoothstep(8600.,11300.,t);
            C+=Tr*al*L; Tr*=1.-al; ds*=mix(1.,.72,d);
          } else if(s<=.02){ // clear air: a longer stride, as far as is safe
            float up=hgt>520.?(hgt-520.)/max(-rd.y,.04)*.7:0.; float side=(wx.g*2.-1.5)*210.; ds=max(ds*1.5,min(up,side)); }
          t+=ds*(.72+.56*fract(j+float(i)*.618034)); // uneven strides, or every ray lands on the same shelf and the tops show contour lines
        }
      }
      gl_FragColor=vec4(C,Tr);
    }` });

  // ------------------------------------------------------------------------- shafts of sunlight
  const shaftMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, vertexShader: VS, uniforms: { uCloud: { value: null }, uDepth: { value: null }, uNear: { value: 0.5 }, uFarZ: { value: 120000 }, uSunPos: { value: new T.Vector2() }, uAspect: { value: 1 }, uOn: { value: 1 } },
    fragmentShader: DEPTH + `uniform sampler2D uCloud; uniform vec2 uSunPos; uniform float uAspect,uOn; varying vec2 vUv;
    void main(){ if(uOn<.01){ gl_FragColor=vec4(0.); return; } vec2 d=(uSunPos-vUv)/30.; float j=fract(52.98*fract(dot(gl_FragCoord.xy,vec2(.0671,.00584)))); vec2 q=vUv+d*j; float s=0., w=1., n=0.;
      for(int i=0;i<30;i++){ vec2 c=clamp(q,.001,.999); float m=texture2D(uCloud,c).a; m*=m; if(zAt(c)<3e4) m=0.; vec2 e=(c-uSunPos)*vec2(uAspect,1.); s+=m*w*exp(-dot(e,e)*7.); n+=w; w*=.965; q+=d; }
      vec2 e=(vUv-uSunPos)*vec2(uAspect,1.); gl_FragColor=vec4(vec3(s/n*uOn*exp(-dot(e,e)*1.1)),1.); }` });

  // ------------------------------------------------------------ laying it all over the picture
  const joinMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, vertexShader: VS, uniforms: { uScene: { value: null }, uCloud: { value: null }, uShaft: { value: null }, uDepth: { value: null }, uNear: { value: 0.5 }, uFarZ: { value: 120000 }, uPix: { value: new T.Vector2() }, uSunCol: U.uSunCol, uShaftK: { value: 0.5 } },
    fragmentShader: DEPTH + `uniform sampler2D uScene,uCloud,uShaft; uniform vec2 uPix; uniform vec3 uSunCol; uniform float uShaftK; varying vec2 vUv;
    void main(){ float z=zAt(vUv); vec4 c=vec4(0.); float w=0.; vec2 b=(floor(vUv/uPix)+.5)*uPix;
      for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++){ vec2 q=b+vec2(float(x),float(y))*uPix; vec2 o=(vUv-q)/uPix; float k=exp(-dot(o,o)*.85); float zz=zAt(q); k*=1./(1.+abs(log(zz/z))*220.); c+=texture2D(uCloud,q)*k; w+=k; }
      c/=max(w,1e-5); vec3 s=texture2D(uScene,vUv).rgb; s=(s.r+s.g+s.b<1e5)?clamp(s,0.,40.):vec3(0.); /* one broken or blinding pixel would bloom into a flash */ float h=texture2D(uShaft,vUv).r;
      gl_FragColor=vec4(s*c.a+c.rgb+uSunCol*h*uShaftK,1.); }` });
  const joinPass = { enabled: true, needsSwap: true, clear: false, renderToScreen: false, dispose() {}, setSize() {},
    render(r, write, read) { joinMat.uniforms.uScene.value = read.texture; pass(joinMat, this.renderToScreen ? null : write); } };
  // Finish: a soft vignette, a trace of grain and a warm-cool lean, after the tone curve.
  const lastMat = new T.ShaderMaterial({ depthTest: false, depthWrite: false, vertexShader: VS, uniforms: { uScene: { value: null }, uT: { value: 0 } },
    fragmentShader: `uniform sampler2D uScene; uniform float uT; varying vec2 vUv; void main(){ vec3 c=texture2D(uScene,vUv).rgb; vec2 q=vUv-.5; float v=1.-dot(q,q)*.62; float l=dot(c,vec3(.3,.59,.11));
      c=mix(vec3(l),c,1.16); c=mix(c,c*c*(3.-2.*c),.40); c*=mix(vec3(.965,.99,1.04),vec3(1.025,1.,.965),smoothstep(.1,.8,l)); c*=v; c+=(fract(sin(dot(gl_FragCoord.xy+uT,vec2(12.9898,78.233)))*43758.5)-.5)*.012; gl_FragColor=vec4(c,1.); }` });
  const lastPass = { enabled: true, needsSwap: true, clear: false, renderToScreen: false, dispose() {}, setSize() {}, render(r, write, read) { lastMat.uniforms.uScene.value = read.texture; pass(lastMat, this.renderToScreen ? null : write); } };

  // ------------------------------------------------------------------------ the sun's shadows
  const sun = g.sun; renderer.shadowMap.enabled = true; renderer.shadowMap.type = T.PCFSoftShadowMap; sun.castShadow = true; sun.shadow.mapSize.setScalar('redraw' in Watch ? 1024 : 4096); // (a stills rig sets redraw) sun.shadow.normalBias = 0.05; sun.shadow.bias = -0.0004;
  const sc = sun.shadow.camera; let shadowNear = null; look.shadowOn = 'auto';
  function shadows() { // close round the dragon out at sea; the whole isle when it is in the picture
    const F = g.F, wide = look.shadowOn === 'isle' || (look.shadowOn === 'auto' && Math.hypot(F.pos.x, F.pos.z) < 620 && F.pos.y < 260), half = wide ? 340 : 26;
    if (wide) { sun.target.position.set(0, 20, 0); sun.position.copy(U.uSun.value).multiplyScalar(900).add(sun.target.position); } else { sun.target.position.copy(F.pos); sun.position.copy(F.pos).addScaledVector(U.uSun.value, 100); }
    if (shadowNear !== half) { shadowNear = half; sc.left = sc.bottom = -half; sc.right = sc.top = half; sc.near = 1; sc.far = wide ? 1900 : 200; sc.updateProjectionMatrix(); sun.shadow.normalBias = wide ? 0.35 : 0.04; }
    sun.updateMatrixWorld(); sun.target.updateMatrixWorld();
  }

  // -------------------------------------------------------------------------------------- sizes
  let sizeKey = '', beat = 0;
  function sizes() {
    const w = Math.max(2, renderer.domElement.width), h = Math.max(2, renderer.domElement.height), key = w + 'x' + h + 'x' + look.cloudScale; if (key === sizeKey) return; sizeKey = key;
    for (const t of [depthRT, cloudRT, shaftRT]) if (t) t.dispose();
    const cw = Math.max(2, Math.round(w * look.cloudScale)), ch = Math.max(2, Math.round(h * look.cloudScale)), half = T.HalfFloatType;
    depthRT = new T.WebGLRenderTarget(w, h, { minFilter: T.NearestFilter, magFilter: T.NearestFilter, generateMipmaps: false });
    cloudRT = new T.WebGLRenderTarget(cw, ch, small({ type: half })); shaftRT = new T.WebGLRenderTarget(cw >> 1, ch >> 1, small({}));
    for (const m of [cloudMat, shaftMat, joinMat]) m.uniforms.uDepth.value = depthRT.texture;
    shaftMat.uniforms.uCloud.value = joinMat.uniforms.uCloud.value = cloudRT.texture; joinMat.uniforms.uShaft.value = shaftRT.texture; joinMat.uniforms.uPix.value.set(1 / cw, 1 / ch);
  }
  look.resize = () => { sizeKey = ''; };
  const comp = g.composer;
  if (gl2) { comp.renderTarget1.samples = 4; comp.renderTarget2.samples = 4; }
  comp.insertPass(joinPass, 1); comp.addPass(lastPass);
  g.bloom.strength = 0.3; g.bloom.radius = 0.7; g.bloom.threshold = 0.95;
  g.puffs.visible = false; g.puffs.geometry.setDrawRange(0, 0);

  // ------------------------------------------------------------------------ the far cloud sheet
  const dm = g.deck.material;
  dm.fragmentShader = dm.fragmentShader.replace('smoothstep(2300.,3000.,length(vW.xz-cameraPosition.xz))', 'smoothstep(7600.,11000.,length(vW.xz-cameraPosition.xz))')
    .replace('float dn=fbm(p/180.);', 'float far=exp(-dist/9000.); float dn=mix(.47,fbm(p/420.),far);').replace('fbm((p+vec2(25.,0.))/180.)-dn', '(fbm((p+vec2(40.,0.))/420.)-dn)*far').replace('fbm((p+vec2(0.,25.))/180.)-dn', '(fbm((p+vec2(0.,40.))/420.)-dn)*far')
    .replace('vec2 p=vW.xz+vec2(uTime*1.5,0.);', 'vec2 p=vW.xz;');
  dm.needsUpdate = true;

  // --------------------------------------------------------------------------------------- sky
  const sm = g.sky.material;
  sm.uniforms.uSkyTime = { value: 0 };
  sm.fragmentShader = sm.fragmentShader
    .replace('float sv=clamp(', `
    { float up=max(d.y,0.); float ci=0.; if(d.y>.015){ vec2 c=d.xz/(d.y+.16)*vec2(1.5,.62)+vec2(uTime*.0016,0.); c+=vec2(fbm(c*1.7),fbm(c*1.7+9.))*.75; float n=fbm(c*vec2(1.1,3.4)+3.), m=fbm(c*.55+20.); ci=smoothstep(.42,.86,n)*smoothstep(.36,.66,m)*smoothstep(.015,.22,d.y); }
      ci*=(1.-tt)*.75; vec3 cc=mix(uHor0*1.05,vec3(1.)*uSunCol*1.05+uGlow*.25,.45+.5*pow(sd,3.)); col=mix(col,cc,ci*.72); }
    float sv=clamp(`)
    .replace('col+=vec3(.55,.5,.7)*band(d)*.12*sv*(.6+.4*fbm(vec2(atan(d.z,d.x)*8.,d.y*20.)));', `
    { float bd=band(d); vec3 q=d*4.; float n1=fbm(q.xy*1.3+q.z), n2=fbm(q.yz*2.4+7.+n1), n3=fbm(q.zx*5.1+n2*2.); float dust=smoothstep(.35,.75,n3);
      col+=(vec3(.32,.36,.85)*n1+vec3(.95,.38,.62)*n2*n2*1.3+vec3(.95,.8,.62)*pow(bd,1.6)*(.25+.75*n2)*.45)*bd*sv*.42*(1.-dust*.75);
      col+=vec3(.1,.3,.45)*pow(max(n2-.35,0.),1.5)*sv*.5; }`)
    .replace('col=mix(col,vec3(.86,.82,.78)*(.15+l)*1.2,moonVis', `float bn=q.y*.94-q.x*.34; vec3 mc=mix(vec3(.93,.84,.72),vec3(.62,.5,.5),.5+.5*sin(bn*230.+fbm(q*90.)*5.)); mc=mix(mc,vec3(.95,.9,.86),smoothstep(.4,.8,fbm(vec2(bn*60.,q.x*14.)))*.6); col=mix(col,mc*(.04+l*1.15)*1.25,moonVis`)
    .replace('float ring=smoothstep(.074,.07,rr)*smoothstep(.058,.062,rr)', 'float ring=smoothstep(.098,.095,rr)*smoothstep(.056,.059,rr)*(.35+.65*smoothstep(.2,.6,vnoise(vec2(rr*330.,1.))))*(1.-.85*smoothstep(.0016,.0006,abs(rr-.0805)))');
  skyU.uMoon.value.set(-0.62, 0.30, 0.72).normalize();
  sm.needsUpdate = true;

  // --------------------------------------------------------------------------------------- sea
  const sea = g.sea.material; Object.assign(sea.uniforms, { uZenS: { value: cloudU.uZen.value }, uHorS: { value: new T.Color() }, uGlowS: skyU.uGlow, uUnderK: { value: 0 }, uDragon: U.uDragon, uThin: THIN });
  const WAVES = [[1, .3, .034, .72, .62], [-.4, 1, .058, .95, .40], [.7, -.6, .093, 1.25, .25], [-.9, -.2, .17, 1.7, .14], [.2, .95, .29, 2.3, .078], [.95, .55, .47, 2.9, .046], [-.65, .75, .83, 3.8, .024]].map(([x, z, f, s, a]) => { const l = Math.hypot(x, z); return { d: `vec2(${(x / l).toFixed(4)},${(z / l).toFixed(4)})`, f: f.toFixed(3), s: s.toFixed(2), a: a.toFixed(3) }; });
  const GLSL_SWELL = `vec2 warp(vec2 p){ return p+vec2(vnoise(p*.011+uTime*.02),vnoise(p*.011+31.-uTime*.02))*26.; }`;
  sea.vertexShader = GLSL_NOISE + GLSL_CURVE + 'uniform float uTime; varying vec3 vW;' + GLSL_SWELL + `void main(){ vec3 w=(modelMatrix*vec4(position,1.)).xyz; vec2 p=warp(w.xz); float fd=exp(-distance(w.xz,cameraPosition.xz)/420.);
    ${WAVES.slice(0, 5).map(w => `w.y+=sin(dot(p,${w.d})*${w.f}+uTime*${w.s})*${w.a}*fd;`).join('')} w=curve(w); vW=w; gl_Position=projectionMatrix*viewMatrix*vec4(w,1.); }`;
  sea.fragmentShader = GLSL_NOISE + GLSL_FOG + `
  uniform vec3 uSun,uSunCol,uDeep,uSkyRefl,uZenS,uHorS,uGlowS,uDragon; uniform float uTime,uOvercast,uUnderK,uThin; varying vec3 vW;` + GLSL_SWELL + `
  float isle(vec2 p){ float r=length(p)/300.; if(r>1.3) return -20.; float b=max(0.,1.-r*r); return 78.*pow(b,1.25)+(vnoise(p/40.)-.5)*14.*b-6.-14.*max(r-1.,0.); }
  void main(){
    vec2 p0=vW.xz, p=warp(p0); float dist=distance(cameraPosition,vW); vec3 V=normalize(cameraPosition-vW); float graze=max(V.y,.02);
    vec2 g=vec2(0.); float H=0.,k; ${WAVES.map(w => `k=exp(-dist*${w.f}*.011/sqrt(graze)); { float ph=dot(p,${w.d})*${w.f}+uTime*${w.s}; g+=${w.d}*cos(ph)*${w.a}*${w.f}*k*1.35; H+=sin(ph)*${w.a}*k; }`).join('\n    ')}
    // wind ripples: small broken noise, fading out before it can shimmer
    float r1=exp(-dist/150.), r2=exp(-dist/900.); vec2 q=p0*.62+vec2(uTime*.5,uTime*.36), qq=p0*.115-vec2(uTime*.22,uTime*-.16);
    float a0=vnoise(q); g+=vec2(vnoise(q+vec2(.35,0.))-a0,vnoise(q+vec2(0.,.35))-a0)*.55*r1; { float r0=exp(-dist/55.); vec2 q0=p0*1.9-vec2(uTime*.9,uTime*-.7); float c0=vnoise(q0)+.5*vnoise(q0*2.3+7.); g+=vec2(vnoise(q0+vec2(.3,0.))+.5*vnoise(q0*2.3+vec2(7.69,7.))-c0,vnoise(q0+vec2(0.,.3))+.5*vnoise(q0*2.3+vec2(7.,7.69))-c0)*.42*r0; } float b0=fbm(qq); g+=vec2(fbm(qq+vec2(.3,0.))-b0,fbm(qq+vec2(0.,.3))-b0)*.62*r2;
    // cat's-paws: slow patches of ruffled and smooth water you can see from high up
    float gust=fbm(p0/310.+uTime*.006); 
    vec3 n=normalize(vec3(-g.x,1.,-g.y));
    float fres=.02+.98*pow(1.-max(dot(n,V),0.),5.); fres*=mix(.55,1.,exp(-dist/2600.));
    vec2 sp=p0+uSun.xz/max(uSun.y,.08)*385.; float lit=1.-smoothstep(.25,.6,cover(sp)*uThin)*.88;
    float shore=isle(p0), sh=smoothstep(470.,285.,length(p0)+vnoise(p0/55.)*60.);
    vec3 deep=uDeep*mix(uOvercast,1.,lit)*(.55+.45*max(uSun.y,.25)); deep*=.82+.4*gust;
    vec3 teal=mix(uDeep*1.7,vec3(.055,.40,.40),.62)*mix(uOvercast,1.,lit)*(.4+.6*smoothstep(-.02,.5,uSun.y)+.25*uSun.y);
    deep=mix(deep,teal,sh*.72);
    // light through the crests
    deep+=teal*max(H,0.)*.34*(.4+.6*pow(max(dot(-V.xz,normalize(uSun.xz)),0.),2.))*exp(-dist/500.);
    vec3 r=reflect(-V,n); r.y=abs(r.y); vec3 skyc=mix(uHorS,uZenS,pow(clamp(r.y,0.,1.),.5)); float rs=max(dot(r,uSun),0.); skyc+=uGlowS*pow(rs,6.)*.35; skyc=mix(skyc,uSkyRefl,uUnderK);
    vec3 col=mix(deep,skyc*mix(.55,1.,lit),fres);
    float tight=mix(900.,140.,smoothstep(50.,2600.,dist)); float glit=pow(rs,tight)*mix(22.,5.,smoothstep(50.,2600.,dist))+pow(rs,46.)*.3; col+=uSunCol*glit*lit*(.55+.9*gust);
    // foam: broken crests, and the wash round the isle
    float fn=fbm(p0*.45+vec2(uTime*.16,0.)), ff=vnoise(p0*2.3-uTime*.3);
    float cap=smoothstep(.72,1.18,H+gust*.55)*smoothstep(.46,.66,fn)*(.4+.6*ff)*exp(-dist/1500.)*.62;
    float wash=0.; if(shore>-19.){ float w=vnoise(p0/17.)*2.6; float band=.5+.5*sin((shore+w)*1.5-uTime*.75); wash=smoothstep(-6.6,-1.,shore)*(.35+.65*band)*smoothstep(.34,.62,fn+.12*band)+smoothstep(-1.6,.2,shore)*.7; }
    float foam=clamp(cap+wash,0.,1.); vec3 fc=(uSunCol*max(uSun.y+.25,.3)*.55*lit+uSkyRefl*.55); col=mix(col,fc,foam*.86);
    // the dragon's own shadow, small and soft when it is low
    { float hh=max(uDragon.y,0.); vec2 c=uDragon.xz-uSun.xz/max(uSun.y,.18)*hh; vec2 e=(p0-c); float s=(1.-smoothstep(3.,8.+hh*.25,length(e)))*(1.-smoothstep(20.,140.,hh)); col*=1.-s*.5*lit; }
    gl_FragColor=vec4(fogIt(col,dist),1.);
    #include <tonemapping_fragment>
    #include <colorspace_fragment>
  }`;
  sea.needsUpdate = true;
  const PG = (rMax, rings, segs, r0) => { const pos = [0, 0, 0], idx = []; for (let i = 0; i < rings; i++) { const r = r0 * Math.pow(rMax / r0, Math.pow(i / (rings - 1), 0.86)); for (let j = 0; j < segs; j++) { const a = j / segs * Math.PI * 2; pos.push(Math.cos(a) * r, 0, Math.sin(a) * r); } }
    for (let j = 0; j < segs; j++) idx.push(0, 1 + (j + 1) % segs, 1 + j); for (let i = 0; i < rings - 1; i++) for (let j = 0; j < segs; j++) { const a = 1 + i * segs + j, b = 1 + i * segs + (j + 1) % segs; idx.push(a, b, a + segs, b, b + segs, a + segs); }
    const G = new T.BufferGeometry(); G.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); G.setIndex(idx); return G; };
  g.sea.geometry.dispose(); g.sea.geometry = PG(W.seaR, 170, 180, 2);

  // ---------------------------------------------------------------- ribbons: vapour, foam wakes
  class Ribbon {
    constructor(n, width, grow, flat, order) { this.n = n; this.w = width; this.grow = grow; this.flat = flat; this.pts = []; this.k = 0; this.gap = 0;
      const G = this.g = new T.BufferGeometry(); G.setAttribute('position', new T.BufferAttribute(new Float32Array(n * 6), 3).setUsage(T.DynamicDrawUsage)); G.setAttribute('a', new T.BufferAttribute(new Float32Array(n * 4), 2).setUsage(T.DynamicDrawUsage));
      const ix = []; for (let i = 0; i < n - 1; i++) { const a = i * 2; ix.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } G.setIndex(ix);
      this.m = new T.ShaderMaterial({ transparent: true, depthWrite: false, side: T.DoubleSide, uniforms: { uCol: { value: new T.Color(1, 1, 1) }, uTime: U.uTime, uFoam: { value: flat ? 1 : 0 } },
        vertexShader: 'attribute vec2 a; varying vec2 vA; varying vec3 vP; void main(){ vA=a; vP=position; gl_Position=projectionMatrix*viewMatrix*vec4(position,1.); }',
        fragmentShader: GLSL_NOISE + 'uniform vec3 uCol; uniform float uTime,uFoam; varying vec2 vA; varying vec3 vP; void main(){ float e=1.-abs(vA.x); e=e*e*(3.-2.*e); float n=fbm(vP.xz*mix(.25,.85,uFoam)+uTime*.1); float a=vA.y*e*mix(.55+.45*n,smoothstep(.3,.62,n+vA.y*.22),uFoam); gl_FragColor=vec4(uCol,a);\n#include <tonemapping_fragment>\n#include <colorspace_fragment>\n}' });
      this.mesh = new T.Mesh(G, this.m); this.mesh.frustumCulled = false; this.mesh.renderOrder = order; scene.add(this.mesh); }
    clear() { this.pts.length = 0; this.k = 0; }
    step(p, strength, dt, col, space) {
      const last = this.pts[0]; this.m.uniforms.uCol.value.copy(col);
      if (!last || last.p.distanceTo(p) > space) { if (this.pts.length >= this.n) { const o = this.pts.pop(); o.p.copy(p); o.a = strength; o.t = 0; this.pts.unshift(o); } else this.pts.unshift({ p: p.clone(), a: strength, t: 0 }); }
      const P = this.g.attributes.position.array, A = this.g.attributes.a.array, L = this.pts.length;
      for (let i = 0; i < this.n; i++) { const q = this.pts[Math.min(i, L - 1)], r = this.pts[Math.min(i + 1, L - 1)], o = this.pts[Math.max(0, Math.min(i - 1, L - 1))];
        if (i < L) q.t += dt; _a.subVectors(o.p, r.p); if (this.flat) _b.set(-_a.z, 0, _a.x); else { _c.subVectors(q.p, camera.position); _b.crossVectors(_a, _c); } _b.normalize().multiplyScalar(this.w + this.grow * q.t);
        P[i * 6] = q.p.x + _b.x; P[i * 6 + 1] = q.p.y + _b.y; P[i * 6 + 2] = q.p.z + _b.z; P[i * 6 + 3] = q.p.x - _b.x; P[i * 6 + 4] = q.p.y - _b.y; P[i * 6 + 5] = q.p.z - _b.z;
        const f = i >= L ? 0 : q.a * Math.pow(1 - i / this.n, 1.4) * (i === 0 ? 0 : 1); A[i * 4] = 1; A[i * 4 + 1] = f; A[i * 4 + 2] = -1; A[i * 4 + 3] = f; }
      this.g.attributes.position.needsUpdate = this.g.attributes.a.needsUpdate = true; }
  }
  const _a = new T.Vector3(), _b = new T.Vector3(), _c = new T.Vector3(), tipAt = [new T.Vector3(), new T.Vector3()], mid = new T.Vector3();
  look.Ribbon = Ribbon;
  for (const o of scene.children) if (o.isLine) o.visible = false;
  const vapour = [0, 1].map(() => new Ribbon(110, 0.10, 0.16, false, 4)), wake = [0, 1, 2].map(i => new Ribbon(90, i < 2 ? 0.25 : 0.9, i < 2 ? 0.42 : 0.7, true, 1));

  // ------------------------------------------------------------------------------------- spray
  g.spray.visible = false;
  const NS = 2600, sPos = new Float32Array(NS * 3), sVel = new Float32Array(NS * 3), sA = new Float32Array(NS * 2); let sNext = 0;
  const sGeo = new T.BufferGeometry(); sGeo.setAttribute('position', new T.BufferAttribute(sPos, 3).setUsage(T.DynamicDrawUsage)); sGeo.setAttribute('a', new T.BufferAttribute(sA, 2).setUsage(T.DynamicDrawUsage));
  const sMat = new T.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uCol: { value: new T.Color() }, uH: { value: 540 } },
    vertexShader: 'attribute vec2 a; uniform float uH; varying float vA; varying float vN; void main(){ vA=a.x; vN=fract(a.y*37.7)*50.; vec4 m=viewMatrix*vec4(position,1.); gl_Position=projectionMatrix*m; gl_PointSize=min(a.y*uH*projectionMatrix[1][1]/max(-m.z,.1),160.); if(a.x<=0.) gl_Position=vec4(0.,0.,9.,1.); }',
    fragmentShader: GLSL_NOISE + 'uniform vec3 uCol; varying float vA; varying float vN; void main(){ vec2 q=gl_PointCoord*2.-1.; float r=dot(q,q); if(r>1.) discard; float n=vnoise(gl_PointCoord*7.+vN)*.6+vnoise(gl_PointCoord*17.+vN*3.)*.4; float e=(1.-r)*smoothstep(.28,.72,n+.34*(1.-r)); gl_FragColor=vec4(uCol,e*min(vA,1.)*.8);\n#include <tonemapping_fragment>\n#include <colorspace_fragment>\n}' });
  const drops = new T.Points(sGeo, sMat); drops.frustumCulled = false; drops.renderOrder = 4; scene.add(drops);
  look.splash = (x, y, z, vx, vy, vz, size, life) => { const i = sNext++ % NS; sPos[i * 3] = x; sPos[i * 3 + 1] = y; sPos[i * 3 + 2] = z; sVel[i * 3] = vx; sVel[i * 3 + 1] = vy; sVel[i * 3 + 2] = vz; sA[i * 2] = life; sA[i * 2 + 1] = size; };
  const rr = () => Math.random() - 0.5;

  // ---------------------------------------------------------------------------- every frame
  const black = new T.Color(), hor = new T.Color(), foam = new T.Color(), sunP = new T.Vector3();
  look.clear = () => { for (const r of vapour.concat(wake)) r.clear(); sA.fill(0); };
  const fwd = new T.Vector3();
  look.step = (dt, time) => {
    const F = g.F, alt = Math.max(0, camera.position.y), B = W.cloudBase, tt = Math.pow(Math.min(1, alt / W.space), 0.8), ts = tt * tt * (3 - 2 * tt);
    // the march draws the grey itself, so the game's flat grey fog steps back
    const dens = 0.000045 * Math.exp(-alt / 1400); U.uFogDensity.value = dens * (1 + look.extraFog); scene.fog.density = dens;
    hor.copy(skyU.uHor0.value).lerp(skyU.uHor1.value, ts); cloudU.uZen.value.copy(skyU.uZen0.value).lerp(skyU.uZen1.value, ts);
    if (alt < B) hor.lerp(g.L.grey, 0.12); U.uFogColor.value.copy(hor); scene.fog.color.copy(hor);
    cloudU.uHaze.value.copy(hor).lerp(U.uCloudLit.value, 0.12 * ts); cloudU.uHazeK.value = 1 + ts * 0.6;
    sea.uniforms.uHorS.value.copy(hor); const cov = g.cover(camera.position.x, camera.position.z); sea.uniforms.uUnderK.value = alt < B ? 0.15 + 0.45 * cov : 0.1; 
    // where the wing tips are, and how hard they work the air and the water
    fwd.set(Math.sin(F.yaw) * Math.cos(F.pitch), Math.sin(F.pitch), Math.cos(F.yaw) * Math.cos(F.pitch));
    g.D.tips.forEach((tip, i) => tip.getWorldPosition(tipAt[i]));
    const wet = g.isleH(F.pos.x, F.pos.z) < -1, col = foam.copy(U.uCloudLit.value).multiplyScalar(0.55 + 0.4 * g.sunVis).lerp(hor, 0.25);
    const vap = Math.max(g.noise.smooth(46, 72, F.v) * 0.42, F.fold * g.noise.smooth(36, 60, F.v) * 0.5, g.noise.smooth(0.05, 0.4, g.inCloud) * 0.5, Math.abs(F.bank) * 0.3 * g.noise.smooth(30, 45, F.v));
    for (let i = 0; i < 2; i++) { vapour[i].step(tipAt[i], vap, dt, col, 1.1);
      const low = tipAt[i].y; const hit = wet && !Watch.perched && low < 1.6 ? 1 : 0; mid.set(tipAt[i].x, 0.32, tipAt[i].z); wake[i].step(mid, hit * 0.9, dt, col, 1);
      if (hit) for (let n = 0; n < 9; n++) look.splash(tipAt[i].x + rr() * .8, .3 + Math.random() * .3, tipAt[i].z + rr() * .8, rr() * 3 + fwd.x * F.v * .32, 3 + Math.random() * 6, rr() * 3 + fwd.z * F.v * .32, .16 + Math.random() * .4, .5 + Math.random() * .5); }
    const belly = wet && !Watch.perched ? 1 - g.noise.smooth(3, 8, F.pos.y) : 0; mid.set(F.pos.x, 0.3, F.pos.z); wake[2].step(mid, belly * 0.75, dt, col, 1.2);
    if (belly > 0) for (let n = 0; n < 14 * belly; n++) look.splash(F.pos.x + rr() * 5, .4, F.pos.z + rr() * 5, rr() * 7 + fwd.x * F.v * .35, 1.5 + Math.random() * 5 * belly, rr() * 7 + fwd.z * F.v * .35, .18 + Math.random() * .7, .35 + Math.random() * .5);
    for (let i = 0; i < NS; i++) { if (sA[i * 2] <= 0) continue; sA[i * 2] -= dt * .75; sVel[i * 3 + 1] -= 9.8 * dt; sPos[i * 3] += sVel[i * 3] * dt; sPos[i * 3 + 1] += sVel[i * 3 + 1] * dt; sPos[i * 3 + 2] += sVel[i * 3 + 2] * dt; sVel[i * 3] *= 1 - dt * .9; sVel[i * 3 + 2] *= 1 - dt * .9; sA[i * 2 + 1] += dt * .9; if (sPos[i * 3 + 1] < 0) sA[i * 2] = 0; }
    sGeo.attributes.position.needsUpdate = sGeo.attributes.a.needsUpdate = true; sMat.uniforms.uCol.value.copy(col).multiplyScalar(1.1); sMat.uniforms.uH.value = renderer.domElement.height * 0.5;
    shadows(); if (look.extra) look.extra(dt, time);
    // ready the clouds and the shafts for this frame's picture
    sizes(); weather(); camera.updateMatrixWorld(); camera.updateProjectionMatrix();
    cloudU.uBright.value = g.L.sunElev > 20 ? 0.80 : 1.02; cloudU.uCam.value.copy(camera.position); cloudU.uInv.value.multiplyMatrices(camera.matrixWorld, camera.projectionMatrixInverse); camera.getWorldDirection(cloudU.uFwd.value);
    for (const m of [cloudMat, shaftMat, joinMat]) { m.uniforms.uNear.value = camera.near; m.uniforms.uFarZ.value = camera.far; }
    sunP.copy(camera.position).addScaledVector(U.uSun.value, 9000).project(camera); const facing = cloudU.uFwd.value.dot(U.uSun.value);
    shaftMat.uniforms.uSunPos.value.set(sunP.x * .5 + .5, sunP.y * .5 + .5); shaftMat.uniforms.uAspect.value = camera.aspect; shaftMat.uniforms.uOn.value = g.noise.smooth(0.25, 0.7, facing) * look.shafts * (1 - ts * 0.75);
    joinMat.uniforms.uShaftK.value = 0.27; lastMat.uniforms.uT.value = (time * 60) % 997;
    if (look.skip) return;
    depthPass(); pass(cloudMat, cloudRT); pass(shaftMat, shaftRT);
    renderer.shadowMap.autoUpdate = false; renderer.shadowMap.needsUpdate = shadowNear < 100 || ++beat % 2 === 0 || !!Watch.redraw; // the whole isle's shadows every other frame
  };
  return look;
}
