// Art pack for "watch me play" only: the same Pale, lit and dressed for a big screen.
// It keeps every shape and name of pale-default.js (that pack is untouched and still what
// players see) and replaces the picture: real light with mountain shadows, a sea of fog that
// can clear, a wide far range, ice that carries light, powder, ski tracks and a film finish.
//
// Loaded by game.js when window.Watch is on. Nothing here changes a rule of the world.

import * as THREE from '../vendor/three.module.min.js';
import * as D from './pale-default.js';
import { height, baseHeight, valleyFrame, P } from '../world.js';
import { Terrain as BaseTerrain } from '../terrain.js';
import { hash2 } from '../noise.js';

export * from './pale-default.js';
export const name = 'Pale, for the screen';

const V3 = THREE.Vector3, C3 = THREE.Color;
const small = Math.min(window.innerWidth, window.innerHeight) < 500;      // a phone

// ---- The air: one set of numbers every shader reads --------------------------------------
// 0 fog rgb, ground density · 1 glow rgb (fog toward the sun), air density
// 2 sun direction, fog layer height · 3 zenith rgb, fog base · 4 time, bank noise, glow power, night
// 5 sun rgb, stars · 6 ambient rgb, aurora · 7 horizon rgb, cloud
const AIR = new Float32Array(32);
for (const k of ['basic', 'lambert', 'standard', 'physical', 'phong', 'points', 'sprite']) if (THREE.ShaderLib[k]) THREE.ShaderLib[k].uniforms.uAir = { value: AIR };
const uAir = { value: AIR };

const NOISE = /* glsl */`
uint pcg(uvec3 v){ v = v*1664525u + 1013904223u; v.x += v.y*v.z; v.y += v.z*v.x; v.z += v.x*v.y; v ^= v>>16u; v.x += v.y*v.z; return v.x; }
float hsh(vec3 p){ return float(pcg(uvec3(ivec3(p) + 100000)) >> 8u) / 16777216.0; }
float hsh2(vec2 p){ return hsh(vec3(p, 7.0)); }
float n2(vec2 p){ vec2 i=floor(p), f=p-i; f=f*f*(3.-2.*f); return mix(mix(hsh2(i),hsh2(i+vec2(1,0)),f.x),mix(hsh2(i+vec2(0,1)),hsh2(i+vec2(1,1)),f.x),f.y); }
float n3(vec3 p){ vec3 i=floor(p), f=p-i; f=f*f*(3.-2.*f);
  return mix(mix(mix(hsh(i),hsh(i+vec3(1,0,0)),f.x),mix(hsh(i+vec3(0,1,0)),hsh(i+vec3(1,1,0)),f.x),f.y),
             mix(mix(hsh(i+vec3(0,0,1)),hsh(i+vec3(1,0,1)),f.x),mix(hsh(i+vec3(0,1,1)),hsh(i+vec3(1,1,1)),f.x),f.y),f.z); }
float f2(vec2 p){ return n2(p)*.5+n2(p*2.03+7.)*.27+n2(p*4.1+3.)*.15+n2(p*8.3)*.08; }
`;
const AIR_GLSL = /* glsl */`
uniform vec4 uAir[8];
// How much air lies between the eye and a point, and its colour.
float airMuch(vec3 a, vec3 b){
  float D = distance(a,b), H = uAir[2].w, k = 1./H;
  float bank = uAir[4].y * (sin(b.x*.011+uAir[4].x*.05)+sin(b.z*.013-uAir[4].x*.04+b.x*.004)+.6*sin((b.x+b.z)*.027+uAir[4].x*.09));
  float h0 = a.y + .3*a.z - uAir[3].w, h1 = b.y + .3*b.z - uAir[3].w + bank;
  h0 = max(h0,-20.); h1 = max(h1,-40.);
  float dh = (h1-h0)*k, e0 = exp(-h0*k), e1 = exp(-h1*k);
  float avg = abs(dh) > .002 ? (e0-e1)/dh : e0;
  return 1. - exp(-D*(uAir[0].w*min(avg,3.) + uAir[1].w));
}
vec3 airTint(vec3 rd){
  float s = max(dot(rd, uAir[2].xyz), 0.);
  vec3 c = mix(uAir[0].rgb, uAir[7].rgb, .35*smoothstep(-.25,.25,rd.y));
  return c + uAir[1].rgb*(pow(s, uAir[4].z)*.9 + pow(s, uAir[4].z*7.)*.7);
}
vec3 skyTint(vec3 d){
  float h = d.y;
  vec3 c = mix(uAir[7].rgb, uAir[3].rgb, pow(smoothstep(-.12,.75,h), .62));
  float s = max(dot(d, uAir[2].xyz), 0.);
  return c + uAir[1].rgb*(pow(s,6.)*.42*(1.-smoothstep(.0,.8,h)) + pow(s,48.)*.55);
}
`;
THREE.ShaderChunk.fog_pars_vertex = '#ifdef USE_FOG\n varying float vFogDepth; varying vec3 vFogW;\n#endif';
THREE.ShaderChunk.fog_vertex = '#ifdef USE_FOG\n vFogDepth = -mvPosition.z; vFogW = (inverse(viewMatrix) * mvPosition).xyz;\n#endif';
THREE.ShaderChunk.fog_pars_fragment = '#ifdef USE_FOG\n uniform vec3 fogColor; varying float vFogDepth; varying vec3 vFogW;\n uniform float fogDensity;\n' + AIR_GLSL + '#endif';
THREE.ShaderChunk.fog_fragment = '#ifdef USE_FOG\n gl_FragColor.rgb = mix(gl_FragColor.rgb, airTint(normalize(vFogW-cameraPosition)), airMuch(cameraPosition, vFogW));\n#endif';

// ---- The wide range: a rolling height map, read by the far mountains and by every shadow ---
const MN = small ? 224 : 320, MC = 14;                      // cells, metres per cell
const mapData = new Uint16Array(MN * MN), mapH = new Float32Array(MN * MN);
const mapTex = new THREE.DataTexture(mapData, MN, MN, THREE.RedFormat, THREE.HalfFloatType);
mapTex.internalFormat = 'R16F'; mapTex.wrapS = mapTex.wrapT = THREE.RepeatWrapping; mapTex.magFilter = mapTex.minFilter = THREE.LinearFilter;
let mapI = 1e9, mapJ = 1e9;
const wrapN = (i) => ((i % MN) + MN) % MN;
function mapCell(i, j) {
  const x = i * MC, z = j * MC, o = wrapN(j) * MN + wrapN(i), h = baseHeight(x, z) + 0.3 * z;
  mapH[o] = h; mapData[o] = THREE.DataUtils.toHalfFloat(h);
}
const mapQ = [];
function rollMap(focus, all) {
  const ci = Math.round(focus.x / MC), cj = Math.round(focus.z / MC), R = MN / 2;
  if (all || Math.abs(ci - mapI) > 40 || Math.abs(cj - mapJ) > 40) {
    for (let j = cj - R; j < cj + R; j++) for (let i = ci - R; i < ci + R; i++) mapCell(i, j);
    mapI = ci; mapJ = cj; mapTex.needsUpdate = true; return;
  }
  let n = 0;
  while (mapI !== ci && n < 6) { const s = Math.sign(ci - mapI); mapI += s; const i = s > 0 ? mapI + R - 1 : mapI - R; for (let j = mapJ - R; j < mapJ + R; j++) mapCell(i, j); n++; }
  while (mapJ !== cj && n < 6) { const s = Math.sign(cj - mapJ); mapJ += s; const j = s > 0 ? mapJ + R - 1 : mapJ - R; for (let i = mapI - R; i < mapI + R; i++) mapCell(i, j); n++; }
  if (n) mapTex.needsUpdate = true;
}
const uMap = { value: mapTex }, uMapS = { value: new THREE.Vector4(MN, MC, 0, 0) }, uFocus = { value: new V3() };
const MAP_GLSL = /* glsl */`
uniform sampler2D uMap; uniform vec4 uMapS; uniform vec3 uFocus;
float mapAt(vec2 xz){ return texture(uMap, (xz/uMapS.y+.5)/uMapS.x).r - .3*xz.y; }
// Sunlight past the mountains: walk toward the sun over the height map.
float peakSun(vec3 w, vec3 L){
  float s = 1., t = 16.; vec3 o = w + vec3(0.,5.,0.);
  for (int i=0;i<18;i++){ vec3 p = o + L*t; float d = p.y - mapAt(p.xz); s = min(s, .5 + 7.*d/t); if (s < 0.) break; t *= 1.27; }
  s = clamp(s,0.,1.); return s*s*(3.-2.*s);
}
float hollowAO(vec3 w){
  float a = mapAt(w.xz+vec2(42,0))+mapAt(w.xz-vec2(42,0))+mapAt(w.xz+vec2(0,42))+mapAt(w.xz-vec2(0,42));
  return clamp(1. - max(a*.25 - mapAt(w.xz), 0.)/34., .42, 1.);
}
`;

