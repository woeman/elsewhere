// ============================================================================
//  THE WEND, FOR THE SCREEN (watch me play only)
//  Loaded by game.js when window.Watch is on; players never see this file.
//  The same sea, height for height (sea.js, repeated below for the graphics
//  chip), drawn as real water under two moons, with mist, spray, wakes and a
//  film finish. Changes no rule of the game.
// ============================================================================
import * as THREE from 'three';
import { ART } from './art.js';
import { SCULPT, WHIRL } from './sea.js';
import { MAT } from './models.js';

const V3 = THREE.Vector3, C3 = THREE.Color;
const small = Math.min(window.innerWidth, window.innerHeight) < 500;
const smooth = (x) => { x = Math.min(1, Math.max(0, x)); return x * x * (3 - 2 * x); };

// One set of numbers every shader reads.
// 0 fog rgb, mist density · 1 glow rgb, air density · 2 moon direction, mist height · 3 zenith rgb, stars
// 4 time, bank noise, glow power, aurora · 5 moonlight rgb, cloud · 6 ambient rgb, foam · 7 horizon rgb, swell
// 8 deep rgb · 9 shallow rgb · 10 11 12 aurora colours · 13 second moon rgb
const NA = 14, AIR = new Float32Array(NA * 4), uAir = { value: AIR };
for (const k of ['basic', 'lambert', 'standard', 'physical', 'phong', 'points', 'sprite']) if (THREE.ShaderLib[k]) THREE.ShaderLib[k].uniforms.uAir = uAir;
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
const MOON2 = new V3(0.72, 0.42, 0.55).normalize();
const AIR_GLSL = /* glsl */`
uniform vec4 uAir[${NA}];
float airMuch(vec3 a, vec3 b){
  float D = distance(a,b), k = 1./uAir[2].w;
  float bank = uAir[4].y*(sin(b.x*.017+uAir[4].x*.06)+sin(b.z*.013-uAir[4].x*.05)+.6*sin((b.x+b.z)*.031+uAir[4].x*.1));
  float h0 = max(a.y,-6.), h1 = max(b.y+bank,-8.), dh = (h1-h0)*k, e0 = exp(-h0*k), e1 = exp(-h1*k);
  float avg = abs(dh) > .002 ? (e0-e1)/dh : e0;
  return 1.-exp(-D*(uAir[0].w*min(avg,3.)+uAir[1].w));
}
vec3 airTint(vec3 rd){
  float s = max(dot(rd,uAir[2].xyz),0.), s2 = max(dot(rd,vec3(${MOON2.x.toFixed(4)},${MOON2.y.toFixed(4)},${MOON2.z.toFixed(4)})),0.);
  return mix(uAir[0].rgb, uAir[7].rgb, .55*smoothstep(-.2,.12,rd.y)) + uAir[1].rgb*(pow(s,uAir[4].z)*.8+pow(s,uAir[4].z*6.)*.6) + uAir[13].rgb*pow(s2,9.)*.22;
}
vec3 skyTint(vec3 d){
  vec3 c = mix(uAir[7].rgb, uAir[3].rgb, pow(smoothstep(-.02,.62,d.y),.55));
  float s = max(dot(d,uAir[2].xyz),0.), s2 = max(dot(d,vec3(${MOON2.x.toFixed(4)},${MOON2.y.toFixed(4)},${MOON2.z.toFixed(4)})),0.);
  return c + uAir[1].rgb*(pow(s,7.)*.45*(1.-smoothstep(0.,.9,d.y)) + pow(s,60.)*.6) + uAir[13].rgb*(pow(s2,90.)*.35+pow(s2,10.)*.08);
}
`;
THREE.ShaderChunk.fog_pars_vertex = '#ifdef USE_FOG\n varying float vFogDepth; varying vec3 vFogW;\n#endif';
THREE.ShaderChunk.fog_vertex = '#ifdef USE_FOG\n vFogDepth = -mvPosition.z; vFogW = (inverse(viewMatrix) * mvPosition).xyz;\n#endif';
THREE.ShaderChunk.fog_pars_fragment = '#ifdef USE_FOG\n uniform vec3 fogColor; varying float vFogDepth; varying vec3 vFogW;\n uniform float fogDensity;\n' + AIR_GLSL + '#endif';
THREE.ShaderChunk.fog_fragment = '#ifdef USE_FOG\n gl_FragColor.rgb = mix(gl_FragColor.rgb, airTint(normalize(vFogW-cameraPosition)), airMuch(cameraPosition, vFogW));\n#endif';

