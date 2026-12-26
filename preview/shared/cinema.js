// A film look for any three.js world: glow, shafts of light, colour grade, speed blur, grain.
//   import { makeCinema } from '../shared/cinema.js';
//   const film = makeCinema(THREE, renderer);          // THREE is the world's own copy (r152 or newer)
//   film.look.exposure = 1.2;                           // change any of these at any time
//   film.sun.copy(directionToTheSun);                   // for the shafts of light
//   film.render(scene, camera, dt);                     // instead of renderer.render(scene, camera)
//   film.resize();                                      // after renderer.setSize
// The scene is drawn into a high range picture first, so anything brighter than white glows.
// If a machine can't keep up, the picture drops its sharpness a step at a time (film.scale).
export function makeCinema(THREE, renderer, opts = {}) {
  const look = {
    exposure: 1.0, contrast: 1.06, saturation: 1.05, warmth: 0,
    shadows: new THREE.Color(0.0, 0.0, 0.0),     // added to the darks
    lights: new THREE.Color(1, 1, 1),             // multiplies the brights
    glow: 0.55, glowFrom: 0.95, shafts: 0.5, shaftTint: new THREE.Color(1, 0.86, 0.66),
    vignette: 0.32, grain: 0.03, rush: 0, fringe: 0.0012, flash: 0,
  };
  const sun = new THREE.Vector3(0, 1, 0);
  const size = new THREE.Vector2();
  const HALF = THREE.HalfFloatType;
  let scale = opts.scale || 1, main = null, chain = [], ray = [], w = 0, h = 0;

  const tri = new THREE.BufferGeometry();
  tri.setAttribute('position', new THREE.Float32BufferAttribute([-1, -1, 0, 3, -1, 0, -1, 3, 0], 3));
  const cam = new THREE.Camera(), stage = new THREE.Scene(), quad = new THREE.Mesh(tri); quad.frustumCulled = false; stage.add(quad);
  const vs = 'varying vec2 vUv; void main(){ vUv = position.xy * 0.5 + 0.5; gl_Position = vec4(position.xy, 0.0, 1.0); }';
  const pass = (fs, uniforms, more = {}) => new THREE.ShaderMaterial({ vertexShader: vs, fragmentShader: fs, uniforms, depthTest: false, depthWrite: false, toneMapped: false, fog: false, ...more });

  const mBright = pass(`uniform sampler2D t; uniform vec2 px; uniform float from; varying vec2 vUv;
    vec3 s(vec2 o){ vec3 c = texture2D(t, vUv + o * px).rgb; c = clamp(c, 0.0, 30.0); return (c.r == c.r && c.g == c.g && c.b == c.b) ? c : vec3(0.0); }
    void main(){ vec3 a = s(vec2(-0.5)), b = s(vec2(0.5,-0.5)), c = s(vec2(-0.5,0.5)), d = s(vec2(0.5));
      // weigh each tap by how dim it is, so one glint can't sparkle across the picture
      float wa = 1.0/(1.0+max(a.r,max(a.g,a.b))), wb = 1.0/(1.0+max(b.r,max(b.g,b.b))), wc = 1.0/(1.0+max(c.r,max(c.g,c.b))), wd = 1.0/(1.0+max(d.r,max(d.g,d.b)));
      vec3 col = (a*wa+b*wb+c*wc+d*wd)/(wa+wb+wc+wd);
      float l = max(col.r, max(col.g, col.b)); float k = smoothstep(from * 0.8, from * 1.6, l);
      gl_FragColor = vec4(col * k, 1.0); }`, { t: { value: null }, px: { value: new THREE.Vector2() }, from: { value: 1 } });
  const mDown = pass(`uniform sampler2D t; uniform vec2 px; varying vec2 vUv;
    void main(){ vec3 c = texture2D(t, vUv).rgb * 0.25;
      c += (texture2D(t, vUv + px*vec2(-1.,-1.)).rgb + texture2D(t, vUv + px*vec2(1.,-1.)).rgb + texture2D(t, vUv + px*vec2(-1.,1.)).rgb + texture2D(t, vUv + px*vec2(1.,1.)).rgb) * 0.125;
      c += (texture2D(t, vUv + px*vec2(-2.,0.)).rgb + texture2D(t, vUv + px*vec2(2.,0.)).rgb + texture2D(t, vUv + px*vec2(0.,2.)).rgb + texture2D(t, vUv + px*vec2(0.,-2.)).rgb) * 0.0625;
      gl_FragColor = vec4(c, 1.0); }`, { t: { value: null }, px: { value: new THREE.Vector2() } });
  const mUp = pass(`uniform sampler2D t; uniform vec2 px; varying vec2 vUv;
    void main(){ vec3 c = texture2D(t, vUv).rgb * 4.0;
      c += (texture2D(t, vUv + px*vec2(-1.,0.)).rgb + texture2D(t, vUv + px*vec2(1.,0.)).rgb + texture2D(t, vUv + px*vec2(0.,1.)).rgb + texture2D(t, vUv + px*vec2(0.,-1.)).rgb) * 2.0;
      c += texture2D(t, vUv + px).rgb + texture2D(t, vUv - px).rgb + texture2D(t, vUv + px*vec2(-1.,1.)).rgb + texture2D(t, vUv + px*vec2(1.,-1.)).rgb;
      gl_FragColor = vec4(c / 16.0 * 0.85, 1.0); }`, { t: { value: null }, px: { value: new THREE.Vector2() } }, { transparent: true, blending: THREE.AdditiveBlending });
  const mRay = pass(`uniform sampler2D t; uniform vec2 at; uniform float reach, gate; varying vec2 vUv;
    void main(){ vec2 d = (at - vUv) * reach / 14.0; vec2 p = vUv; vec3 c = vec3(0.0); float k = 1.0, n = 0.0;
      for (int i = 0; i < 14; i++) { c += texture2D(t, p).rgb * k * mix(1.0, smoothstep(0.42, 0.10, length((p - at) * vec2(1.7, 1.0))), gate); n += k; // only light from near the sun: a glint on a car roof throws no beam
      k *= 0.93; p += d; }
      gl_FragColor = vec4(c / n, 1.0); }`, { t: { value: null }, at: { value: new THREE.Vector2() }, reach: { value: 0.8 }, gate: { value: 1 } });
  const mOut = pass(`uniform sampler2D t, glow, rays; uniform float exposure, contrast, saturation, warmth, kGlow, kRays, vignette, grain, rush, fringe, flash, time, aspect;
    uniform vec3 shadows, lights, rayTint; varying vec2 vUv;
    float hash(vec2 p){ p = fract(p * vec2(443.897, 441.423)); p += dot(p, p.yx + 19.19); return fract((p.x + p.y) * p.x); }
    vec3 film(vec3 v){ // ACES fitted
      v = mat3(0.59719,0.07600,0.02840, 0.35458,0.90834,0.13383, 0.04823,0.01566,0.83777) * v;
      v = (v * (v + 0.0245786) - 0.000090537) / (v * (0.983729 * v + 0.4329510) + 0.238081);
      return clamp(mat3(1.60475,-0.10208,-0.00327, -0.53108,1.10813,-0.07276, -0.07367,-0.00605,1.07602) * v, 0.0, 1.0); }
    vec3 pic(vec2 uv){ vec3 c = texture2D(t, uv).rgb; return clamp(c, 0.0, 60.0); }
    void main(){
      vec2 q = vUv - 0.5; float r2 = dot(q * vec2(aspect, 1.0), q * vec2(aspect, 1.0));
      vec3 c;
      if (rush > 0.003) { // speed: the edges stream past, the middle stays sharp
        vec3 s = vec3(0.0); float amt = rush * smoothstep(0.03, 0.55, r2); float j = hash(gl_FragCoord.xy + time) * 0.14;
        for (int i = 0; i < 8; i++) s += pic(vUv - q * amt * (float(i) / 7.0 + j) * 0.16);
        c = s / 8.0;
      } else { vec2 f = q * r2 * fringe * 8.0; c = vec3(pic(vUv + f).r, pic(vUv).g, pic(vUv - f).b); }
      if (!(c.r == c.r && c.g == c.g && c.b == c.b)) c = vec3(0.0);
      c += texture2D(glow, vUv).rgb * kGlow + texture2D(rays, vUv).rgb * rayTint * kRays + vec3(0.8, 0.88, 1.0) * flash;
      c *= exposure / 0.6;
      c *= vec3(1.0 + warmth * 0.12, 1.0 + warmth * 0.02, 1.0 - warmth * 0.14);
      c = film(c);
      float l = dot(c, vec3(0.2126, 0.7152, 0.0722));
      c = mix(vec3(l), c, saturation);
      c = c * mix(vec3(1.0), lights, smoothstep(0.1, 0.9, l)) + shadows * (1.0 - smoothstep(0.0, 0.5, l));
      c = pow(max(c, 0.0), vec3(1.0 / 2.2));
      c = clamp((c - 0.45) * contrast + 0.45, 0.0, 1.0);
      c *= 1.0 - vignette * smoothstep(0.12, 0.95, r2);
      c += (hash(gl_FragCoord.xy * 0.37 + fract(time) * 91.7) - 0.5) * grain * (1.1 - l);
      gl_FragColor = vec4(c, 1.0); }`,
  { t: { value: null }, glow: { value: null }, rays: { value: null }, exposure: { value: 1 }, contrast: { value: 1 }, saturation: { value: 1 }, warmth: { value: 0 }, kGlow: { value: 0 }, kRays: { value: 0 },
    vignette: { value: 0 }, grain: { value: 0 }, rush: { value: 0 }, fringe: { value: 0 }, flash: { value: 0 }, time: { value: 0 }, aspect: { value: 1 }, shadows: { value: look.shadows }, lights: { value: look.lights }, rayTint: { value: look.shaftTint } });

  function resize() {
    renderer.getDrawingBufferSize(size);
    const nw = Math.max(16, Math.round(size.x * scale)), nh = Math.max(16, Math.round(size.y * scale));
    if (main && nw === w && nh === h) return;
    w = nw; h = nh; free();
    main = new THREE.WebGLRenderTarget(w, h, { type: HALF, samples: opts.samples ?? 4, depthBuffer: true });
    let cw = w, ch = h;
    for (let i = 0; i < 6; i++) { cw = Math.max(4, cw >> 1); ch = Math.max(4, ch >> 1); chain.push(new THREE.WebGLRenderTarget(cw, ch, { type: HALF, depthBuffer: false })); }
    for (let i = 0; i < 2; i++) ray.push(new THREE.WebGLRenderTarget(Math.max(4, w >> 2), Math.max(4, h >> 2), { type: HALF, depthBuffer: false }));
  }
  function free() { main?.dispose(); chain.forEach((t) => t.dispose()); ray.forEach((t) => t.dispose()); chain = []; ray = []; }
  function blit(mat, to, clear = true) {
    quad.material = mat; renderer.setRenderTarget(to);
    const auto = renderer.autoClear; renderer.autoClear = clear; renderer.render(stage, cam); renderer.autoClear = auto;
  }

  // keep it smooth: drop sharpness if frames stay slow, never bounce back up mid-run
  let slow = 0, seen = 0, lastReal = 0;
  function govern() {
    const now = Date.now(), gap = now - lastReal; lastReal = now;
    if (gap > 400 || gap < 1) return;
    seen++; if (seen < 90) return;
    slow = gap > 27 ? slow + gap / 1000 : Math.max(0, slow - gap / 700);
    if (slow > 2.5 && scale > (opts.minScale || 0.6)) { scale = Math.max(opts.minScale || 0.6, scale - 0.12); slow = 0; seen = 0; api.scale = scale; resize(); }
  }

  const v = new THREE.Vector3(), f = new THREE.Vector3(); let time = 0;
  function render(scene, camera, dt = 1 / 60) {
    time += dt; if (!opts.fixed) govern();
    if (!main) resize();
    const keepShadow = renderer.shadowMap.autoUpdate, tone = renderer.toneMapping, info = renderer.info.autoReset;
    renderer.toneMapping = THREE.NoToneMapping;
    renderer.setRenderTarget(main); renderer.render(scene, camera);
    renderer.shadowMap.autoUpdate = false;
    mBright.uniforms.t.value = main.texture; mBright.uniforms.px.value.set(1 / w, 1 / h); mBright.uniforms.from.value = look.glowFrom / Math.max(0.2, look.exposure);
    blit(mBright, chain[0]);
    // shafts: only when the sun is somewhere near the picture
    camera.getWorldDirection(f); v.copy(camera.position).addScaledVector(sun, 1000).project(camera);
    const facing = f.dot(sun), near = Math.max(0, 1 - Math.max(0, Math.hypot(v.x, v.y) - 0.9) / 0.9) * Math.min(1, Math.max(0, facing) * 2);
    const kRays = look.shafts * near;
    if (kRays > 0.004) {
      mRay.uniforms.at.value.set(v.x * 0.5 + 0.5, v.y * 0.5 + 0.5);
      mRay.uniforms.t.value = chain[0].texture; mRay.uniforms.reach.value = 0.9; mRay.uniforms.gate.value = 1; blit(mRay, ray[0]);
      mRay.uniforms.t.value = ray[0].texture; mRay.uniforms.reach.value = 0.3; mRay.uniforms.gate.value = 0; blit(mRay, ray[1]);
    }
    for (let i = 1; i < chain.length; i++) { mDown.uniforms.t.value = chain[i - 1].texture; mDown.uniforms.px.value.set(1 / chain[i - 1].width, 1 / chain[i - 1].height); blit(mDown, chain[i]); }
    for (let i = chain.length - 1; i > 0; i--) { mUp.uniforms.t.value = chain[i].texture; mUp.uniforms.px.value.set(1 / chain[i].width, 1 / chain[i].height); blit(mUp, chain[i - 1], false); }
    const u = mOut.uniforms;
    u.t.value = main.texture; u.glow.value = chain[0].texture; u.rays.value = ray[1].texture; u.kRays.value = kRays; u.kGlow.value = look.glow * 0.28;
    for (const k of ['exposure', 'contrast', 'saturation', 'warmth', 'vignette', 'grain', 'rush', 'fringe', 'flash']) u[k].value = look[k];
    u.time.value = time % 1000; u.aspect.value = w / h;
    renderer.setRenderTarget(null); blit(mOut, null);
    renderer.shadowMap.autoUpdate = keepShadow; renderer.toneMapping = tone; renderer.info.autoReset = info;
  }
  const api = { look, sun, render, resize, scale, dispose: free };
  return api;
}