// ---- Ski tracks: a rolling top-down picture of where the edges have been ----------------------
const TS = small ? 1024 : 2048, TM = 160;                    // pixels, metres
const trackRT = new THREE.WebGLRenderTarget(TS, TS, { type: THREE.UnsignedByteType, depthBuffer: false, wrapS: THREE.RepeatWrapping, wrapT: THREE.RepeatWrapping, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter });
const uTrack = { value: trackRT.texture }, uTrackS = { value: new THREE.Vector4(1 / TM, TM, 0, 0) };
const trackScene = new THREE.Scene(), trackCam = new THREE.OrthographicCamera(0, 1, 1, 0, -1, 1);
const TQ = 96, trackPos = new Float32Array(TQ * 18), trackUv = new Float32Array(TQ * 18);
const trackGeo = new THREE.BufferGeometry();
trackGeo.setAttribute('position', new THREE.BufferAttribute(trackPos, 3)); trackGeo.setAttribute('uvw', new THREE.BufferAttribute(trackUv, 3));
const trackMesh = new THREE.Mesh(trackGeo, new THREE.ShaderMaterial({
  depthTest: false, depthWrite: false, transparent: true, blending: THREE.CustomBlending, blendEquation: THREE.MaxEquation, blendSrc: THREE.OneFactor, blendDst: THREE.OneFactor, side: THREE.DoubleSide,
  vertexShader: 'attribute vec3 uvw; varying vec3 v; void main(){ v=uvw; gl_Position=vec4(position.xy*2.-1.,0.,1.); }',
  fragmentShader: 'varying vec3 v; void main(){ float a=abs(v.x); float cut=1.-smoothstep(.25,.62,a), lip=smoothstep(.45,.72,a)*(1.-smoothstep(.72,1.,a)); gl_FragColor=vec4(cut*v.z, lip*v.z, 0., 1.); }',
}));
trackMesh.frustumCulled = false; trackScene.add(trackMesh);
const wipeMesh = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), new THREE.MeshBasicMaterial({ color: 0x000000, depthTest: false, side: THREE.DoubleSide }));
const wipeScene = new THREE.Scene(); wipeScene.add(wipeMesh);
let trackN = 0, trackLast = [null, null], trackZ = 0, trackWiped = null;
function quad(ax, az, bx, bz, w, k) {                         // one stretch of one edge, metres
  const dx = bx - ax, dz = bz - az, L = Math.hypot(dx, dz) || 1, px = -dz / L * w, pz = dx / L * w;
  const ox = Math.floor(ax / TM), oz = Math.floor(az / TM);
  for (let sx = 0; sx < 2; sx++) for (let sz = 0; sz < 2; sz++) {
    // draw again across the seam only when it is near
    const fx = ax / TM - ox, fz = az / TM - oz, tx = sx ? (fx > .5 ? -1 : 1) : 0, tz = sz ? (fz > .5 ? -1 : 1) : 0;
    if ((sx && fx > .03 && fx < .97) || (sz && fz > .03 && fz < .97) || trackN >= TQ) continue;
    const X = (x) => x / TM - ox + tx, Z = (z) => z / TM - oz + tz, o = trackN * 18; trackN++;
    const p = [[ax - px, az - pz, -1], [ax + px, az + pz, 1], [bx + px, bz + pz, 1], [ax - px, az - pz, -1], [bx + px, bz + pz, 1], [bx - px, bz - pz, -1]];
    p.forEach((v, i) => { trackPos[o + i * 3] = X(v[0]); trackPos[o + i * 3 + 1] = Z(v[1]); trackPos[o + i * 3 + 2] = 0; trackUv[o + i * 3] = v[2]; trackUv[o + i * 3 + 1] = 0; trackUv[o + i * 3 + 2] = k; });
  }
}
// Where the edges touch the snow this frame (called by the watch pose code below).
function track(rider) {
  const on = rider.mode === 'ground' && rider.surfaceKind === 'snow';
  const v = rider.vel, L = Math.hypot(v.x, v.z);
  if (!on || L < 1) { trackLast[0] = trackLast[1] = null; return; }
  const rx = -v.z / L, rz = v.x / L, board = rider.gearKey === 'board';
  const wid = board ? 0.26 + rider.carve * 0.4 : 0.15 + rider.carve * 0.3;
  for (let s = 0; s < (board ? 1 : 2); s++) {
    const off = board ? 0 : (s ? 0.19 : -0.19), x = rider.pos.x + rx * off, z = rider.pos.z + rz * off, was = trackLast[s];
    if (was && Math.hypot(was[0] - x, was[1] - z) < 6) quad(was[0], was[1], x, z, wid, 1);
    trackLast[s] = [x, z];
  }
}