// ---------------------------------------------------------------- the sea's shape, as sea.js has it
const NS = SCULPT.max, NW = 6, NR = 28;
const sA = new Float32Array(NS * 4), sB = new Float32Array(NS * 4), wh = new Float32Array(NW * 4), rk = new Float32Array(NR * 4), dirs = new Float32Array(8);
const uSea = { uSA: { value: sA }, uSB: { value: sB }, uWh: { value: wh }, uRk: { value: rk }, uDir: { value: dirs }, uT: { value: 0 }, uShip: { value: new THREE.Vector4() }, uShip2: { value: new THREE.Vector4() } };
const R1 = SCULPT.ramp, B1 = SCULPT.bowl, O1 = SCULPT.roller, S1 = SCULPT.splash, f = (x) => Number(x).toFixed(4);
const SEA_GLSL = /* glsl */`
uniform vec4 uSA[${NS}], uSB[${NS}], uWh[${NW}], uRk[${NR}]; uniform vec2 uDir[4]; uniform float uT; uniform vec4 uShip, uShip2;
float swell(vec2 p, float far){ float A = uAir[7].w; return A*(.55*sin(dot(uDir[0],p)*.11-uT*1.05) + far*(.30*sin(dot(uDir[1],p)*.20-uT*1.45+1.3) + .15*sin(dot(uDir[2],p)*.41-uT*2.1+2.1) + .06*sin(dot(uDir[3],p)*.62-uT*2.9+.4))); }
// Bent water: height, how much, and which magic.
vec3 bent(vec2 p){
  float h = 0., g = 0., k = 0.;
  for (int i=0;i<${NS};i++){ vec4 a = uSA[i], b = uSB[i]; float env = a.w; if (env <= 0.) continue; vec2 d = p-a.xy; float c = 0., H = 1.;
    if (a.z < .5) { float u = dot(d,b.xy), v = abs(-d.x*b.y+d.y*b.x); H = ${f(R1.H)}; if (u > -${f(R1.L + 1)} && u < 9. && v < ${f(R1.W / 2 + 7)}) c = H*(u <= 0. ? pow(max(0.,(u+${f(R1.L)})/${f(R1.L)}),2.2) : exp(-u*u/6.5))*(1.-smoothstep(${f(R1.W / 2)},${f(R1.W / 2 + 7)},v)); }
    else if (a.z < 1.5) { float r = length(d); H = ${f(B1.H)}; if (r < ${f(B1.R + 16)}) c = r < ${f(B1.R)} ? H*pow(r/${f(B1.R)},2.5)-.8*(1.-r/${f(B1.R)}) : H*exp(-(r-${f(B1.R)})*(r-${f(B1.R)})/30.); }
    else if (a.z < 2.5) { vec2 e = d-b.xy*${f(O1.speed)}*b.z; float u = dot(e,b.xy), v = abs(-e.x*b.y+e.y*b.x); H = ${f(O1.H)}; if (u > -45. && u < 22. && v < ${f(O1.W / 2 + 16)}) c = H*(u > 0. ? exp(-u*u/40.) : exp(-u*u/220.))*(1.-smoothstep(${f(O1.W / 2)},${f(O1.W / 2 + 16)},v)); }
    else { float r = length(d), r0 = b.z*15.; H = ${f(S1.H)}; if (abs(r-r0) < 10.) c = H*exp(-(r-r0)*(r-r0)/9.)*exp(-b.z*.45); }
    c *= env; h += c; if (a.z < 2.5 && c/H > g) { g = c/H; k = a.z; } }
  return vec3(h,g,k);
}
float pits(vec2 p){ float h = 0.; for (int i=0;i<${NW};i++){ vec4 w = uWh[i]; if (w.z <= 0.) continue; vec2 d = p-w.xy; float rr = dot(d,d); if (rr > w.z*w.z) continue; float k = 1.-sqrt(rr)/w.z; h -= ${f(WHIRL.depth)}*k*k; } return h; }
float seaH(vec2 p, float far){ return swell(p,far)+bent(p).x+pits(p); }
`;

// ---------------------------------------------------------------- wakes: a rolling picture of churned water
const WS = small ? 512 : 1024, WM = 240;
const wakeA = new THREE.WebGLRenderTarget(WS, WS, { type: THREE.HalfFloatType, depthBuffer: false, wrapS: THREE.RepeatWrapping, wrapT: THREE.RepeatWrapping, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter });
const uWake = { value: wakeA.texture };
const wakeCam = new THREE.OrthographicCamera(0, 1, 1, 0, -1, 1), fadeScene = new THREE.Scene(), wakeScene = new THREE.Scene();
const fadeMesh = new THREE.Mesh(new THREE.PlaneGeometry(2.2, 2.2), new THREE.MeshBasicMaterial({ color: 0, transparent: true, opacity: .01, depthTest: false })); fadeMesh.position.set(.5, .5, 0); fadeScene.add(fadeMesh);
const WQ = 72, wP = new Float32Array(WQ * 18), wU = new Float32Array(WQ * 18), wGeo = new THREE.BufferGeometry();
wGeo.setAttribute('position', new THREE.BufferAttribute(wP, 3)); wGeo.setAttribute('uvw', new THREE.BufferAttribute(wU, 3));
const wMesh = new THREE.Mesh(wGeo, new THREE.ShaderMaterial({ depthTest: false, depthWrite: false, transparent: true, side: THREE.DoubleSide, blending: THREE.CustomBlending, blendEquation: THREE.MaxEquation, blendSrc: THREE.OneFactor, blendDst: THREE.OneFactor,
  vertexShader: 'attribute vec3 uvw; varying vec3 v; void main(){ v=uvw; gl_Position=vec4(position.xy*2.-1.,0.,1.); }', fragmentShader: 'varying vec3 v; void main(){ float a=1.-smoothstep(.3,1.,abs(v.x)); gl_FragColor=vec4(a*v.z,0.,0.,1.); }' })); wMesh.frustumCulled = false; wakeScene.add(wMesh);
let wN = 0, wDt = 0, wFresh = true;
function churn(ax, az, bx, bz, w, k) {
  const dx = bx - ax, dz = bz - az, L = Math.hypot(dx, dz); if (L < .01 || L > 8) return; const px = -dz / L * w, pz = dx / L * w, ox = Math.floor(ax / WM), oz = Math.floor(az / WM), fx = ax / WM - ox, fz = az / WM - oz;
  for (let sx = 0; sx < 2; sx++) for (let sz = 0; sz < 2; sz++) { if ((sx && fx > .04 && fx < .96) || (sz && fz > .04 && fz < .96) || wN >= WQ) continue; const tx = sx ? (fx > .5 ? -1 : 1) : 0, tz = sz ? (fz > .5 ? -1 : 1) : 0, X = (x) => x / WM - ox + tx, Z = (z) => z / WM - oz + tz, o = wN * 18; wN++;
    [[ax - px, az - pz, -1], [ax + px, az + pz, 1], [bx + px, bz + pz, 1], [ax - px, az - pz, -1], [bx + px, bz + pz, 1], [bx - px, bz - pz, -1]].forEach((v, i) => { wP[o + i * 3] = X(v[0]); wP[o + i * 3 + 1] = Z(v[1]); wU[o + i * 3] = v[2]; wU[o + i * 3 + 2] = k; }); }
}
function wakeStep(renderer) {
  renderer.autoClear = false; renderer.setRenderTarget(wakeA); if (wFresh) { renderer.setClearColor(0, 1); renderer.clear(); wFresh = false; }
  fadeMesh.material.opacity = 1 - Math.exp(-wDt * .16); renderer.render(fadeScene, wakeCam); wDt = 0;
  if (wN) { wGeo.attributes.position.needsUpdate = wGeo.attributes.uvw.needsUpdate = true; wGeo.setDrawRange(0, wN * 6); renderer.render(wakeScene, wakeCam); wN = 0; }
}

