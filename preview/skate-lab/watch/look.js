// Skate Lab, the film version: light, sky, stone. Shared shader pieces and the moods of the day.
import * as THREE from '../../pale-ski/vendor/three.module.min.js';

export const V = (x, y, z) => new THREE.Vector3(-x, y, z);      // the game's +x is the skater's right
const c3 = h => new THREE.Color(h);

// ------------------------------------------------------------------ moods
const dir = (az, el) => { az *= Math.PI / 180; el *= Math.PI / 180; return V(Math.cos(el) * Math.cos(az), Math.sin(el), Math.cos(el) * Math.sin(az)).normalize(); };
export const MOODS = {
  // az 0 = over the river (+x), 90 = north
  gold: { sun: dir(24, 13), key: 0xffb066, keyI: 7.4, zen: 0x2f5f9e, mid: 0x9cb2c4, hor: 0xffc48a, glow: 0xff9a48, glowI: 1.25, cloudLit: 0xffd3a2, cloudDark: 0x8a7f97, cloud: .5, amb: 1.0, env: 1.15,
    haze: .0021, hazeLow: .5, lit: .22, lamps: .25, stars: 0, wet: .1, mirror: .4, planet: .1, exposure: 1.62, tint: 0xfff2e2, sat: 1.05, contrast: 1.05, flood: 0, rays: .75, bloom: .5, disc: 60 },
  day: { sun: dir(38, 46), key: 0xfff0d8, keyI: 5.6, zen: 0x1f64b4, mid: 0x6fa8d8, hor: 0xd4e4ea, glow: 0xffe6b8, glowI: .5, cloudLit: 0xffffff, cloudDark: 0x9fb0c4, cloud: .46, amb: 1.1, env: 1.1,
    haze: .0014, hazeLow: .3, lit: .05, lamps: 0, stars: 0, wet: 0, mirror: .16, planet: .13, exposure: 1.12, tint: 0xfffaf0, sat: 1.08, contrast: 1.09, flood: 0, rays: .2, bloom: .32, disc: 60 },
  dawn: { sun: dir(-28, 9), key: 0xffc0a0, keyI: 5, zen: 0x5b84a8, mid: 0xb4bccd, hor: 0xffdcc4, glow: 0xffb48a, glowI: 1.05, cloudLit: 0xffdccb, cloudDark: 0xa593ac, cloud: .56, amb: 1.3, env: 1.25,
    haze: .0044, hazeLow: .85, lit: .3, lamps: .45, stars: 0, wet: .34, mirror: .7, planet: .16, exposure: 1.48, tint: 0xfff0f0, sat: 1.04, contrast: 1.08, flood: 0, rays: 1.0, bloom: .5, disc: 40 },
  dusk: { sun: dir(12, 3.2), key: 0xffa27a, keyI: 3.2, zen: 0x232a68, mid: 0x5666a8, hor: 0xffa586, glow: 0xff6a48, glowI: 1.1, cloudLit: 0xff8d84, cloudDark: 0x4a3c74, cloud: .55, amb: 1.3, env: 1.4,
    haze: .0026, hazeLow: .7, lit: .62, lamps: 1, stars: .25, wet: .22, mirror: .8, planet: .32, exposure: 1.62, tint: 0xf3eeff, sat: 0.98, contrast: 1.04, flood: .22, rays: .6, bloom: .75, disc: 34 },
  night: { sun: dir(-146, 47), key: 0xd4e2ff, keyI: 3.0, zen: 0x070b24, mid: 0x151a47, hor: 0x40306e, glow: 0x3a4a9a, glowI: .12, cloudLit: 0x54508e, cloudDark: 0x14163a, cloud: .42, amb: 1.2, env: 1.4,
    haze: .003, hazeLow: .9, lit: .78, lamps: 1.35, stars: 1, wet: .62, mirror: 1, planet: .75, exposure: 1.9, tint: 0xeef2ff, sat: 1.08, contrast: 1.06, flood: 1, rays: 0, bloom: 1.0, disc: 0 }
};