// ---- Shared shading for snow, rock and ice ------------------------------------------------------
const uShade = { uAir, uMap, uMapS, uFocus, uTrack, uTrackS };
const lit = (extra) => ({ ...THREE.UniformsUtils.clone(THREE.UniformsLib.lights), ...uShade, ...extra });
const VERT_SHADOW = '#include <common>\n#include <shadowmap_pars_vertex>\n';
const FRAG_HEAD = '#include <common>\n#include <packing>\n#include <lights_pars_begin>\n#include <shadowmap_pars_fragment>\n' + NOISE + AIR_GLSL + MAP_GLSL + /* glsl */`
float nearSun(){
  #if defined(USE_SHADOWMAP) && NUM_DIR_LIGHT_SHADOWS > 0
    return getShadow(directionalShadowMap[0], directionalLightShadows[0].shadowMapSize, 1., directionalLightShadows[0].shadowBias, directionalLightShadows[0].shadowRadius, vDirectionalShadowCoord[0]);
  #else
    return 1.;
  #endif
}
`;
const GROUND_FRAG = FRAG_HEAD + /* glsl */`
varying vec3 vW; varying vec3 vN; varying float vDeep;
uniform sampler2D uTrack; uniform vec4 uTrackS;
#ifdef FAR
uniform float uHole;
#endif
void main(){
  vec3 toCam = cameraPosition - vW; float dist = length(toCam); vec3 V = toCam/dist; vec3 L = uAir[2].xyz;
  #ifdef FAR
    float fd = distance(vW.xz, uFocus.xz); if (fd < uHole) discard;
  #endif
  vec3 N = normalize(vN);
  vec3 F = normalize(cross(dFdx(vW), dFdy(vW))); if (dot(F,V) < 0.) F = -F; if (F.y < 0.) F = N;
  float big = f2(vW.xz*.021), mid = n2(vW.xz*.17);
  float steep = 1. - smoothstep(.60,.72, N.y + (big-.5)*.18 + (mid-.5)*.10);
  // Snow: soft, wind-combed close to the eye.
  float close = 1. - smoothstep(14., 90., dist);
  vec3 Ns = N;
  if (dist < 700.) {                                        // drifts the wind has laid, a few strides across
    vec2 q = vW.xz*vec2(.050,.105)+vec2(n2(vW.xz*.02)*1.6,0.); float e = .22, a = n2(q)+.45*n2(q*2.7+5.), bx = n2(q+vec2(e*.5,0.))+.45*n2((q+vec2(e*.5,0.))*2.7+5.), bz = n2(q+vec2(0.,e))+.45*n2((q+vec2(0.,e))*2.7+5.);
    Ns = normalize(N + vec3(a-bx,0.,(a-bz)*1.3)*1.25*(1.-smoothstep(300.,700.,dist))*smoothstep(.72,.95,N.y));
  }
  if (close > 0.) {
    vec2 q = vW.xz*vec2(.55,1.7) + vec2(n2(vW.xz*.12)*3., 0.); float e = .14;
    float a = f2(q), bx = f2(q+vec2(e*.55,0.)), bz = f2(q+vec2(0.,e*1.7));
    Ns = normalize(Ns + vec3(a-bx, 0., a-bz)*2.1*close);
  }
  // Tracks: a cut with a raised lip each side.
  float cut = 0., lip = 0.;
  #ifndef FAR
  { vec2 u = vW.xz*uTrackS.x; float gone = smoothstep(66.,58., abs(vW.z-uTrackS.z+14.)) * smoothstep(74.,66., abs(vW.x-uTrackS.w));
    if (gone > 0.) { vec4 T = texture(uTrack,u); cut = T.r*gone; lip = T.g*gone; float s = .7/${TS.toFixed(1)};
      float tx = texture(uTrack,u+vec2(s,0.)).r - texture(uTrack,u-vec2(s,0.)).r, tz = texture(uTrack,u+vec2(0.,s)).r - texture(uTrack,u-vec2(0.,s)).r;
      Ns = normalize(Ns + vec3(tx,0.,tz)*1.7*gone); } }
  #endif
  // Rock: faceted, with strata and snow caught on its ledges.
  vec3 Nr = normalize(mix(N, F, .8));
  float strata = n2(vec2(vW.y*.42 + big*6., big*9.)), grit = n2(vW.xz*1.3+vW.y*.9);
  vec3 rock = mix(vec3(.050,.036,.078), vec3(.205,.150,.230), strata*.65+grit*.35);
  rock = mix(rock, vec3(.32,.17,.24), .28*smoothstep(.55,.85,n2(vec2(vW.y*.11,3.))));
  float ledge = smoothstep(.52,.74, Nr.y + (grit-.5)*.35);
  steep *= 1. - ledge*.7;
  vec3 snow = vec3(.80,.83,.90)*(.90+.14*mid*big*2.);
  float s1 = sin(vW.x*.013+vW.z*.007), s2 = sin(vW.z*.011-vW.x*.005+2.);
  snow += vec3(.05*s1+.03*s2, .035*s2-.02*s1, .03*s1)*.9;
  snow *= 1. - .42*cut + .10*lip;
  vec3 n = normalize(mix(Ns, Nr, steep)); vec3 alb = mix(snow, rock, steep);
  // Light.
  float peak = peakSun(vW, L), sh = peak * nearSun(), ao = hollowAO(vW);
  float nl = dot(n,L), d = mix(clamp(nl*.86+.14,0.,1.), max(nl,0.), steep);
  vec3 sun = uAir[5].rgb, amb = uAir[6].rgb;
  vec3 c = alb*(sun*d*sh + amb*(.55+.45*n.y)*ao*(1.-.3*cut) + uAir[7].rgb*.12*ao);
  // Light carried inside the snow: the edge of every shadow warms, and it glows against the sun.
  float back = pow(max(dot(-V,L),0.),3.);
  c += (1.-steep)*sun*vec3(1.,.72,.62)*(.05*smoothstep(.0,.5,sh)*(1.-smoothstep(.5,1.,sh)) + .10*back*sh);
  c += (1.-steep)*vec3(.10,.16,.42)*amb.b*(1.-sh)*.35*ao;
  // Rim of sky on the far slopes.
  float fr = pow(1.-max(dot(n,V),0.),4.); c += skyTint(reflect(-V,n))*fr*.16*(1.-steep*.5)*(.35+.65*sh);
  // Aurora washes over the snow.
  c += alb*uAir[6].w*vec3(.05,.34,.26)*(.6+.4*sin(vW.x*.006+vW.z*.004+uAir[4].x*.3))*ao*.26;
  // Sparkle.
  float tw = 0.;
  if (dist < 70.) for (int o=0;o<2;o++){ float sc = o==0 ? 11. : 4.6; vec2 g = floor(vW.xz*sc); float r = hsh2(g);
      if (r > .86) { vec3 rn = normalize(vec3(hsh2(g+31.)-.5, .62, hsh2(g+57.)-.5)); vec2 o2 = fract(vW.xz*sc)-.5; float dt = 1.-smoothstep(.12,.42,length(o2));
        float gl = pow(max(dot(rn, normalize(V+L)),0.), 260.); tw += gl*dt*(o==0 ? 1.-smoothstep(10.,26.,dist) : smoothstep(8.,24.,dist)*(1.-smoothstep(40.,70.,dist))); } }
  c += tw*(1.-steep)*sun*9.*(sh*.9+.1);
  // Crevasses fall into blue light.
  if (vDeep > .3) { float q = clamp(vDeep/15.,0.,1.); vec3 blue = mix(vec3(.10,.42,.80), vec3(.012,.05,.22), q); float vein = smoothstep(.45,.8,n2(vec2(vW.x*.5+vW.y*.3, vW.y*.9)));
    c = mix(c, blue*(amb*.9+.16+.12*vein) + blue*sun*.12, smoothstep(.02,.35,q)); }
  c = mix(c, airTint(-V), airMuch(cameraPosition, vW));
  gl_FragColor = vec4(c,1.);
}`;
const groundVert = VERT_SHADOW + /* glsl */`
attribute float aDeep; varying vec3 vW; varying vec3 vN; varying float vDeep;
void main(){ vec3 transformedNormal = normalMatrix*normal; vec4 worldPosition = modelMatrix*vec4(position,1.); vW = worldPosition.xyz; vN = normal; vDeep = aDeep;
  gl_Position = projectionMatrix*viewMatrix*worldPosition;
  #include <shadowmap_vertex>
}`;
export const terrainMaterial = new THREE.ShaderMaterial({ lights: true, uniforms: lit(), vertexShader: groundVert, fragmentShader: GROUND_FRAG });
const farMaterial = new THREE.ShaderMaterial({
  lights: true, uniforms: lit({ uHole: { value: 300 }, uSnap: { value: new THREE.Vector2() } }), defines: { FAR: 1 }, fragmentShader: GROUND_FRAG,
  vertexShader: VERT_SHADOW + MAP_GLSL + /* glsl */`
uniform vec2 uSnap; varying vec3 vW; varying vec3 vN; varying float vDeep;
float mh(ivec2 c){ int n = int(uMapS.x); return texelFetch(uMap, ivec2(((c.x%n)+n)%n, ((c.y%n)+n)%n), 0).r - .3*float(c.y)*uMapS.y; }
void main(){ ivec2 c = ivec2(position.xz + uSnap); vec2 xz = vec2(c)*uMapS.y; float h = mh(c);
  vec3 nr = normalize(vec3(mh(c-ivec2(1,0))-mh(c+ivec2(1,0)), 2.*uMapS.y, mh(c-ivec2(0,1))-mh(c+ivec2(0,1))));
  float f = distance(xz, uFocus.xz); h -= 5.*(1.-smoothstep(300.,470.,f));
  vec4 worldPosition = vec4(xz.x,h,xz.y,1.); vec3 transformedNormal = mat3(viewMatrix)*nr; vW = worldPosition.xyz; vN = nr; vDeep = 0.;
  gl_Position = projectionMatrix*viewMatrix*worldPosition;
  #include <shadowmap_vertex>
}` });
function farMesh() {
  const n = MN - 4, pos = new Float32Array(n * n * 3), idx = new Uint32Array((n - 1) * (n - 1) * 6); let o = 0;
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { pos[(j * n + i) * 3] = i - n / 2; pos[(j * n + i) * 3 + 2] = j - n / 2; }
  for (let j = 0; j < n - 1; j++) for (let i = 0; i < n - 1; i++) { const a = j * n + i, b = a + 1, c = a + n, d = c + 1; if ((i + j) & 1) { idx.set([a, c, b, b, c, d], o); } else idx.set([a, c, d, a, d, b], o); o += 6; }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setIndex(new THREE.BufferAttribute(idx, 1));
  const m = new THREE.Mesh(g, farMaterial); m.frustumCulled = false; m.receiveShadow = false; return m;
}

// Everything solid that isn't ground: colour per corner, and what it's made of (0 stone, 1 ice, 2 light, 3 ice cave).
const solidVert = VERT_SHADOW + /* glsl */`
attribute vec3 tint; attribute float kind; varying vec3 vW; varying vec3 vN; varying vec3 vC; varying float vK;
void main(){ vec3 transformedNormal = normalMatrix*normal; vec4 worldPosition = modelMatrix*vec4(position,1.); vW = worldPosition.xyz; vN = mat3(modelMatrix)*normal; vC = tint; vK = kind;
  gl_Position = projectionMatrix*viewMatrix*worldPosition;
  #include <shadowmap_vertex>
}`;
const SOLID_FRAG = FRAG_HEAD + /* glsl */`
varying vec3 vW; varying vec3 vN; varying vec3 vC; varying float vK; uniform float uSee;
void main(){
  vec3 toCam = cameraPosition-vW; float dist = length(toCam); vec3 V = toCam/dist, L = uAir[2].xyz, sun = uAir[5].rgb, amb = uAir[6].rgb; float t = uAir[4].x;
  if (vK > 1.5 && vK < 2.5) { vec3 c = vC*mix(1.9,.8,smoothstep(.6,.9,min(vC.r,min(vC.g,vC.b)))); gl_FragColor = vec4(mix(c, airTint(-V), airMuch(cameraPosition,vW)*.8),1.); return; }
  vec3 N = normalize(vN); if (dot(N,V) < 0.) N = -N;
  float sh = peakSun(vW,L)*nearSun(), ao = hollowAO(vW); vec3 c; float al = 1.;
  if (vK < .5) {
    float cap = smoothstep(.45,.75,N.y + (n2(vW.xz*1.7)-.5)*.3); float g = n2(vW.xz*1.1+vW.y*.8);
    vec3 a = mix(vC*(.45+.6*g), vec3(.84,.87,.95), cap);
    c = a*(sun*max(dot(N,L),0.)*sh + amb*(.55+.45*N.y)*ao);
  } else {
    // Ice. Bubbles, cracks and old layers inside; the sun comes through where it's thin.
    bool cave = vK > 2.5;
    vec3 q = vW*(cave ? .55 : .42);
    float a = n3(q*2.1), b = n3(q*2.1+vec3(.22,0,0)), e = n3(q*2.1+vec3(0,.22,0)), f = n3(q*2.1+vec3(0,0,.22));
    N = normalize(N + vec3(a-b,a-e,a-f)*(cave ? 1.5 : .8));
    vec3 inw = vW - V*1.6; float deep = n3(inw*.5)*.6+n3(inw*1.4+4.)*.4;
    float crack = pow(1.-abs(2.*n3(inw*vec3(.33,.5,.33)+2.)-1.), 34.)*smoothstep(.45,.75,n3(inw*.21+8.));
    float hue = .5+.5*sin(t*.21+vW.z*.03);
    vec3 dark = mix(vec3(.012,.05,.20), vec3(.05,.03,.24), hue), lite = mix(vec3(.16,.62,.92), vec3(.34,.50,1.), hue);
    float nv = max(dot(N,V),0.), fres = .04+.96*pow(1.-nv,5.);
    float through = pow(max(dot(-V,L),0.),2.5);
    vec3 body = mix(dark, lite, smoothstep(.12,.95,deep));
    float glow = cave ? .34+.5*smoothstep(-.4,.9,-normalize(vN).y*(dot(normalize(vN),V) < 0. ? -1. : 1.)) : .3;
    c = body*(amb*1.1*(cave ? 1. : ao) + .10 + sun*glow*(.35+1.4*through)*(cave ? .62 : (.25+.75*sh)));
    c += lite*crack*(.12+sun*.16);
    vec3 R = reflect(-V,N); vec3 H = normalize(V+L);
    c += skyTint(vec3(R.x,abs(R.y),R.z))*fres*(cave ? .5 : .85);
    c += sun*(pow(max(dot(N,H),0.),240.)*7.+pow(max(dot(N,H),0.),36.)*.25)*(cave ? .35 : sh);
    float cap = cave ? 0. : smoothstep(.62,.85,normalize(vN).y + (n2(vW.xz*2.)-.5)*.25);
    c = mix(c, vec3(.86,.89,.96)*(sun*max(N.y*.3+dot(N,L)*.7,0.)*sh + amb*ao), cap*.9);
    c += uAir[6].w*vec3(.03,.28,.22)*(.10+fres*.6);
    al = mix(1., clamp(.30+fres*.8+crack*.4+cap,0.,1.), uSee);
  }
  c = mix(c, airTint(-V), airMuch(cameraPosition, vW));
  gl_FragColor = vec4(c, al);
}`;
const solidMat = new THREE.ShaderMaterial({ lights: true, uniforms: lit({ uSee: { value: 0 } }), vertexShader: solidVert, fragmentShader: SOLID_FRAG, side: THREE.DoubleSide });
const glassMat = new THREE.ShaderMaterial({ lights: true, uniforms: lit({ uSee: { value: 1 } }), vertexShader: solidVert, fragmentShader: SOLID_FRAG, side: THREE.FrontSide, transparent: true, depthWrite: false });