// ---------------------------------------------------------------- water
const magic = ['ramp', 'bowl', 'roller'].map((k) => { const c = new C3(ART.magic[k]); return `vec3(${c.r.toFixed(4)},${c.g.toFixed(4)},${c.b.toFixed(4)})`; }), violet = (() => { const c = new C3(ART.magic.whirl); return `vec3(${c.r.toFixed(4)},${c.g.toFixed(4)},${c.b.toFixed(4)})`; })();
const waterMat = new THREE.ShaderMaterial({
  lights: true, uniforms: { ...THREE.UniformsUtils.clone(THREE.UniformsLib.lights), uAir, uWake, ...uSea, uC: { value: new THREE.Vector2() } },
  vertexShader: '#include <common>\n#include <shadowmap_pars_vertex>\n' + AIR_GLSL + SEA_GLSL + /* glsl */`
uniform vec2 uC; varying vec3 vW; varying vec3 vB;
void main(){ vec2 p = position.xz+uC; float r = length(position.xz), far = 1.-smoothstep(180.,520.,r); vec3 b = bent(p); float h = swell(p,far)*(1.-smoothstep(700.,1600.,r)) + b.x + pits(p); vB = vec3(b.yz, far);
  vec3 transformedNormal = mat3(viewMatrix)*vec3(0.,1.,0.); vec4 worldPosition = vec4(p.x,h,p.y,1.); vW = worldPosition.xyz; gl_Position = projectionMatrix*viewMatrix*worldPosition;
  #include <shadowmap_vertex>
}`,
  fragmentShader: '#include <common>\n#include <packing>\n#include <lights_pars_begin>\n#include <shadowmap_pars_fragment>\n' + NOISE + AIR_GLSL + SEA_GLSL + /* glsl */`
uniform sampler2D uWake; varying vec3 vW; varying vec3 vB;
float lace(vec2 p){ float a = n2(p), b = n2(p*2.1+a*1.7); return pow(1.-abs(2.*b-1.),3.)*.7+.3*n2(p*5.3); }
void main(){
  { vec2 d = vW.xz-uShip.xy; if (length(vec2((d.x*uShip.w-d.y*uShip.z)/2.75,dot(d,uShip.zw)/11.4)) < .86) discard; }        // no sea inside the hull
  vec3 tc = cameraPosition-vW; float D = length(tc); vec3 V = tc/D, L = uAir[2].xyz; float t = uT, A = uAir[7].w; vec2 p = vW.xz;
  float e = .28+D*.006, far = vB.z; float h0 = seaH(p,far), hx = seaH(p+vec2(e,0.),far), hz = seaH(p+vec2(0.,e),far); vec2 g = vec2(hx-h0,hz-h0)/e*(1.-smoothstep(600.,1500.,D));
  // Ripples on the swell, three sizes, drifting.
  float a1 = 1.-smoothstep(18.,70.,D), a2 = 1.-smoothstep(50.,190.,D), a3 = 1.-smoothstep(120.,520.,D); vec2 q; float o, s;
  q = p*.42+uDir[0]*-t*.55; s = .3; o = n2(q); g += vec2(n2(q+vec2(s,0.))-o, n2(q+vec2(0.,s))-o)/s*.20*a3*(.22+.6*A);
  q = p*1.25+uDir[1]*-t*1.1+4.; o = n2(q); g += vec2(n2(q+vec2(s,0.))-o, n2(q+vec2(0.,s))-o)/s*.16*a2*(.22+.6*A);
  q = p*3.9+uDir[2]*-t*1.9+9.; o = n2(q); g += vec2(n2(q+vec2(s,0.))-o, n2(q+vec2(0.,s))-o)/s*.10*a1;
  vec3 N = normalize(vec3(-g.x,1.,-g.y)); if (dot(N,V) < .02) N = normalize(N+V*(.04-dot(N,V)));
  float sh = 1.;
  #if defined(USE_SHADOWMAP) && NUM_DIR_LIGHT_SHADOWS > 0
    sh = getShadow(directionalShadowMap[0], directionalLightShadows[0].shadowMapSize, 1., directionalLightShadows[0].shadowBias, directionalLightShadows[0].shadowRadius, vDirectionalShadowCoord[0]);
  #endif
  vec3 sun = uAir[5].rgb, amb = uAir[6].rgb, deep = uAir[8].rgb, shal = uAir[9].rgb;
  float lift = clamp((h0+A)/(2.6*A),0.,1.), nv = max(dot(N,V),0.), F = .02+.98*pow(1.-nv,5.);
  float back = pow(max(dot(-V,normalize(L+vec3(0.,-.25,0.))),0.),2.);
  vec3 body = mix(deep, shal, lift*lift*.55+.12*nv)*(amb*1.6+sun*.22*max(L.y,0.));
  body += shal*sun*(back*1.1+.10)*smoothstep(.45,1.,lift)*(.4+.6*sh);                       // light through the crests
  vec3 R = reflect(-V,N); R.y = abs(R.y); vec3 sky = skyTint(normalize(vec3(R.x,R.y+.02,R.z)));
  float az = atan(R.z,R.x); sky += uAir[4].w*(uAir[10].rgb*pow(.5+.5*sin(az*3.+t*.05+sin(az*7.+t*.11)*.8),3.)+uAir[12].rgb*.4*pow(.5+.5*sin(az*2.-t*.04),4.))*.16*smoothstep(.1,.35,R.y)*smoothstep(.95,.5,R.y);
  vec3 c = mix(body, sky, F*.92);
  // The moon road.
  vec3 Hv = normalize(V+L); float rough = mix(420.,46.,smoothstep(20.,400.,D)), nh = max(dot(N,Hv),0.); c += sun*(pow(nh,rough)*5.+pow(nh,rough*.16)*.16)*(.3+.7*sh);
  vec3 L2 = vec3(${MOON2.x.toFixed(4)},${MOON2.y.toFixed(4)},${MOON2.z.toFixed(4)}); nh = max(dot(N,normalize(V+L2)),0.); c += uAir[13].rgb*(pow(nh,rough)*1.7+pow(nh,rough*.2)*.05);
  // Foam: crests, wakes, the maelstrom's arms, and round every rock.
  float ln = D < 260. ? lace(p*.55+uDir[0]*-t*.25) : .4, ln2 = D < 90. ? lace(p*1.9-t*.12) : .4; float fm = 0.;
  float crest = clamp((h0-.72*A)/(.75*A),0.,1.)*(1.-vB.x); fm += crest*smoothstep(.35,.95,ln+crest*.35)*uAir[6].w*far;
  float wk = texture(uWake, p/${f(WM)}).r*step(D,${f(WM * .48)}); fm += smoothstep(.12,.85,wk*(.45+ln*.7+ln2*.45))*.95;
  { vec2 d = p-uShip.xy; float u = -dot(d,uShip.zw), v = abs(d.x*uShip.w-d.y*uShip.z), sp = uShip2.x; float arm = exp(-pow((v-1.6-max(u+8.,0.)*.27)/(.5+max(u,0.)*.045),2.))*smoothstep(-10.,-6.,u)*(1.-smoothstep(20.,62.,u))*sp; fm += arm*smoothstep(.25,.9,ln2*.6+ln*.6)*.8;
    fm += exp(-pow((length(vec2(v/2.9,u/11.8))-1.)*4.5,2.))*(.25+sp*.55)*ln2; }
  vec3 mg = vec3(0.);
  for (int i=0;i<${NW};i++){ vec4 w = uWh[i]; if (w.z <= 0.) continue; vec2 d = p-w.xy; float r = length(d); if (r > w.z*1.5) continue; float k = 1.-r/w.z, sp = 4.*atan(d.y,d.x)+r*.34+log(max(r,1.))*3.-t*2.6; float arm = pow(.5+.5*sin(sp),3.), k0 = smoothstep(-.4,.15,k);
    fm += arm*k0*(.35+.65*ln2)*1.05*smoothstep(1.,.75,k)+.5*pow(.5+.5*sin(sp*2.+1.),6.)*k0*ln; c = mix(c, c*.35, clamp(k,0.,1.)*.8); mg += ${violet}*(pow(max(k,0.),3.)*1.6+arm*max(k,0.)*.35); }
  for (int i=0;i<${NR};i++){ vec4 r = uRk[i]; if (r.z <= 0.) continue; float d = distance(p,r.xy)-r.z; if (d > 9. || d < -8.) continue; float an = n2(vec2(atan(p.y-r.y,p.x-r.x)*r.z*.35,r.x)); d += (an-.5)*4.; c = mix(c, mix(c,shal*(amb*2.+sun*.35),.7), (1.-smoothstep(0.,7.,d))*.55); fm += (1.-smoothstep(-.2,1.6,d))*.9+pow(.5+.5*sin(d*1.5+t*.9+an*3.),4.)*(1.-smoothstep(1.,7.,d))*(.3+.7*ln); }
  fm = clamp(fm,0.,1.); vec3 foam = vec3(.86,.88,.95)*(amb*1.5+sun*(.42*max(dot(N,L),0.)+.35*back+.12)*(.35+.65*sh)); c = mix(c, foam, fm*.92);
  // Where he has bent the sea, contour lines of light run up it.
  if (vB.x > .02) { vec3 m = vB.y < .5 ? ${magic[0]} : vB.y < 1.5 ? ${magic[1]} : ${magic[2]}; float l = fract(h0*1.35-t*.55), ln3 = smoothstep(.0,.05,l)*(1.-smoothstep(.05,.42,l)); float gk = smoothstep(.02,.5,vB.x);
    c = mix(c, c*.55+m*.16, gk*.7); mg += m*gk*(ln3*.55+pow(vB.x,3.)*.8*(.6+.4*ln2)+F*.4)*(vB.y > 1.5 ? vec3(.42,.36,.55) : vec3(1.)); }
  c += mg;
  c = mix(c, airTint(-V), airMuch(cameraPosition,vW)); gl_FragColor = vec4(c,1.);
}` });
function waterMesh() {
  const S = small ? 160 : 260, Rn = small ? 150 : 230, pos = new Float32Array((Rn * S + 1) * 3), idx = []; let r = .7; const g = Math.pow(4200 / .7, 1 / (Rn - 1));
  for (let i = 0; i < Rn; i++) { for (let j = 0; j < S; j++) { const a = (j + (i & 1) * .5) / S * Math.PI * 2, o = (i * S + j + 1) * 3; pos[o] = Math.cos(a) * r; pos[o + 2] = Math.sin(a) * r; } r *= g; }
  for (let j = 0; j < S; j++) idx.push(0, 1 + (j + 1) % S, 1 + j);
  for (let i = 0; i < Rn - 1; i++) for (let j = 0; j < S; j++) { const a = i * S + j + 1, b = i * S + (j + 1) % S + 1, c = a + S, d = b + S; if (i & 1) idx.push(a, b, d, a, d, c); else idx.push(a, b, c, b, d, c); }
  const G = new THREE.BufferGeometry(); G.setAttribute('position', new THREE.BufferAttribute(pos, 3)); G.setIndex(idx); const m = new THREE.Mesh(G, waterMat); m.frustumCulled = false; m.receiveShadow = true; return m;
}