// ------------------------------------------------- noise the whole city is made of
// r soft clouds, g fine grain, b cracks (dark lines), a height for bumps. Tiles.
function noiseTexture(size = 512) {
  const lat = new Float32Array(256 * 256); let r = 1234567;
  const rnd = () => { r = (Math.imul(r, 1664525) + 1013904223) >>> 0; return r / 4294967296; };
  for (let i = 0; i < lat.length; i++) lat[i] = rnd();
  const val = (x, y, n) => { const xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi, ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy), a = lat[(yi % n) * 256 + xi % n], b = lat[(yi % n) * 256 + (xi + 1) % n], c = lat[((yi + 1) % n) * 256 + xi % n], d = lat[((yi + 1) % n) * 256 + (xi + 1) % n]; return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy; };
  const pts = [], cells = 7; for (let j = 0; j < cells; j++) for (let i = 0; i < cells; i++) pts.push([(i + rnd()) / cells, (j + rnd()) / cells]);
  const data = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const u = x / size, v = y / size; let a = 0, w = .5, n = 4, s = 0;
    for (let o = 0; o < 5; o++) { a += val(u * n, v * n, n) * w; s += w; w *= .55; n *= 2; } a /= s;
    const g = val(u * 128, v * 128, 128) * .5 + val(u * 250, v * 250, 250) * .5;
    let d1 = 9, d2 = 9; const wu = u + (val(u * 16, v * 16, 16) - .5) * .05, wv = v + (val(u * 16 + 5, v * 16 + 3, 16) - .5) * .05, ci = Math.floor(wu * cells), cj = Math.floor(wv * cells);
    for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) { const p = pts[((cj + j + cells) % cells) * cells + (ci + i + cells) % cells]; let dx = Math.abs(p[0] - wu), dy = Math.abs(p[1] - wv); dx = Math.min(dx, 1 - dx); dy = Math.min(dy, 1 - dy); const d = Math.hypot(dx, dy); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d; }
    const crack = Math.min(1, (d2 - d1) * 60), k = (y * size + x) * 4;
    data[k] = Math.max(0, Math.min(255, (a - .5) * 1.9 * 255 + 128)); data[k + 1] = g * 255; data[k + 2] = crack * 255; data[k + 3] = (a * .4 + g * .6) * 255;
  }
  const t = new THREE.DataTexture(data, size, size); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.anisotropy = 8; t.needsUpdate = true; return t;
}

export const U = {      // one set of uniforms for everything
  tNoise: { value: noiseTexture() }, uTime: { value: 0 }, uSun: { value: new THREE.Vector3(0, 1, 0) }, uZen: { value: c3(0) }, uMid: { value: c3(0) }, uHor: { value: c3(0) }, uGlow: { value: c3(0) },
  uCloudLit: { value: c3(0) }, uCloudDark: { value: c3(0) }, uCloud: { value: .5 }, uStars: { value: 0 }, uPlanet: { value: 0 }, uDisc: { value: 0 }, uKey: { value: c3(0) },
  uLit: { value: 0 }, uLamps: { value: 0 }, uWet: { value: 0 }, uMirror: { value: 0 }, tMirror: { value: null }, uMirrorM: { value: new THREE.Matrix4() }, tAO: { value: null }, uHaze: { value: .002 }, uHazeLow: { value: .5 }
};