// Melt a group of small meshes into one or two, keeping its shapes.
const tmpC = new C3();
function bake(group) {
  group.updateMatrixWorld(true);
  const out = new THREE.Group(), sets = [{ p: [], n: [], c: [], k: [], m: solidMat }, { p: [], n: [], c: [], k: [], m: glassMat }];
  const nm = new THREE.Matrix3(), v = new V3();
  group.traverse((o) => {
    if (!o.isMesh) return;
    const m = Array.isArray(o.material) ? o.material[0] : o.material, em = m.emissive && (m.emissive.r + m.emissive.g + m.emissive.b) * m.emissiveIntensity > 0.05;
    const kind = o.userData.kind !== undefined ? o.userData.kind : em ? 1 : m.isMeshBasicMaterial ? 2 : 0;
    const s = sets[m.transparent && m.opacity < 0.6 ? 1 : 0];
    const g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry; if (!g.attributes.normal) g.computeVertexNormals();
    nm.getNormalMatrix(o.matrixWorld); tmpC.copy(m.color);
    const P1 = g.attributes.position, N1 = g.attributes.normal, sm = o.userData.smooth;
    for (let i = 0; i < P1.count; i += 3) {
      const tri = [0, 1, 2].map((j) => new V3().fromBufferAttribute(P1, i + j).applyMatrix4(o.matrixWorld));
      const f = v.copy(tri[1]).sub(tri[0]).cross(tri[2].clone().sub(tri[0])).normalize().clone();
      for (let j = 0; j < 3; j++) { const n = sm ? new V3().fromBufferAttribute(N1, i + j).applyMatrix3(nm).normalize() : f; s.p.push(tri[j].x, tri[j].y, tri[j].z); s.n.push(n.x, n.y, n.z); s.c.push(tmpC.r, tmpC.g, tmpC.b); s.k.push(kind); }
    }
  });
  for (const s of sets) if (s.p.length) {
    const g = new THREE.BufferGeometry();
    // Kept near its own middle so far-off numbers stay exact.
    const ox = s.p[0], oy = s.p[1], oz = s.p[2]; for (let i = 0; i < s.p.length; i += 3) { s.p[i] -= ox; s.p[i + 1] -= oy; s.p[i + 2] -= oz; }
    g.setAttribute('position', new THREE.Float32BufferAttribute(s.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(s.n, 3));
    g.setAttribute('tint', new THREE.Float32BufferAttribute(s.c, 3)); g.setAttribute('kind', new THREE.Float32BufferAttribute(s.k, 1));
    const m = new THREE.Mesh(g, s.m); m.position.set(ox, oy, oz); m.castShadow = s.m === solidMat; m.receiveShadow = true; if (s.m === glassMat) m.renderOrder = 3; out.add(m);
  }
  return out;
}
const wrap = (fn) => (...a) => { const g = new THREE.Group(); g.add(fn(...a)); return bake(g); };
export const makeSerac = wrap((s) => {
  // A cluster: the tower the rider can hit, with splinters at its foot.
  const g = new THREE.Group(); g.add(D.makeSerac(s));
  for (let i = 0; i < 4; i++) { const a = i * 1.7 + s.seed, r = s.r * 0.75; const m = D.makeSerac({ x: s.x + Math.cos(a) * r, z: s.z + Math.sin(a) * r, y: s.y - 0.3, r: s.r * 0.35, h: s.h * (0.2 + 0.16 * (i % 3)), seed: (s.seed + i * 5) | 0 }); g.add(m); }
  return g;
});
export const makeFalls = wrap(D.makeFalls);
export const makeFrozen = wrap(D.makeFrozen);
export const makeBridge = wrap(D.makeBridge);
export const makeKickerFlags = wrap(D.makeKickerFlags);
export const makeQuarters = wrap(D.makeQuarters);
// The Turn's light: a soft shaft, not a solid pole, and it thins as you ride into it.
const shaftMat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.FrontSide, uniforms: { uAir },
  vertexShader: 'varying vec3 vW, vN, vL; void main(){ vec4 w=modelMatrix*vec4(position,1.); vW=w.xyz; vL=position; vN=normalize(mat3(modelMatrix)*normal); gl_Position=projectionMatrix*viewMatrix*w; }',
  fragmentShader: NOISE + AIR_GLSL + 'varying vec3 vW, vN, vL; void main(){ vec3 V=cameraPosition-vW; float D=length(V.xz); float f=pow(max(dot(normalize(vN.xz),normalize(V.xz)),0.),3.); float n=.7+.6*n3(vec3(vL.x*.35,vL.y*.03-uAir[4].x*.35,vL.z*.35)); gl_FragColor=vec4(vec3(1.,.90,.70)*f*n*smoothstep(3.,45.,D)*(1.-airMuch(cameraPosition,vW)*.6)*exp(-(vL.y+300.)/260.)*1.1,1.); }' });
export function makeTurnMarker(x, y, z) {
  const src = D.makeTurnMarker(0, 0, 0), col = src.children.find((c) => c.material.isMeshBasicMaterial); src.remove(col); const w = new THREE.Group(); src.position.set(x, y, z); w.add(src);
  const g = bake(w), shaft = new THREE.Mesh(new THREE.CylinderGeometry(9, 9, 600, 40, 1, true), shaftMat); shaft.position.set(x, y + 296, z); shaft.renderOrder = 55; g.add(shaft); return g;
}
export function makeTunnel(f) {
  // The same tube the rider feels (radius R), drawn as a carved ice cave: scalloped walls,
  // a broken outer shell with snow on its back, and icicles round each mouth.
  const g = new THREE.Group(), rows = Math.round(f.len / 1.6), seg = 40;
  const put = (geo, kind, smooth) => { const m = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ color: 0x8fe3ff, emissive: 0x3a7bff })); m.userData = { kind, smooth }; g.add(m); return m; };
  const tube = (rad, wob, h) => { const geo = new THREE.CylinderGeometry(rad, rad, h, seg, rows, true), p = geo.attributes.position;
    for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), a = Math.round(((Math.atan2(z, x) / 6.2832 + 1) % 1) * seg) % seg, r = Math.round((y / h + 0.5) * rows);
      const k = 1 + hash2(a, r, f.j * 13 + f.k) * wob + (r === 0 || r === rows ? wob * 1.5 * hash2(a, r, 5) : 0); p.setXYZ(i, x * k, y, z * k); } geo.computeVertexNormals(); return geo; };
  put(tube(f.R + 0.03, 0.035, f.len), 3, true);
  put(tube(f.R + f.shell + 0.25, 0.13, f.len + 0.6), 1, false);
  for (const e of [-1, 1]) for (let i = 0; i < 26; i++) {
    const a = hash2(i, e + 2, f.j) * 6.283, L = 0.7 + hash2(i, e + 3, f.j) * 2.6; const ic = put(new THREE.ConeGeometry(0.1 + 0.1 * L, L, 5), 1, false);
    const up = new V3(0, 1, 0).applyQuaternion(new THREE.Quaternion().setFromUnitVectors(new V3(...f.dir), new V3(0, 1, 0)));
    const at = new V3(Math.cos(a), 0, Math.sin(a)); const hang = at.dot(up); if (hang < 0.1) { g.remove(ic); continue; }
    ic.position.copy(at.multiplyScalar(f.R + 0.35)); ic.position.y = e * (f.len / 2 + 0.15); ic.quaternion.setFromUnitVectors(new V3(0, 1, 0), up.clone().negate()); ic.position.addScaledVector(up, -L / 2 + 0.25);
  }
  g.quaternion.setFromUnitVectors(new V3(0, 1, 0), new V3(...f.dir));
  g.position.set((f.a[0] + f.b[0]) / 2, (f.a[1] + f.b[1]) / 2, (f.a[2] + f.b[2]) / 2);
  const o = new THREE.Group(); o.add(g); return bake(o);
}
export function makeWallShard(...a) { return D.makeWallShard(...a); }
const colossusMat = new THREE.MeshLambertMaterial({ color: 0x2a2440, flatShading: true });
export function makeColossus() { const g = D.makeColossus(); g.traverse((o) => { if (!o.isMesh) return; if (o.material.isMeshBasicMaterial) { o.material.color.setRGB(2.4, 9, 7.6); o.scale.setScalar(1.25); } else { o.material = colossusMat; o.castShadow = true; } }); return g; }
export function update(t) { D.update(t); }