// ---------------------------------------------------------------- sky
const skyMat = new THREE.ShaderMaterial({ side: THREE.BackSide, depthWrite: false, uniforms: { uAir },
  vertexShader: 'varying vec3 vD; void main(){ vD = position; vec4 p = projectionMatrix*mat4(mat3(viewMatrix))*vec4(position,1.); gl_Position = p.xyww; }',
  fragmentShader: NOISE + AIR_GLSL + /* glsl */`
varying vec3 vD;
vec4 moon(vec3 d, vec3 L, float r, vec3 col, vec3 lit){ float a = acos(clamp(dot(d,L),-1.,1.))/r; if (a > 1.02) return vec4(0.); vec3 u = normalize(cross(vec3(0.,1.,0.),L)), v = cross(L,u); vec2 q = vec2(dot(d,u),dot(d,v))/r; float z = sqrt(max(0.,1.-dot(q,q))); vec3 n = vec3(q,z);
  float cr = n3(n*2.6+L*7.)*.55+n3(n*6.5+3.)*.3+n3(n*15.)*.15; float day = smoothstep(-.12,.75,dot(n,lit)); return vec4(col*(.42+.78*smoothstep(.3,.72,cr))*(.10+.95*day), 1.-smoothstep(.985,1.015,a)); }
void main(){
  vec3 d = normalize(vD), L = uAir[2].xyz; float t = uAir[4].x; vec3 c = skyTint(d);
  if (uAir[3].w > .01 && d.y > 0.) { vec3 g = d*200., i = floor(g); float r = hsh(i), sz = hsh(i+9.); vec3 o = fract(g)-.5; float st = step(.984,r)*(1.-smoothstep(.04,.05+.24*sz,length(o)))*(.35+2.6*sz*sz*sz)*(.7+.3*sin(t*3.+r*900.));
    float mw = exp(-pow(dot(d,normalize(vec3(.75,.30,-.55)))*3.2,2.)), cl = n3(d*6.)*.6+n3(d*15.)*.4; c += uAir[3].w*(mix(vec3(.75,.85,1.),vec3(1.,.8,.7),hsh(i+3.))*st+mix(uAir[10].rgb,uAir[12].rgb,cl)*mw*cl*cl*.45)*smoothstep(.02,.25,d.y); }
  if (uAir[4].w > .01 && d.y > .02) { vec3 a = vec3(0.); float j = hsh(vec3(gl_FragCoord.xy,1.))*.9;
    for (int i=0;i<20;i++){ float f = (float(i)+j)/20., h = 1.+f*1.3; vec2 p = d.xz/(d.y+.11)*h*1.05; float w = f2(p*.5+vec2(t*.03,0.))*2.6, l = abs(sin(p.x*.85+w*2.2+t*.05)*1.1+p.y*.5-1.+w*.5); float r = exp(-l*4.6)*(.45+.55*n2(vec2(p.x*7.+p.y*3.,t*.35)))*smoothstep(0.,.1,f)*exp(-f*2.5); a += r*mix(mix(uAir[10].rgb,uAir[11].rgb,smoothstep(.08,.5,f)),uAir[12].rgb,smoothstep(.45,1.,f)); }
    c += a*uAir[4].w*.27*smoothstep(.03,.22,d.y); }
  vec4 m = moon(d, L, .062, uAir[5].rgb*1.15, normalize(vec3(-.55,.35,.62))); c = mix(c,m.rgb,m.a);
  m = moon(d, vec3(${MOON2.x.toFixed(4)},${MOON2.y.toFixed(4)},${MOON2.z.toFixed(4)}), .026, uAir[13].rgb*1.5, normalize(vec3(-.7,.1,.45))); c = mix(c,m.rgb,m.a);
  if (uAir[5].w > .01 && d.y > .0) { vec2 p = d.xz/(d.y+.10), q = p*vec2(.42,.95)+vec2(t*.008,t*.003); float w = f2(q*.8), k = f2(q*1.35+w*2.6), k2 = f2(q*1.35+w*2.6+L.xz*.22);
    float a = smoothstep(.44,.80,k)*smoothstep(.0,.14,d.y)*uAir[5].w; float s = max(dot(d,L),0.), rim = clamp((k-k2)*3.2+.45,0.,1.); vec3 cc = mix(uAir[0].rgb*.55+uAir[7].rgb*.30, uAir[7].rgb*.8+uAir[1].rgb*(.35+1.5*pow(s,3.)), rim*(.45+.55*pow(s,1.5))); c = mix(c,cc,a*.88); }
  c = mix(c, airTint(d), airMuch(cameraPosition, cameraPosition+d*3600.)*smoothstep(.34,-.02,d.y)); gl_FragColor = vec4(c,1.);
}` });