export const SKY = /* glsl */`
uniform sampler2D tNoise; uniform vec3 uSun,uZen,uMid,uHor,uGlow,uCloudLit,uCloudDark,uKey; uniform float uTime,uCloud,uStars,uPlanet,uDisc;
vec3 skyBase(vec3 d){
  float h=max(d.y,0.),s=max(dot(d,uSun),0.);
  float side=.5+.5*dot(normalize(d.xz+1e-4),normalize(uSun.xz+1e-4));
  vec3 hor=mix(mix(uHor,uMid,.55),uHor,side*side);
  vec3 c=mix(hor,uMid,smoothstep(.0,.26,h)); c=mix(c,uZen,smoothstep(.1,.72,h));
  c+=uGlow*(pow(s,6.)*.35+pow(s,40.)*.6+pow(s,300.)*1.2)*(1.-.5*h);
  return c;
}
vec4 clouds(vec3 d){
  if(d.y<.015)return vec4(0.);
  vec2 p=d.xz/(d.y+.16),o=vec2(uTime*.0032,uTime*.0011);
  float a=texture2D(tNoise,p*.075+o).r,b=texture2D(tNoise,p*.21+o*1.7+.3).r,e=texture2D(tNoise,p*.62+o*2.3).r;
  float n=a*.62+b*.27+e*.13; vec2 q=p+normalize(uSun.xz+1e-4)*.55;
  float m=texture2D(tNoise,q*.075+o).r*.62+texture2D(tNoise,q*.21+o*1.7+.3).r*.27+.065;
  float den=smoothstep(1.-uCloud-.09,1.-uCloud+.2,n);
  float lit=clamp(.5+(n-m)*2.6,0.,1.),s=max(dot(d,uSun),0.);
  vec3 c=mix(uCloudDark,uCloudLit,lit)+uGlow*pow(s,8.)*(1.-den)*1.6;
  return vec4(c,den*smoothstep(.015,.14,d.y)*.93);
}
float hash2(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
vec3 skyFull(vec3 d){
  vec3 c=skyBase(d);
  if(uStars>0.){vec2 g=d.xz/(1.+abs(d.y))*95.,i=floor(g),f=fract(g)-.5;float r=hash2(i);vec2 o=(vec2(hash2(i+3.1),hash2(i+7.7))-.5)*.7;
    float tw=.6+.4*sin(uTime*(1.+3.*r)+r*40.);c+=vec3(.8,.88,1.)*step(.86,r)*smoothstep(.09,.0,length(f-o))*uStars*tw*2.2*smoothstep(.02,.3,d.y)*(r-.8)*5.;
    float mw=texture2D(tNoise,vec2(d.x*.5+d.y*.4,d.z*.4)*.9).r;c+=vec3(.22,.2,.42)*pow(mw,3.)*uStars*exp(-pow((d.x*.55+d.z*.5-d.y*.25)*3.2,2.))*.9;}
  // a ringed neighbour, low over the north end
  if(uPlanet>0.){vec3 P=normalize(vec3(.52,.47,.86)),X=normalize(cross(vec3(.25,1.,.1),P)),Y=cross(P,X);vec2 u=vec2(dot(d,X),dot(d,Y))/max(dot(d,P),.01);
    float r=length(u)/.105;if(dot(d,P)>0.){
      float body=smoothstep(1.,.985,r);vec3 n=vec3(u/.105,sqrt(max(0.,1.-r*r)));vec3 L=normalize(vec3(-.65,.35,.55));float li=clamp(dot(n,L)*1.15+.08,0.,1.);
      float band=.5+.5*sin(n.y*21.+texture2D(tNoise,vec2(n.x*.22,n.y*.55)).r*5.);vec3 pc=mix(vec3(.95,.62,.5),vec3(.55,.42,.75),band)*li;
      vec2 k=vec2(u.x*.94+u.y*.34,-u.x*.34+u.y*.94)/.105;float rr=length(vec2(k.x,k.y*3.9));float ring=smoothstep(1.35,1.4,rr)*smoothstep(2.3,2.22,rr)*(.55+.45*sin(rr*38.))*(1.-.9*smoothstep(1.77,1.8,rr)*smoothstep(1.87,1.84,rr));
      float front=step(k.y,0.);vec3 rc=vec3(.95,.82,.72)*ring*.75;
      c=mix(c,pc+c*.25,body*uPlanet);c+=rc*uPlanet*(1.-body*(1.-front));c+=vec3(.7,.5,.8)*exp(-max(r-1.,0.)*5.)*.12*uPlanet*(1.-body);}}
  float s=dot(d,uSun);c+=uKey*uDisc*smoothstep(.99985,.99993,s);
  vec4 k=clouds(d);c=mix(c,k.rgb,k.a);
  if(d.y<0.)c=mix(c,mix(vec3(dot(uHor*.3+uMid*.22+uKey*max(uSun.y,.15)*.55,vec3(.33))),uHor*.3+uMid*.22+uKey*max(uSun.y,.15)*.55,.35),smoothstep(0.,-.2,d.y));
  return c;
}`;

export function dome(env) {
  const m = new THREE.ShaderMaterial({ uniforms: U, side: THREE.BackSide, depthWrite: false, depthTest: !env, fog: false,
    vertexShader: `varying vec3 vD;void main(){vD=position;vec4 p=projectionMatrix*vec4(mat3(modelViewMatrix)*position,1.);gl_Position=${env ? 'projectionMatrix*modelViewMatrix*vec4(position,1.)' : 'p.xyww'};}`,
    fragmentShader: `varying vec3 vD;${SKY}void main(){vec3 d=normalize(vD);vec3 c=skyFull(d);${env ? 'c=min(c,vec3(30.));' : ''}gl_FragColor=vec4(c,1.);}` });
  const o = new THREE.Mesh(new THREE.SphereGeometry(env ? 20 : 1, 48, 24), m); o.frustumCulled = false; o.renderOrder = -10; return o;
}