// ---- Ground, streamed: smoother and lighter than the player's version ---------------------------------
const CH = 96, CE = small ? 3 : 2, NN = CH / CE, RAD = small ? 3 : 4;
export class Terrain extends BaseTerrain {
  constructor(scene, art) { super(scene, art); this.far = farMesh(); scene.add(this.far); this.pool = []; farMaterial.uniforms.uHole.value = small ? 205 : 300; }
  buildChunk(ci, cj) {
    const x0 = ci * CH, z0 = cj * CH, M = NN + 3, H = new Float32Array(M * M);
    for (let j = 0; j < M; j++) for (let i = 0; i < M; i++) H[j * M + i] = height(x0 + (i - 1) * CE, z0 + (j - 1) * CE);
    const n = NN + 1, pos = new Float32Array(n * n * 3), nor = new Float32Array(n * n * 3), deep = new Float32Array(n * n);
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const o = j * n + i, m = (j + 1) * M + i + 1, x = i * CE, z = j * CE, h = H[m];
      let nx = H[m - 1] - H[m + 1], nz = H[m - M] - H[m + M]; const L = Math.hypot(nx, 2 * CE, nz);
      pos[o * 3] = x; pos[o * 3 + 1] = h; pos[o * 3 + 2] = z; nor[o * 3] = nx / L; nor[o * 3 + 1] = 2 * CE / L; nor[o * 3 + 2] = nz / L;
      const near = Math.abs(h - H[m - M]) > 1.2 || Math.abs(h - H[m + M]) > 1.2 || Math.abs(nz / L) > 0.6; deep[o] = near ? Math.max(0, baseHeight(x0 + x, z0 + z) - h) : 0;
    }
    if (!Terrain.idx) { const a = []; for (let j = 0; j < NN; j++) for (let i = 0; i < NN; i++) { const p = j * n + i, q = p + 1, r = p + n, s = r + 1; if ((i + j) & 1) a.push(p, r, q, q, r, s); else a.push(p, r, s, p, s, q); } Terrain.idx = new THREE.BufferAttribute(new Uint16Array(a), 1); }
    const g = new THREE.BufferGeometry(); g.setIndex(Terrain.idx);
    g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.BufferAttribute(nor, 3)); g.setAttribute('aDeep', new THREE.BufferAttribute(deep, 1));
    const mesh = new THREE.Mesh(g, terrainMaterial); mesh.receiveShadow = true; mesh.position.set(x0, 0, z0);
    const group = new THREE.Group(); group.add(mesh);
    const seed = (ci * 73856093) ^ (cj * 19349663), sh = new THREE.Group();
    for (let s = 0; s < 7; s++) {
      const x = x0 + hash2(seed, s, 1) * CH, z = z0 + hash2(seed, s, 2) * CH, { l, floor } = valleyFrame(x, z);
      if (Math.abs(l) < floor + 25) continue;
      const r = 2 + hash2(seed, s, 3) * 5; sh.add(this.art.makeWallShard(x, height(x, z) - 1.5, z, r, r * (2 + hash2(seed, s, 4) * 3), (seed + s) >>> 0));
    }
    if (sh.children.length) group.add(bake(sh));
    return group;
  }
  update(focus) {
    uFocus.value.copy(focus); rollMap(focus); farMaterial.uniforms.uSnap.value.set(mapI, mapJ);
    const ci = Math.floor(focus.x / CH), cj = Math.floor(focus.z / CH), want = new Set(), todo = [];
    for (let dj = -RAD; dj <= RAD; dj++) for (let di = -RAD; di <= RAD; di++) { const q = di * di + dj * dj; if (q > (RAD + 0.5) ** 2) continue; const k = this.key(ci + di, cj + dj); want.add(k); if (!this.chunks.has(k)) todo.push([q - dj * 0.6, ci + di, cj + dj, k]); }
    todo.sort((x, y) => x[0] - y[0]);
    let budget = this.rush ? 999 : 1; this.rush = false;
    for (const [, i, j, k] of todo) { if (budget-- <= 0) break; const g = this.buildChunk(i, j); this.root.add(g); this.chunks.set(k, g); }
    for (const [k, g] of this.chunks) if (!want.has(k)) { this.root.remove(g); g.traverse((o) => { if (o.geometry) o.geometry.dispose(); }); this.chunks.delete(k); }
    const had = [...this.features]; this.updateFeatures(focus);
    for (const [id, g] of had) if (!this.features.has(id)) g.traverse((o) => { if (o.geometry && o.material === solidMat || o.material === glassMat) o.geometry.dispose(); });
    this.updateTurns(focus);
  }
}

// ---- Weather and hour: each chapter picks one, and it can drift to another --------------------------------
const rgb = (h, k = 1) => { const c = new C3(h); return [c.r * k, c.g * k, c.b * k]; };
const sunAt = (az, el) => { const a = az * Math.PI / 180, e = el * Math.PI / 180; return [Math.sin(a) * Math.cos(e), Math.sin(e), Math.cos(a) * Math.cos(e)]; };
// az: 0 is straight down the mountain (ahead of the rider), 180 is behind.
export const MOODS = {
  dawn: { fog: rgb(0x8f86c0, .85), gd: .0040, glow: rgb(0xff9a78, .8), ad: .00020, sun: [12, 13], H: 34, zen: rgb(0x2c2a72, .8), bank: 12, pow: 3.6, sunC: rgb(0xffa67c, 2.15), stars: .18, amb: rgb(0x7a8ce0, .50), aur: 0, hor: rgb(0xf0a8b8, .95), cloud: .6, exp: 1.0, flakes: .35 },
  whiteout: { fog: rgb(0xa79fcb, .95), gd: .0120, glow: rgb(0xffd2c4, .5), ad: .0020, sun: [18, 26], H: 90, zen: rgb(0x8c86bd, .8), bank: 16, pow: 2.4, sunC: rgb(0xffe0d6, 1.3), stars: 0, amb: rgb(0xa9a8e6, .7), aur: 0, hor: rgb(0xb8b0d6, .9), cloud: .3, exp: 1.0, flakes: 1 },
  clear: { fog: rgb(0x9fb0e6, .8), gd: .0018, glow: rgb(0xffe2b8, .55), ad: .00009, sun: [-34, 25], H: 22, zen: rgb(0x23489c, .8), bank: 8, pow: 5, sunC: rgb(0xfff0dc, 1.5), stars: 0, amb: rgb(0x6f92ea, .50), aur: 0, hor: rgb(0x9cc0f2, .95), cloud: .8, exp: .82, flakes: .12 },
  gold: { fog: rgb(0xb783a8, .75), gd: .0030, glow: rgb(0xff8a3c, 1.1), ad: .00018, sun: [-8, 9], H: 28, zen: rgb(0x232468, .7), bank: 11, pow: 4, sunC: rgb(0xff9348, 2.7), stars: .1, amb: rgb(0x7480da, .50), aur: 0, hor: rgb(0xffa070, 1.0), cloud: 1, exp: .98, flakes: .2 },
  rose: { fog: rgb(0x9a7cb6, .72), gd: .0034, glow: rgb(0xff7f8e, .62), ad: .00019, sun: [10, 9], H: 32, zen: rgb(0x26246e, .75), bank: 12, pow: 4, sunC: rgb(0xff9a90, 2.3), stars: .4, amb: rgb(0x6472dc, .50), aur: .10, hor: rgb(0xf59ab4, .85), cloud: .8, exp: 1.0, flakes: .3 },
  storm: { fog: rgb(0x6d6c98, .7), gd: .0050, glow: rgb(0xd8b8ff, .4), ad: .0009, sun: [24, 24], H: 70, zen: rgb(0x2b2d58, .8), bank: 20, pow: 2.6, sunC: rgb(0xd6cfff, 1.5), stars: 0, amb: rgb(0x7377b8, .6), aur: 0, hor: rgb(0x807fae, .8), cloud: .9, exp: 1.04, flakes: 1 },
  aurora: { fog: rgb(0x1d2f66, .55), gd: .0026, glow: rgb(0x9fc4ff, .2), ad: .00010, sun: [-16, 30], H: 28, zen: rgb(0x060a2c, .7), bank: 9, pow: 5, sunC: rgb(0x9fbcff, .62), stars: 1, amb: rgb(0x2a46a4, .26), aur: 1, hor: rgb(0x1d3f78, .55), cloud: .15, exp: 1.12, flakes: .2 },
};
const now = {}, FL = [];
const flat = (m) => [...m.fog, m.gd, ...m.glow, m.ad, ...sunAt(...m.sun), m.H, ...m.zen, 0, 0, m.bank, m.pow, 0, ...m.sunC, m.stars, ...m.amb, m.aur, ...m.hor, m.cloud];
let from = flat(MOODS.dawn), to = from, extraF = { exp: 1, flakes: .3 }, extraT = extraF, mix = 1, mixSecs = 1;
export function mood(m, secs = 0, tweak) {
  const t = { ...(typeof m === 'string' ? MOODS[m] : m), ...tweak };
  from = Array.from({ length: 32 }, (_, i) => from[i] + (to[i] - from[i]) * smooth(mix)); extraF = { exp: extraF.exp + (extraT.exp - extraF.exp) * smooth(mix), flakes: extraF.flakes + (extraT.flakes - extraF.flakes) * smooth(mix) };
  to = flat(t); extraT = { exp: t.exp, flakes: t.flakes }; mix = secs ? 0 : 1; mixSecs = secs || 1;
}
const smooth = (x) => { x = Math.min(1, Math.max(0, x)); return x * x * (3 - 2 * x); };
export const LIGHT = { exp: 1, flakes: .3 };