// ---------------------------------------------------------------- hours and weathers of the three seas
const rgb = (h, k = 1) => { const c = new C3(h); return [c.r * k, c.g * k, c.b * k]; };
const at = (az, el) => { const a = az * Math.PI / 180, e = el * Math.PI / 180; return [Math.sin(a) * Math.cos(e), Math.sin(e), Math.cos(a) * Math.cos(e)]; };
export const MOODS = {
  // the Wend: magenta dusk, a peach moon low over teal water
  wend: { fog: rgb(0x5e4a92, .55), gd: .0024, glow: rgb(0xffa070, .72), ad: .0005, sun: [-36, 12], H: 15, zen: rgb(0x1a1466, .9), stars: .8, bank: 4, pow: 5, aur: .5, sunC: rgb(0xffc49a, 2.2), cloud: 1, amb: rgb(0x7480dc, .40), foam: .75, hor: rgb(0xe8889a, .62), deep: rgb(0x0a3f66, .8), shal: rgb(0x1fc4c0, .9), au: [rgb(0x3ff2c0), rgb(0xff4fd8), rgb(0x8a5bff)], m2: rgb(0x7ff6ff, 1), exp: 1.0 },
  deepnight: { fog: rgb(0x1f2560, .55), gd: .0022, glow: rgb(0xbcd0ff, .32), ad: .0005, sun: [-30, 24], H: 14, zen: rgb(0x050628, .9), stars: 1.2, bank: 4, pow: 6, aur: 1.15, sunC: rgb(0xd8e4ff, 1.4), cloud: .25, amb: rgb(0x3a4cc0, .34), foam: .7, hor: rgb(0x3a3f9c, .5), deep: rgb(0x08264e, .8), shal: rgb(0x18a0b4, .8), au: [rgb(0x2ff2b0), rgb(0x8a5bff), rgb(0xff4fd8)], m2: rgb(0x7ff6ff, 1.1), exp: 1.15 },
  // the Hush: silver, lilac, glass
  hush: { fog: rgb(0x9a96c8, .66), gd: .0062, glow: rgb(0xfff0e0, .5), ad: .0009, sun: [-24, 16], H: 11, zen: rgb(0x3a4488, .85), stars: .3, bank: 3, pow: 5, aur: .18, sunC: rgb(0xfff0e4, 1.9), cloud: .55, amb: rgb(0x8d92dc, .46), foam: .25, hor: rgb(0xe6cdf2, .82), deep: rgb(0x24406e, .8), shal: rgb(0x7fb8d8, .8), au: [rgb(0xb0fff0), rgb(0xd8c8ff), rgb(0x9ab8ff)], m2: rgb(0xd0b0ff, .9), exp: .95 },
  gold: { fog: rgb(0xb8788a, .7), gd: .0036, glow: rgb(0xffa050, 1.25), ad: .0006, sun: [-20, 7], H: 13, zen: rgb(0x2a3a86, .8), stars: .25, bank: 4, pow: 4.5, aur: .1, sunC: rgb(0xffb468, 3.0), cloud: 1, amb: rgb(0x7c84d8, .46), foam: .5, hor: rgb(0xffa878, 1.0), deep: rgb(0x123f68, .85), shal: rgb(0x2fb6b0, .9), au: [rgb(0xb0fff0), rgb(0xffc8a0), rgb(0x9ab8ff)], m2: rgb(0xffd0b0, .8), exp: .96 },
  // the Brine: ember light under a black lid
  brine: { fog: rgb(0x4c2834, .5), gd: .0030, glow: rgb(0xff6a30, .85), ad: .0007, sun: [-40, 10], H: 20, zen: rgb(0x120a1c, .9), stars: .15, bank: 7, pow: 5, aur: .30, sunC: rgb(0xff8a52, 2.3), cloud: 1.1, amb: rgb(0x6c6690, .40), foam: 1, hor: rgb(0xb84a34, .55), deep: rgb(0x0b2a2c, .9), shal: rgb(0x2f9a74, .85), au: [rgb(0xff3a3a), rgb(0xffb02a), rgb(0xff4fd8)], m2: rgb(0xffd25a, .7), exp: 1.1 },
};
const flat = (m) => [...m.fog, m.gd, ...m.glow, m.ad, ...at(...m.sun), m.H, ...m.zen, m.stars, 0, m.bank, m.pow, m.aur, ...m.sunC, m.cloud, ...m.amb, m.foam, ...m.hor, 0, ...m.deep, 0, ...m.shal, 0, ...m.au[0], 0, ...m.au[1], 0, ...m.au[2], 0, ...m.m2, 0];
let from = flat(MOODS.wend), to = from, e0 = 1, e1 = 1, mix = 1, mixSecs = 1; const LIGHT = { exp: 1 };
export function mood(m, secs = 0, tweak) { const t = { ...(typeof m === 'string' ? MOODS[m] : m), ...tweak }, k = smooth(mix); from = from.map((v, i) => v + (to[i] - v) * k); e0 += (e1 - e0) * k; to = flat(t); e1 = t.exp; mix = secs ? 0 : 1; mixSecs = secs || 1; }