// ------------------------------------------------------------- a stone, in world space
// Every hard thing in the plaza uses this: colour from vertex paint, detail from where it stands.
// wear.x polish, wear.y slab joints (1 = 2 m slabs, .5 = setts), wear.z scuffed edge
export function stone(opts = {}) {
  const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: opts.rough ?? .8, metalness: opts.metal ?? 0, envMapIntensity: 1 });
  m.onBeforeCompile = s => {
    Object.assign(s.uniforms, U);
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute vec3 wear;varying vec3 vWear,vWP,vWN;').replace('#include <fog_vertex>', '#include <fog_vertex>\nvWear=wear;vWP=(modelMatrix*\n#ifdef USE_INSTANCING\ninstanceMatrix*\n#endif\nvec4(transformed,1.)).xyz;vWN=normalize(mat3(modelMatrix)*objectNormal);');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>
      varying vec3 vWear,vWP,vWN;uniform sampler2D tNoise,tAO,tMirror;uniform float uWet,uMirror,uTime;uniform mat4 uMirrorM;
      float gRough,gPud,gAO;vec3 gBump;
      float h21(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
      float line(float x,float w){float f=fwidth(x)*.75;float d=abs(fract(x+.5)-.5);return 1.-smoothstep(w,w+f+.0005,d);}`)
      .replace('#include <color_fragment>', `#include <color_fragment>
      vec3 aN=abs(vWN);vec2 p=aN.y>.42?vWP.xz:aN.x>.6?vWP.zy:vWP.xy;
      vec4 n1=texture2D(tNoise,p*.093),n2=texture2D(tNoise,p*.41+.37),n3=texture2D(tNoise,p*1.9+.11),n4=texture2D(tNoise,p*7.3);
      float flatness=smoothstep(.42,.8,vWN.y);
      float joint=0.,slab=.5;
      if(vWear.y>.75){vec2 g=vWP.xz*.5;joint=max(line(g.x,.0032),line(g.y,.0032));slab=h21(floor(g)+9.);joint*=.75+.25*n3.r;float sc=max(line(g.x,.018*n3.r*n2.r),line(g.y,.018*n3.g*n2.r));joint=max(joint,sc*.4*step(.55,n2.r));}
      else if(vWear.y>.25){vec2 g=vWP.xz*vec2(1.55,3.1);g.x+=.5*mod(floor(g.y),2.);joint=max(line(g.x,.018),line(g.y,.034));slab=h21(floor(g)+3.);}
      vec3 col=diffuseColor.rgb;
      col*=.62+.62*(n1.r*.42+n2.r*.36+n3.r*.22);
      col*=mix(vec3(1.),vec3(.90,.95,1.03),slab-.3)*(.9+.2*slab);
      col*=.74+.5*n4.g;                                             // aggregate
      float pits=smoothstep(.74,.86,n4.g*n3.g*1.55)*(1.-vWear.x);col*=1.-.4*pits;
      float crack=(1.-smoothstep(.0,.13,texture2D(tNoise,p*.12+.21).b))*smoothstep(.6,.78,n1.r)*flatness*step(.75,vWear.y);col*=1.-.55*crack;
      float stain=smoothstep(.55,.8,texture2D(tNoise,p*.17+.61).r)*(.4+.6*n2.r);col*=1.-.20*stain;
      // rubber: long faint arcs where wheels have turned
      if(vWear.y>.75){float a=abs(fract(length(vWP.xz-vec2(2.,9.))*.37+n1.r*.35)-.5),b=abs(fract(length(vWP.xz-vec2(-6.,22.))*.31+n1.r*.3)-.5);float t=(smoothstep(.02,.0,a)+smoothstep(.016,.0,b))*smoothstep(.46,.7,n2.r);col*=1.-.24*t;}
      col=mix(col,col*vec3(.36,.35,.36),vWear.z*smoothstep(.25,.75,n2.r*.6+n3.r*.55));
      col*=1.-.72*joint;
      vec2 ap=vWP.xz+vWN.xz*.14*(1.-flatness);vec2 au=vec2((14.-ap.x)/28.,(ap.y+12.)/48.);
      gAO=(au.x>0.&&au.x<1.&&au.y>0.&&au.y<1.)?texture2D(tAO,au).r:1.;gAO=mix(gAO,1.,(1.-flatness)*smoothstep(0.,.7,vWP.y)*.85);
      col*=mix(.3,1.,gAO);
      gPud=vWP.y<.02&&vWN.y>.9?smoothstep(.0,.16,uWet*1.12-(.18+.95*(n1.r*.7+n2.r*.3))+(joint*.02)):0.;
      float damp=clamp(uWet*1.3-.1+gPud,0.,1.)*flatness;
      col*=mix(1.,.56,damp);
      gRough=clamp(mix(.88-.18*n2.r+.1*n4.g,.38+.2*n3.r,vWear.x),.05,1.);gRough=mix(gRough,.3+.2*n3.r,damp*.75);gRough=mix(gRough,.07,gPud);
      diffuseColor.rgb=col;
      vec2 e=vec2(.0022,0.);float hh=n4.a*.5+n3.a*.5;
      vec2 gr=vec2(texture2D(tNoise,(p+e.xy)*7.3).a*.5+texture2D(tNoise,(p+e.xy)*1.9+.11).a*.5-hh,texture2D(tNoise,(p+e.yx)*7.3).a*.5+texture2D(tNoise,(p+e.yx)*1.9+.11).a*.5-hh)*(1.-.75*vWear.x)*(1.-gPud)*2.0;
      float near=smoothstep(16.,3.,length(vViewPosition));gr*=near;
      gBump=aN.y>.42?vec3(-gr.x,0.,-gr.y):aN.x>.6?vec3(0.,-gr.y,-gr.x):vec3(-gr.x,-gr.y,0.);`)
      .replace('#include <roughnessmap_fragment>', 'float roughnessFactor=roughness<.5?roughness+.22*(gRough-.3)+.06*n1.g:gRough;')
      .replace('#include <normal_fragment_maps>', 'normal=normalize((viewMatrix*vec4(normalize(vWN+gBump),0.)).xyz);')
      .replace('#include <opaque_fragment>', `
      if(uMirror>0.&&vWP.y<.02&&vWN.y>.9){vec4 mp=uMirrorM*vec4(vWP,1.);vec2 mu=mp.xy/mp.w;mu+=gBump.xz*.05+vec2(0.);
        vec3 vd=normalize(cameraPosition-vWP);float fr=.03+.97*pow(1.-clamp(vd.y,0.,1.),5.);float lod=mix(5.2,.3,gPud)+gRough*1.2;
        vec3 mr=min(texture2D(tMirror,mu,lod-1.).rgb,vec3(6.));float k=uMirror*mix(fr*.55*(1.-gRough*.6),clamp(fr*1.25+.1,0.,1.),gPud);outgoingLight=mix(outgoingLight,mr,clamp(k*gAO,0.,.92));}
      if(!(outgoingLight.r+outgoingLight.g+outgoingLight.b<1e5))outgoingLight=vec3(1.);outgoingLight=min(outgoingLight,vec3(24.));
      #include <opaque_fragment>`);
  };
  m.customProgramCacheKey = () => 'stone';
  return m;
}