export function makeAtmosphere(scene) {
  scene.fog = new THREE.FogExp2(0x9a93b8, 0.001);
  const hemi = new THREE.HemisphereLight(0xffffff, 0x2a2148, 1); scene.add(hemi);
  const sun = new THREE.DirectionalLight(0xffffff, 2); sun.castShadow = true;
  sun.shadow.mapSize.set(small ? 1024 : 2048, small ? 1024 : 2048); sun.shadow.bias = -0.0012; sun.shadow.normalBias = 0.05; sun.shadow.radius = 2.2;
  const sc = sun.shadow.camera; sc.left = sc.bottom = -52; sc.right = sc.top = 52; sc.near = 1; sc.far = 420;
  scene.add(sun, sun.target);
  const fill = new THREE.DirectionalLight(0xffffff, 1); scene.add(fill, fill.target);          // a soft light from the lens side, so he's never a black shape
  const skyMat = new THREE.ShaderMaterial({
    side: THREE.BackSide, depthWrite: false, uniforms: { uAir },
    vertexShader: 'varying vec3 vD; void main(){ vD = position; vec4 p = projectionMatrix*mat4(mat3(viewMatrix))*vec4(position,1.); gl_Position = p.xyww; }',
    fragmentShader: NOISE + AIR_GLSL + /* glsl */`
varying vec3 vD;
float ribbon(vec2 p, float t){ float w = f2(p*.55+vec2(t*.03,0.))*2.6; float l = abs(sin(p.x*.9+w*2.2+t*.05)*1.1+p.y*.45-1.2+w*.5); return exp(-l*5.); }
void main(){
  vec3 d = normalize(vD), L = uAir[2].xyz; float t = uAir[4].x, night = uAir[5].w;
  vec3 c = skyTint(d);
  // Stars and a river of them.
  if (night > .02 && d.y > -.3) {
    vec3 g = d*190., i = floor(g); float r = hsh(i); vec3 o = fract(g)-.5; float sz = hsh(i+9.);
    float st = step(.985,r)*(1.-smoothstep(.04,.05+.22*sz,length(o)))*(.35+2.4*sz*sz*sz)*(.75+.25*sin(t*3.+r*900.));
    float mw = exp(-pow(dot(d, normalize(vec3(.62,.35,-.70)))*3.4,2.)); float cl = n3(d*6.)*.6+n3(d*15.)*.4;
    c += night*(mix(vec3(.72,.82,1.),vec3(1.,.82,.66),hsh(i+3.))*st + vec3(.16,.15,.30)*mw*cl*cl*1.5)*smoothstep(-.25,.15,d.y);
    vec3 g2 = d*420., i2 = floor(g2); c += night*step(.985,hsh(i2))*mw*.35*(1.-smoothstep(.1,.5,length(fract(g2)-.5)));
  }
  // High cloud, lit from under.
  if (uAir[7].w > .01 && d.y > .015) {
    vec2 p = d.xz/(d.y+.12); vec2 q = p*vec2(.55,1.35)+vec2(t*.006,0.); float w = f2(q*.8); float k = f2(q*1.5+w*2.4);
    float m = smoothstep(.50,.80,k)*smoothstep(.015,.2,d.y)*uAir[7].w*(1.-.55*smoothstep(.5,1.,d.y));
    float s = max(dot(d,L),0.); vec3 cc = mix(uAir[7].rgb*.95, uAir[1].rgb*.9+uAir[7].rgb*.6, .35+.65*pow(s,2.))+uAir[5].rgb*.10*pow(s,8.);
    c = mix(c, cc, m*.72);
  }
  // Sun or moon.
  float s = dot(d,L); vec3 sc = uAir[5].rgb;
  if (night > .75) { float r = smoothstep(.99945,.99955,s); c = mix(c, vec3(1.5,1.55,1.65)*(.72+.28*n3(d*170.)), r); c += vec3(.35,.45,.7)*pow(max(s,0.),900.)*.8; }
  else c += sc*(smoothstep(.99955,.99975,s)*9. + pow(max(s,0.),1400.)*1.6);
  // Aurora: curtains with rays, stacked up through the height of the sky.
  if (uAir[6].w > .01 && d.y > .02) {
    vec3 a = vec3(0.); float j = hsh(vec3(gl_FragCoord.xy,1.))*.9;
    for (int i=0;i<22;i++){ float f = (float(i)+j)/22.; float h = 1.+f*1.25; vec2 p = d.xz/(d.y+.10)*h*1.05; float r = ribbon(p,t);
      float ray = .45+.55*n2(vec2(p.x*7.+p.y*3., t*.35)); float low = smoothstep(0.,.10,f)*exp(-f*2.6);
      a += r*ray*low*mix(vec3(.10,1.,.62), vec3(.62,.16,1.), smoothstep(.12,.8,f)); }
    c += a*uAir[6].w*.30*smoothstep(.02,.2,d.y);
  }
  // The fog sea reaches up the sky only as far as it lies.
  c = mix(c, airTint(d), airMuch(cameraPosition, cameraPosition + d*4200.)*smoothstep(.42,-.02,d.y));
  gl_FragColor = vec4(c,1.);
}` });
  const sky = new THREE.Mesh(new THREE.SphereGeometry(800, 32, 20), skyMat); sky.frustumCulled = false; sky.renderOrder = 50; scene.add(sky);
  const amb = new C3(), sc3 = new C3(), T = new V3(); let lt = 0;
  return {
    sun, hemi, sky, focus: new V3(),
    update(t, camPos, flip) {
      const dt = Math.min(.1, Math.max(0, t - lt)); lt = t;
      mix = Math.min(1, mix + dt / mixSecs); const e = smooth(mix);
      for (let i = 0; i < 32; i++) AIR[i] = from[i] + (to[i] - from[i]) * e;
      LIGHT.exp = extraF.exp + (extraT.exp - extraF.exp) * e; LIGHT.flakes = extraF.flakes + (extraT.flakes - extraF.flakes) * e;
      const l = Math.hypot(AIR[8], AIR[9], AIR[10]); AIR[8] /= l; AIR[9] /= l; AIR[10] /= l;
      const F = uFocus.value; const vb = baseHeightMid(F);
      this.base = this.base === undefined || Math.abs(this.base - vb) > 40 ? vb : this.base + (vb - this.base) * Math.min(1, dt * .8);
      AIR[15] = this.base; AIR[16] = t;
      if (flip > 0) { AIR[0] += .05 * flip; AIR[1] -= .03 * flip; AIR[4] += .1 * flip; }
      amb.setRGB(AIR[24], AIR[25], AIR[26]); hemi.color.copy(amb); hemi.groundColor.copy(amb).multiplyScalar(.7); hemi.intensity = 4.2; fill.color.copy(amb).lerp(sc3, .25); fill.intensity = 1.5; fill.position.copy(camPos).add(new V3(0, 6, 0)); fill.target.position.copy(uFocus.value);
      sc3.setRGB(AIR[20], AIR[21], AIR[22]); sun.color.copy(sc3); sun.intensity = 1;
      // Shadows follow the rider in whole steps so they never swim.
      T.set(Math.round(F.x / 2) * 2, Math.round(F.y / 2) * 2, Math.round(F.z / 2) * 2);
      sun.target.position.copy(T); sun.position.copy(T).add(new V3(AIR[8], AIR[9], AIR[10]).multiplyScalar(200));
      uTrackS.value.z = F.z; uTrackS.value.w = F.x;
    },
    setDensity() {},
  };
}
// The valley floor under the focus, as a height above the average slope.
function baseHeightMid(F) { const { l } = valleyFrame(F.x, F.z); return baseHeight(F.x - l, F.z) + 0.3 * F.z; }

// ---- Powder ------------------------------------------------------------------------------------
const puffFrag = /* glsl */`
varying vec4 vA; varying float vS; 
#include <common>
` + NOISE + AIR_GLSL + /* glsl */`
varying vec3 vW2; varying vec2 vQ;
void main(){ vec2 q = vQ; float r = length(q); if (r > 1.) discard;
  float n = n2(q*2.3+vS*17.)*.6+n2(q*5.+vS*9.)*.4; float a = (1.-smoothstep(.1,1.,r+(.5-n)*.9))*vA.w; if (a < .004) discard;
  vec3 V = normalize(cameraPosition-vW2), L = uAir[2].xyz;
  float back = pow(max(dot(-V,L),0.),3.); vec3 c = uAir[6].rgb*.95+uAir[5].rgb*(.24+.75*back)*(.55+.45*clamp(n*1.6-r*.3,0.,1.));
  c = mix(c, airTint(-V), airMuch(cameraPosition,vW2)); gl_FragColor = vec4(c, a); }`;