// ---------------------------------------------------------------- the solid world: lit, shadowed, wet at the waterline
function dress(m) {
  const was = m.onBeforeCompile;
  m.onBeforeCompile = (sh) => { was && was(sh); sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vWp;').replace('#include <fog_vertex>', '#include <fog_vertex>\nvWp = (inverse(viewMatrix)*mvPosition).xyz;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vWp;\n' + NOISE).replace('#include <color_fragment>', '#include <color_fragment>\n { float g = n3(vWp*.9)*.5+n3(vWp*2.7)*.3+n3(vWp*.21)*.4; float mossy = smoothstep(.02,.18,diffuseColor.g-max(diffuseColor.r,diffuseColor.b*.8)); diffuseColor.rgb = mix(diffuseColor.rgb*(.62+.62*g), diffuseColor.rgb*vec3(.55,.42,.48)*(.35+1.3*n3(vWp*1.7)*n3(vWp*.5+3.)*2.), mossy); float wet = 1.-smoothstep(.2,2.2,vWp.y+(n3(vWp*.6)-.5)*1.6); diffuseColor.rgb *= 1.-.5*wet*step(vWp.y,3.); }')
      .replace('#include <fog_fragment>', '{ vec3 V = normalize(cameraPosition-vWp); vec3 wn = normalize(cross(dFdx(vWp),dFdy(vWp))); float fr = pow(1.-abs(dot(wn,V)),3.); gl_FragColor.rgb += skyTint(vec3(-V.x,abs(V.y)+.15,-V.z))*fr*.13+uAir[5].rgb*pow(max(dot(-V,uAir[2].xyz),0.),4.)*fr*.35; }\n#include <fog_fragment>'); };
  const key = m.customProgramCacheKey ? m.customProgramCacheKey() : ''; m.customProgramCacheKey = () => 'tv' + key; m.needsUpdate = true;
}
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
class Grains {                                            // hard bright crystals thrown off the edges
  constructor(scene, n) { this.n = n; this.i = 0; this.p = new Float32Array(n * 3); this.v = new Float32Array(n * 4); this.s = new Float32Array(n); const g = new THREE.BufferGeometry(); g.setAttribute('position', this.bp = new THREE.BufferAttribute(this.p, 3)); g.setAttribute('sz', this.bs = new THREE.BufferAttribute(this.s, 1));
    this.m = new THREE.Points(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uAir, uPx: { value: 1 } }, vertexShader: 'attribute float sz; uniform float uPx; varying float vS; varying vec3 vW2; void main(){ vS=sz; vW2=position; vec4 mv=viewMatrix*vec4(position,1.); gl_Position=projectionMatrix*mv; gl_PointSize=clamp(sz*uPx/-mv.z,1.,14.); if(sz<=0.) gl_Position=vec4(2.,2.,2.,1.); }',
      fragmentShader: AIR_GLSL + 'varying float vS; varying vec3 vW2; void main(){ float r=length(gl_PointCoord-.5); if(r>.5) discard; vec3 V=normalize(cameraPosition-vW2); float b=pow(max(dot(-V,uAir[2].xyz),0.),4.); vec3 c=uAir[6].rgb+uAir[5].rgb*(.32+1.3*b); gl_FragColor=vec4(mix(c,airTint(-V),airMuch(cameraPosition,vW2)),1.-smoothstep(.2,.5,r)); }' })); this.m.frustumCulled = false; this.m.renderOrder = 61; scene.add(this.m); }
  add(x, y, z, vx, vy, vz, size, life) { const i = this.i; this.i = (i + 1) % this.n; this.p.set([x, y, z], i * 3); this.v.set([vx, vy, vz, life], i * 4); this.s[i] = size; }
  step(dt) { const { p, v, s } = this; for (let i = 0; i < this.n; i++) { const o = i * 4; if (v[o + 3] <= 0) { s[i] = 0; continue; } v[o + 3] -= dt; v[o + 1] -= 9.5 * dt; const d = Math.exp(-.8 * dt); v[o] *= d; v[o + 2] *= d; p[i * 3] += v[o] * dt; p[i * 3 + 1] += v[o + 1] * dt; p[i * 3 + 2] += v[o + 2] * dt; } this.bp.needsUpdate = this.bs.needsUpdate = true; }
}