// --------------------------------------------------------- lit windows, for the city
export function facade() {
  const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: .85, metalness: 0 });
  m.onBeforeCompile = s => {
    Object.assign(s.uniforms, U);
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute vec4 fac;varying vec4 vF;varying vec3 vWP,vWN;').replace('#include <fog_vertex>', '#include <fog_vertex>\nvF=fac;vWP=(modelMatrix*vec4(transformed,1.)).xyz;vWN=normalize(mat3(modelMatrix)*objectNormal);');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>
      varying vec4 vF;varying vec3 vWP,vWN;uniform float uLit;${SKY}
      vec3 gGlow;float gGlass;`)
      .replace('#include <color_fragment>', `#include <color_fragment>
      gGlow=vec3(0.);gGlass=0.;float ty=vF.w,sd=vF.z;vec2 q=vF.xy;
      vec4 n1=texture2D(tNoise,q*.021+sd),n2=texture2D(tNoise,q*.23+sd*3.);
      vec3 col=diffuseColor.rgb*(.75+.5*(n1.r*.6+n2.r*.4));
      if(ty>.5){
        bool brick=ty<1.5;vec2 cs=brick?vec2(2.35,3.5):vec2(1.7+fract(sd*7.3)*1.5,3.3);
        vec2 c=q/cs,i=floor(c),f=fract(c);float aa=fwidth(c.x)+fwidth(c.y);
        vec2 w=brick?vec2(.27,.33):vec2(.42,.36);vec2 d=abs(f-vec2(.5,.5))-w;
        float arch=0.;if(brick&&fract(sd*3.7)>.45){vec2 a=(f-vec2(.5,.62))*cs;arch=length(a)-w.x*cs.x;d.y=min(d.y,abs(f.y-.42)-.24);float dd=min(max(d.x,d.y),max(arch/cs.x,.62-f.y));d=vec2(dd);}
        float win=1.-smoothstep(-aa*.5,aa*.5,max(d.x,d.y));if(q.y<.6)win=0.;
        float mull=brick?max(1.-smoothstep(.0,.03+aa,abs(f.x-.5)),1.-smoothstep(0.,.02+aa,abs(f.y-.52))):1.-smoothstep(0.,.02+aa,abs(f.x-.5));
        float r=hash2(i+floor(sd*91.)),r2=hash2(i*1.7+floor(sd*37.)+4.),fl=hash2(vec2(i.y,floor(sd*53.)));
        if(brick){vec2 b=q*vec2(4.2,12.);b.x+=.5*mod(floor(b.y),2.);vec2 bf=fract(b);float mo=max(step(bf.x,.05),step(bf.y,.14));float fade=smoothstep(.6,.12,fwidth(b.y));col*=mix(1.,(.82+.36*hash2(floor(b)))*(1.-.24*mo),fade);
          float sill=(1.-smoothstep(0.,.02+aa,abs(f.y-.145)))*step(abs(f.x-.5),.33);col=mix(col,vec3(.62,.58,.52),sill*.7);col*=1.-.35*smoothstep(.12,.0,max(d.x,d.y))*(1.-win);
          float band=step(.955,fract(q.y/10.5));col=mix(col,vec3(.55,.5,.45),band*.6);}
        else{float rib=smoothstep(.5,.47,abs(f.x-.5));col*=.82+.18*rib;float spand=step(.86,f.y);col*=1.-.25*spand;}
        float on=step(1.-uLit*(.55+.6*fl)*(brick?.85:.9),r);
        vec3 warm=mix(vec3(1.,.62,.26),vec3(1.,.83,.58),r2);warm=mix(warm,vec3(.55,.85,1.),step(.84,r2)*.8);warm=mix(warm,vec3(1.,.35,.6),step(.975,r2));
        float inside=.45+.55*smoothstep(-.3,.35,f.y-.45+.2*hash2(i+9.));float blind=step(f.y,.36+.3*r2)*.35+.65;
        vec3 vd=normalize(vWP-cameraPosition),rf=reflect(vd,vWN);rf.y=abs(rf.y)+.02;vec3 sk=skyBase(normalize(rf));float fr=.12+.75*pow(clamp(1.-abs(dot(vd,vWN)),0.,1.),4.);
        vec3 glass=vec3(.018,.026,.034);gGlass=win*(1.-mull*.8);
        col=mix(col,glass+col*.03,win);col=mix(col,vec3(.12,.12,.13),win*mull*.7);
        gGlow=win*(1.-mull*.75)*(warm*on*inside*blind*(brick?1.5:1.25)*(.55+.9*r2)*(.35+uLit)+sk*fr*(1.-on*.6)*.8);
        if(ty>2.5){gGlow*=1.35;}
      }
      diffuseColor.rgb=col;`)
      .replace('#include <roughnessmap_fragment>', 'float roughnessFactor=mix(.88,.25,gGlass);')
      .replace('#include <emissivemap_fragment>', 'totalEmissiveRadiance+=gGlow;');
  };
  m.customProgramCacheKey = () => 'facade';
  return m;
}

export function setMood(m) {
  const L = v => new THREE.Color(v);
  U.uSun.value.copy(m.sun); for (const [k, v] of [['uZen', m.zen], ['uMid', m.mid], ['uHor', m.hor], ['uCloudLit', m.cloudLit], ['uCloudDark', m.cloudDark], ['uKey', m.key]]) U[k].value.copy(L(v));
  U.uGlow.value.copy(L(m.glow)).multiplyScalar(m.glowI); U.uCloud.value = m.cloud; U.uStars.value = m.stars; U.uPlanet.value = m.planet; U.uDisc.value = m.disc; U.uLit.value = m.lit; U.uLamps.value = m.lamps; U.uWet.value = m.wet; U.uMirror.value = m.mirror; U.uHaze.value = m.haze; U.uHazeLow.value = m.hazeLow;
}