const quadGeo = new THREE.PlaneGeometry(2, 2);
class Puffs {                                             // soft lit billboards
  constructor(scene, n) {
    this.n = n; this.i = 0; const g = new THREE.InstancedBufferGeometry(); g.index = quadGeo.index; g.setAttribute('position', quadGeo.attributes.position);
    this.p = new Float32Array(n * 4); this.a = new Float32Array(n * 4); this.v = new Float32Array(n * 6);
    g.setAttribute('ip', this.bp = new THREE.InstancedBufferAttribute(this.p, 4)); g.setAttribute('ia', this.ba = new THREE.InstancedBufferAttribute(this.a, 4)); this.bp.setUsage(THREE.DynamicDrawUsage); this.ba.setUsage(THREE.DynamicDrawUsage);
    this.m = new THREE.Mesh(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uAir }, fragmentShader: puffFrag,
      vertexShader: 'attribute vec4 ip; attribute vec4 ia; varying vec4 vA; varying float vS; varying vec3 vW2; varying vec2 vQ; void main(){ vA=ia; vS=ia.y; vQ=position.xy; float c=cos(ia.x),s=sin(ia.x); vec2 q=mat2(c,s,-s,c)*position.xy; vec4 mv=viewMatrix*vec4(ip.xyz,1.); mv.xy+=q*ip.w; vW2=ip.xyz; gl_Position=projectionMatrix*mv; if(ia.w<=0.) gl_Position=vec4(2.,2.,2.,1.); }' }));
    this.m.frustumCulled = false; this.m.renderOrder = 60; scene.add(this.m);
  }
  add(x, y, z, vx, vy, vz, size, life, alpha, grow = 1.6) { const i = this.i; this.i = (i + 1) % this.n; this.p.set([x, y, z, size], i * 4); this.a.set([Math.random() * 6.28, Math.random(), alpha, 0.001], i * 4); this.v.set([vx, vy, vz, life, life, grow], i * 6); }
  step(dt) { const { p, a, v } = this; for (let i = 0; i < this.n; i++) { const o = i * 6, q = i * 4; if (v[o + 3] <= 0) { a[q + 3] = 0; continue; } v[o + 3] -= dt; const dr = Math.exp(-2.1 * dt); v[o] *= dr; v[o + 2] *= dr; v[o + 1] = v[o + 1] * dr - 3.4 * dt; p[q] += v[o] * dt; p[q + 1] += v[o + 1] * dt; p[q + 2] += v[o + 2] * dt; p[q + 3] += v[o + 5] * dt; const u = 1 - v[o + 3] / v[o + 4]; a[q + 3] = Math.max(0, a[q + 2] * Math.min(1, u * 9) * Math.max(0, 1 - u) ** 1.3); } this.bp.needsUpdate = this.ba.needsUpdate = true; }
}
let puffs = null, grains = null, flakes = null, ava = null;
class Grains {                                            // hard bright crystals thrown off the edges
  constructor(scene, n) { this.n = n; this.i = 0; this.p = new Float32Array(n * 3); this.v = new Float32Array(n * 4); this.s = new Float32Array(n); const g = new THREE.BufferGeometry(); g.setAttribute('position', this.bp = new THREE.BufferAttribute(this.p, 3)); g.setAttribute('sz', this.bs = new THREE.BufferAttribute(this.s, 1));
    this.m = new THREE.Points(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uAir, uPx: { value: 1 } }, vertexShader: 'attribute float sz; uniform float uPx; varying float vS; varying vec3 vW2; void main(){ vS=sz; vW2=position; vec4 mv=viewMatrix*vec4(position,1.); gl_Position=projectionMatrix*mv; gl_PointSize=clamp(sz*uPx/-mv.z,1.,14.); if(sz<=0.) gl_Position=vec4(2.,2.,2.,1.); }',
      fragmentShader: AIR_GLSL + 'varying float vS; varying vec3 vW2; void main(){ float r=length(gl_PointCoord-.5); if(r>.5) discard; vec3 V=normalize(cameraPosition-vW2); float b=pow(max(dot(-V,uAir[2].xyz),0.),4.); vec3 c=uAir[6].rgb+uAir[5].rgb*(.32+1.3*b); gl_FragColor=vec4(mix(c,airTint(-V),airMuch(cameraPosition,vW2)),1.-smoothstep(.2,.5,r)); }' })); this.m.frustumCulled = false; this.m.renderOrder = 61; scene.add(this.m); }
  add(x, y, z, vx, vy, vz, size, life) { const i = this.i; this.i = (i + 1) % this.n; this.p.set([x, y, z], i * 3); this.v.set([vx, vy, vz, life], i * 4); this.s[i] = size; }
  step(dt) { const { p, v, s } = this; for (let i = 0; i < this.n; i++) { const o = i * 4; if (v[o + 3] <= 0) { s[i] = 0; continue; } v[o + 3] -= dt; v[o + 1] -= 9.5 * dt; const d = Math.exp(-.8 * dt); v[o] *= d; v[o + 2] *= d; p[i * 3] += v[o] * dt; p[i * 3 + 1] += v[o + 1] * dt; p[i * 3 + 2] += v[o + 2] * dt; } this.bp.needsUpdate = this.bs.needsUpdate = true; }
}
const R = () => Math.random() - 0.5;
export const powder = {
  init(scene) {
    puffs = new Puffs(scene, small ? 260 : 620); grains = new Grains(scene, small ? 900 : 2600); ava = new Puffs(scene, small ? 300 : 820); ava.m.material = ava.m.material.clone(); ava.m.material.uniforms.uAir = uAir;
    ava.seed = Array.from({ length: ava.n }, () => ({ l: Math.random() * 2 - 1, d: Math.random() ** 1.6, y: Math.random() ** 1.7, s: Math.random(), ph: Math.random() * 6.28 }));
    const n = small ? 1200 : 3200, p = new Float32Array(n * 3); for (let i = 0; i < n * 3; i++) p[i] = Math.random();
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(p, 3));
    flakes = new THREE.Points(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uAir, uPx: { value: 1 }, uMuch: { value: .3 } },
      vertexShader: 'uniform float uPx,uMuch; varying float vA; varying vec3 vW2; uniform vec4 uAir[8]; void main(){ float t=uAir[4].x; vec3 b=vec3(70.,40.,70.); vec3 s=position*b+vec3(sin(t*.4+position.y*40.)*1.2+t*1.6,-t*(1.6+position.x*1.6),t*2.2); vec3 w=cameraPosition+mod(s-cameraPosition,b)-b*.5; vW2=w; vec4 mv=viewMatrix*vec4(w,1.); gl_Position=projectionMatrix*mv; float z=-mv.z; gl_PointSize=clamp((.035+.05*position.z)*uPx/z,1.,9.); vA=smoothstep(.4,2.,z)*(1.-smoothstep(24.,36.,z))*step(position.y,uMuch); if(vA<=0.) gl_Position=vec4(2.,2.,2.,1.); }'.replace('uniform vec4 uAir[8];', 'uniform vec4 uAir[8];'),
      fragmentShader: AIR_GLSL + 'varying float vA; varying vec3 vW2; void main(){ float r=length(gl_PointCoord-.5); vec3 V=normalize(cameraPosition-vW2); float b=pow(max(dot(-V,uAir[2].xyz),0.),5.); gl_FragColor=vec4(uAir[6].rgb*1.1+uAir[5].rgb*(.18+1.2*b),(1.-smoothstep(.1,.5,r))*vA*.75); }' }));
    flakes.frustumCulled = false; flakes.renderOrder = 62; scene.add(flakes);
  },
  // The game's own bursts (landings, crashes, wisps).
  burst(p, v, count, spread, up) { for (let i = 0; i < count; i++) { if (i % 2) puffs.add(p.x + R(), p.y + .2, p.z + R(), v.x * .35 + R() * spread * 1.4, up * (.5 + Math.random() * .8), v.z * .35 + R() * spread * 1.4, .35, 1 + Math.random(), .5, 1.5); for (let k = 0; k < 3; k++) grains.add(p.x + R() * .6, p.y + .1, p.z + R() * .6, v.x * .4 + R() * spread * 1.7, up * (.6 + Math.random() * 1.3), v.z * .4 + R() * spread * 1.7, .05 + Math.random() * .05, .7 + Math.random() * .8); } },
  // The plume off the edges, every frame he's on snow.
  ride(rider, dt, steer) {
    const on = rider.mode === 'ground' && rider.surfaceKind === 'snow', s = rider.speed; track(rider);
    if (!on || s < 3) return;
    const v = rider.vel, L = Math.hypot(v.x, v.z) || 1, rx = -v.z / L, rz = v.x / L, side = Math.sign(-rider.lean || 1), c = Math.min(1, Math.abs(rider.lean) * .55 + rider.carve * 1.2);
    this.acc = (this.acc || 0) + dt * (10 + 150 * c * Math.min(1, s / 16));
    while (this.acc > 1) { this.acc -= 1; const k = Math.random() * dt, o = 2.2 + 4.8 * c * Math.random();
      const x = rider.pos.x - v.x * k - v.x / L * .5, z = rider.pos.z - v.z * k - v.z / L * .5, y = rider.pos.y + .08;
      const px = rx * side * o + v.x * .34 + R() * 1.4, pz = rz * side * o + v.z * .34 + R() * 1.4, py = v.y * .3 + .8 + 3.6 * c * Math.random();
      grains.add(x, y, z, px * 1.15, py * 1.2, pz * 1.15, .03 + Math.random() * .05, .5 + Math.random() * .7);
      if (Math.random() < .42) puffs.add(x, y, z, px * .8, py * .75, pz * .8, .16 + .2 * c, .7 + 1.1 * Math.random(), .16 + .42 * c, 1.1 + 1.5 * c);
    }
  },
  avalanche(av, t, k, vx) {
    // When the game lets the slide go, it slows, thins and settles instead of vanishing.
    if (av) this.last = { k: av.k, front: av.front, t: av.t, speed: av.speed, fade: 1 }; else if (this.last) { const q = this.last, dt = Math.max(0, t - this.lt); q.speed *= Math.exp(-.5 * dt); q.front += q.speed * dt; q.t += dt; q.fade -= dt / 5; if (q.fade <= 0) this.last = null; }
    this.lt = t; av = this.last; ava.m.visible = !!av; if (!av) return;
    const grow = Math.min(1, av.t / 3.5); for (let i = 0; i < ava.n; i++) { const s = ava.seed[i], roll = (s.ph + t * (.35 + s.s * .4)) % 1;
      const z = av.front - s.d * 70 + Math.sin(t * 1.7 + s.ph) * 2.5 + roll * 7, x = vx(av.k, s.l * 105 * (1 - .25 * s.d), z), top = 9 + 46 * (1 - Math.abs(s.l) * .6) * smooth(s.d * 2.2 + .12) * grow;
      const h = i % 3 ? baseHeight(x, z) : height(x, z); ava.p.set([x + Math.cos(t * 1.1 + s.ph) * 2.5, h + 1.5 + s.y * top + roll * 3, z, (7 + 13 * s.s) * (.6 + .5 * grow) * (.6 + s.y * .8)], i * 4); ava.a.set([s.ph + t * .25 * (s.s - .5), s.s, 1, (i % 4 ? .8 : .95) * av.fade * Math.min(1, av.t) * Math.sin(Math.PI * Math.min(1, roll * .8 + .15))], i * 4); }
    ava.bp.needsUpdate = ava.ba.needsUpdate = true;
  },
  step(dt, camera, H) { puffs.step(dt); grains.step(dt); const px = H / (2 * Math.tan(camera.fov * Math.PI / 360)); grains.m.material.uniforms.uPx.value = px; flakes.material.uniforms.uPx.value = px; flakes.material.uniforms.uMuch.value = LIGHT.flakes; },
};