// ---------------------------------------------------------------- putting it all in
let puffs, grains, water, sky, sun, hemi, fill, shipWas = null, surfWas = null, lt = 0;
const Rr = () => Math.random() - .5;
export function init(scene, renderer, lights) {
  sun = lights.sun; hemi = lights.hemi; water = waterMesh(); scene.add(water); sky = new THREE.Mesh(new THREE.SphereGeometry(900, 32, 20), skyMat); sky.frustumCulled = false; sky.renderOrder = 50; scene.add(sky);
  puffs = new Puffs(scene, small ? 300 : 900); grains = new Grains(scene, small ? 900 : 3000); dress(MAT.lit); dress(MAT.litDouble);
  sun.castShadow = true; sun.shadow.mapSize.set(small ? 1024 : 2048, small ? 1024 : 2048); sun.shadow.bias = -.0015; sun.shadow.normalBias = .06; const c = sun.shadow.camera; c.left = c.bottom = -70; c.right = c.top = 70; c.near = 1; c.far = 500;
  fill = new THREE.DirectionalLight(0xffffff, 1); scene.add(fill, fill.target);
}
export function shadows(o) { o.traverse((m) => { if (m.isMesh && (m.material === MAT.lit || m.material === MAT.litDouble)) { m.castShadow = true; m.receiveShadow = true; } }); }
export const jump = () => { shipWas = surfWas = null; wFresh = true; puffs.v.fill(0); grains.v.fill(0); };
// Water thrown about: a cloud, and hard bright drops.
export function splash(x, y, z, n, speed, up = 1, life = 1.2) {
  const huge = n >= 100 ? 2 : n >= 50 && speed > 9 ? 1 : 0, wide = [.5, 3.2, 6.5][huge], k = [Math.min(1.6, .4 + speed * .1), 1.5, 2.1][huge], drops = [n, n * 3, n * 4][huge], clouds = [n / 3, 34, 90][huge];
  for (let i = 0; i < drops; i++) { const a = Math.random() * 6.283, o = Math.sqrt(Math.random()), s = speed * (.2 + .8 * o) * (huge ? .7 : 1); grains.add(x + Math.cos(a) * o * wide, y, z + Math.sin(a) * o * wide, Math.cos(a) * s, (.35 + Math.random() * 1.1) * speed * up * (1.35 - .6 * o), Math.sin(a) * s, .05 + .05 * huge * Math.random(), life * (.8 + Math.random() * .8)); }
  // Clouds go up in fingers, not a ball.
  for (let i = 0; i < clouds; i++) { const f = i % (huge ? 11 : 5), a = f * 2.4 + x, o = .35 + .65 * ((f * .37) % 1), h = Math.random(); puffs.add(x + Math.cos(a) * o * wide + Rr() * k * .7, y + h * k, z + Math.sin(a) * o * wide + Rr() * k * .7, Math.cos(a) * o * speed * .42, h * (1.2 - .5 * o) * speed * up * 1.7, Math.sin(a) * o * speed * .42, k * (.35 + .5 * Math.random()), life * (.7 + .9 * Math.random()), huge ? .42 : .5, k * .85); }
}
const cA = new C3(), cS = new C3();
export function update(dt, t, st) {
  mix = Math.min(1, mix + dt / mixSecs); const e = smooth(mix); for (let i = 0; i < AIR.length; i++) AIR[i] = from[i] + (to[i] - from[i]) * e; LIGHT.exp = e0 + (e1 - e0) * e;
  const l = Math.hypot(AIR[8], AIR[9], AIR[10]); AIR[8] /= l; AIR[9] /= l; AIR[10] /= l; AIR[16] = t; const { sea, world, ship, surfer, mode, cam, focus } = st; AIR[31] = sea.A;
  dirs.set([sea.x1, sea.z1, sea.x2, sea.z2, sea.x3, sea.z3, sea.x4, sea.z4]); uSea.uT.value = t; waterMat.uniforms.uC.value.set(cam.x, cam.z);
  sA.fill(0); sea.sculpts.forEach((s, i) => { if (i < NS) { sA.set([s.x, s.z, s.kindIndex, s.env], i * 4); sB.set([s.dx, s.dz, t - s.born, 0], i * 4); } });
  wh.fill(0); sea.whirls.map((w) => [Math.hypot(w.x - focus.x, w.z - focus.z), w]).sort((a, b) => a[0] - b[0]).slice(0, NW).forEach(([, w], i) => wh.set([w.x, w.z, w.r, 0], i * 4));
  rk.fill(0); world.rocks.map((r) => [Math.hypot(r.x - cam.x, r.z - cam.z) - r.r, r]).sort((a, b) => a[0] - b[0]).slice(0, NR).forEach(([, r], i) => rk.set([r.x, r.z, r.r, 0], i * 4));
  const fx = Math.sin(ship.yaw), fz = Math.cos(ship.yaw); uSea.uShip.value.set(ship.x, ship.z, fx, fz); uSea.uShip2.value.set(Math.min(1.3, Math.abs(ship.speed) / 18), 0, 0, 0);
  cA.setRGB(AIR[24], AIR[25], AIR[26]); cS.setRGB(AIR[20], AIR[21], AIR[22]); hemi.color.copy(cA).multiplyScalar(1.6); hemi.groundColor.setRGB(AIR[36], AIR[37], AIR[38]).lerp(cA, .3); hemi.intensity = 1.7; sun.color.copy(cS); sun.intensity = 1.5;
  const T = new V3(Math.round(focus.x / 2) * 2, 2, Math.round(focus.z / 2) * 2); sun.target.position.copy(T); sun.position.copy(T).add(new V3(AIR[8], AIR[9], AIR[10]).multiplyScalar(220));
  fill.color.copy(cA).lerp(cS, .35); fill.intensity = .8; fill.position.copy(cam).add(new V3(0, 8, 0)); fill.target.position.copy(focus);
  // Wakes and the spray off bow and rail.
  wDt += dt; const sx = ship.x - fx * 9, sz = ship.z - fz * 9; if (shipWas) churn(shipWas[0], shipWas[1], sx, sz, 2.6, Math.min(1, Math.abs(ship.speed) / 12)); shipWas = [sx, sz];
  const v = Math.max(0, ship.speed - 5) / 14; this_acc += dt * 60 * v; while (this_acc > 1) { this_acc--; const s = Math.random() < .5 ? -1 : 1, bx = ship.x + fx * 10.5 + fz * s * 1.1, bz = ship.z + fz * 10.5 - fx * s * 1.1, by = sea.sample(bx, bz) + .25; const o = 2 + 3.5 * v * Math.random(), u = 1.6 + 3.2 * v * Math.random();
    grains.add(bx, by, bz, fz * s * o + fx * ship.speed * .55, u, -fx * s * o + fz * ship.speed * .55, .06, .8 + Math.random() * .5); if (Math.random() < .35) puffs.add(bx, by, bz, fz * s * o * .8 + fx * ship.speed * .5, u * .8, -fx * s * o * .8 + fz * ship.speed * .5, .4, 1.2 + Math.random(), .28 * Math.min(1, v), 1.5); }
  if (mode === 'surf') { const p = [surfer.x, surfer.z], sp = Math.hypot(surfer.vx, surfer.vz), turn = st.steer || 0; if (!surfer.air) { if (surfWas) churn(surfWas[0], surfWas[1], p[0], p[1], .55 + Math.abs(turn) * .5, Math.min(1, sp / 11)); surfWas = p; const hx = surfer.vx / (sp || 1), hz = surfer.vz / (sp || 1); s_acc += dt * sp * (1.6 + 7 * Math.abs(turn));
      while (s_acc > 1) { s_acc--; const s = turn > 0 ? 1 : turn < 0 ? -1 : Math.random() < .5 ? 1 : -1, o = (1.5 + 5 * Math.abs(turn)) * Math.random(), u = 1.2 + (1.2 + 3.6 * Math.abs(turn)) * Math.random(); grains.add(p[0] - hx * .6, surfer.y + .15, p[1] - hz * .6, hz * s * o + surfer.vx * .3, u, -hx * s * o + surfer.vz * .3, .045, .6 + Math.random() * .5); if (Math.random() < .28) puffs.add(p[0] - hx * .6, surfer.y + .2, p[1] - hz * .6, hz * s * o * .7 + surfer.vx * .3, u * .8, -hx * s * o * .7 + surfer.vz * .3, .22, .8 + Math.random() * .7, .16 + .34 * Math.abs(turn), 1.2); } } else surfWas = null; } else surfWas = null;
  puffs.step(dt); grains.step(dt); const px = st.h / (2 * Math.tan(st.fov * Math.PI / 360)); grains.m.material.uniforms.uPx.value = px;
}
let this_acc = 0, s_acc = 0;

// ---------------------------------------------------------------- the film finish
export function makeRenderer(renderer, scene, camera) {
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap; renderer.autoClear = true;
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
  return function (t) {
    renderer.getDrawingBufferSize(sz);
    if (sz.x !== W || sz.y !== H) { W = sz.x; H = sz.y; main.setSize(W, H); lv.forEach((l, i) => { const w = Math.max(2, W >> (i + 1)), h = Math.max(2, H >> (i + 1)); l[0].setSize(w, h); l[1].setSize(w, h); }); rayRT.setSize(Math.max(2, W >> 2), Math.max(2, H >> 2)); }
    wakeStep(renderer);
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