// ---- The film finish: light that blooms, shafts through the haze, and a soft grade ------------------------
export function makeRenderer(renderer, scene, camera) {
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap; renderer.autoClear = true;
  terrainMaterial.shadowSide = THREE.FrontSide;
  const opt = { type: THREE.HalfFloatType, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter };
  const main = new THREE.WebGLRenderTarget(4, 4, { ...opt, samples: 4 }), lv = []; for (let i = 0; i < 6; i++) lv.push([new THREE.WebGLRenderTarget(4, 4, { ...opt, depthBuffer: false }), new THREE.WebGLRenderTarget(4, 4, { ...opt, depthBuffer: false })]);
  const cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1), full = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)); full.frustumCulled = false; const fs = new THREE.Scene(); fs.add(full);
  const pass = (frag, u) => new THREE.ShaderMaterial({ depthTest: false, depthWrite: false, uniforms: u, vertexShader: 'varying vec2 v; void main(){ v=uv; gl_Position=vec4(position.xy,0.,1.); }', fragmentShader: 'varying vec2 v; ' + frag });
  const down = pass('uniform sampler2D t; uniform vec2 p; uniform float first; void main(){ vec3 c=vec3(0.); float w=0.; for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++){ float k=(x==0?2.:1.)*(y==0?2.:1.); vec3 s=min(texture2D(t,v+vec2(x,y)*p).rgb,vec3(24.)); if(first>.5){ float l=max(s.r,max(s.g,s.b)); k/=1.+l*.6; s*=smoothstep(.75,1.7,l); } c+=s*k; w+=k; } gl_FragColor=vec4(c/w,1.); }', { t: { value: null }, p: { value: new THREE.Vector2() }, first: { value: 0 } });
  const up = pass('uniform sampler2D t,b; uniform vec2 p; void main(){ vec3 c=vec3(0.); for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++) c+=texture2D(t,v+vec2(x,y)*p*1.1).rgb*(x==0?2.:1.)*(y==0?2.:1.); gl_FragColor=vec4(texture2D(b,v).rgb+c/16.*.92,1.); }', { t: { value: null }, b: { value: null }, p: { value: new THREE.Vector2() } });
  const rays = pass('uniform sampler2D t; uniform vec3 s; void main(){ vec2 d=(s.xy-v)*.045; vec2 q=v; vec3 c=vec3(0.); float w=1.; for(int i=0;i<20;i++){ c+=texture2D(t,q).rgb*w; w*=.93; q+=d; } gl_FragColor=vec4(c/20.*s.z,1.); }', { t: { value: null }, s: { value: new V3() } });
  const last = pass(NOISE + /* glsl */`
uniform sampler2D t,b,r; uniform vec4 g; uniform vec2 a;
vec3 film(vec3 x){ x*=.82; return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.); }
void main(){ vec2 q=v-.5; float e=dot(q,q);
  vec3 c = vec3(texture2D(t,v+q*e*.006).r, texture2D(t,v).g, texture2D(t,v-q*e*.006).b);
  c += texture2D(b,v).rgb*.085 + texture2D(r,v).rgb*.9; c *= g.x;
  c = film(c); float l = dot(c,vec3(.2126,.7152,.0722)); c = mix(vec3(l),c,1.14);
  c = mix(c, c*vec3(.93,.96,1.09)+vec3(.006,.004,.020), (1.-smoothstep(0.,.5,l))*.8);
  c *= 1.-smoothstep(.12,.62,e*vec2(a.x,1.).y)*.42;
  c = mix(c*12.92, 1.055*pow(max(c,0.),vec3(1./2.4))-.055, step(.0031308,c));
  c += (hsh(vec3(gl_FragCoord.xy,floor(g.y*24.)))-.5)*.016; gl_FragColor=vec4(c,1.); }`, { t: { value: main.texture }, b: { value: null }, r: { value: null }, g: { value: new THREE.Vector4(1, 0, 0, 0) }, a: { value: new THREE.Vector2(1, 1) } });
  const rayRT = new THREE.WebGLRenderTarget(4, 4, { ...opt, depthBuffer: false });
  let W = 0, H = 0; const sz = new THREE.Vector2(), sv = new V3();
  const draw = (m, to) => { full.material = m; renderer.setRenderTarget(to); renderer.render(fs, cam); };
  // Warm up: the track picture starts empty.
  renderer.setRenderTarget(trackRT); renderer.setClearColor(0x000000, 1); renderer.clear(); renderer.setRenderTarget(null);
  return function (t) {
    renderer.getDrawingBufferSize(sz);
    if (sz.x !== W || sz.y !== H) { W = sz.x; H = sz.y; main.setSize(W, H); lv.forEach((l, i) => { const w = Math.max(2, W >> (i + 1)), h = Math.max(2, H >> (i + 1)); l[0].setSize(w, h); l[1].setSize(w, h); }); rayRT.setSize(Math.max(2, W >> 2), Math.max(2, H >> 2)); }
    // Tracks: wipe the strip ahead (last lap's marks), then press in the new ones.
    renderer.autoClear = false; const F = uFocus.value, zf = ((F.z + 62) / TM) % 1, jump = trackWiped === null || Math.abs(F.z - trackWiped) > 12;
    if (jump) { renderer.setRenderTarget(trackRT); renderer.clear(); trackLast = [null, null]; }
    else if (F.z > trackWiped) for (const o of [0, 1, -1]) { wipeMesh.position.set(.5, ((zf + 1) % 1) + o + .03, 0); wipeMesh.scale.set(1.1, .08, 1); wipeMesh.material.color.set(0); renderer.setRenderTarget(trackRT); renderer.render(wipeScene, trackCam); }
    trackWiped = F.z;
    if (trackN) { trackGeo.attributes.position.needsUpdate = trackGeo.attributes.uvw.needsUpdate = true; trackGeo.setDrawRange(0, trackN * 6); renderer.setRenderTarget(trackRT); renderer.render(trackScene, trackCam); trackN = 0; }
    renderer.autoClear = true;
    renderer.setRenderTarget(main); renderer.render(scene, camera);
    let src = main.texture, pw = W, ph = H; lv.forEach((l, i) => { down.uniforms.t.value = src; down.uniforms.p.value.set(1 / pw, 1 / ph); down.uniforms.first.value = i ? 0 : 1; draw(down, l[0]); src = l[0].texture; pw = l[0].width; ph = l[0].height; });
    for (let i = lv.length - 2; i >= 0; i--) { const s = i === lv.length - 2 ? lv[i + 1][0] : lv[i + 1][1]; up.uniforms.t.value = s.texture; up.uniforms.b.value = lv[i][0].texture; up.uniforms.p.value.set(1 / s.width, 1 / s.height); draw(up, lv[i][1]); }
    sv.set(AIR[8], AIR[9], AIR[10]).multiplyScalar(500).add(camera.position); const ahead = sv.clone().sub(camera.position).dot(new V3(0, 0, -1).applyQuaternion(camera.quaternion)) > 0; sv.project(camera);
    const vis = ahead ? Math.max(0, 1 - Math.max(0, Math.max(Math.abs(sv.x), Math.abs(sv.y)) - .7) / .7) : 0;
    rays.uniforms.t.value = lv[1][0].texture; rays.uniforms.s.value.set(sv.x * .5 + .5, sv.y * .5 + .5, vis * .5); draw(rays, rayRT);
    last.uniforms.b.value = lv[0][1].texture; last.uniforms.r.value = rayRT.texture; last.uniforms.g.value.set(LIGHT.exp, t, 0, 0); draw(last, null);
  };
}
