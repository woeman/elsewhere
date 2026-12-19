// One tiling noise texture shared by the GPU and the CPU, so the clouds the shaders draw and the
// clouds the game logic feels (whiteout, cloud puffs) are the same clouds.
// R: cloud coverage, G: land masses (seen from orbit), B: fine detail, A: city speckle.
import * as THREE from 'three';

export const N = 512;
const data = new Uint8Array(N * N * 4);

function rng(seed) {
  let s = seed >>> 0;
  return () => ((s = (s * 1664525 + 1013904223) >>> 0) / 4294967296);
}

function lattice(period, seed) {
  const r = rng(seed);
  const g = new Float32Array(period * period);
  for (let i = 0; i < g.length; i++) g[i] = r();
  return (x, y) => {
    // x, y in [0,1): smooth value noise that tiles at 1.
    const fx = x * period, fy = y * period;
    const ix = Math.floor(fx), iy = Math.floor(fy);
    let tx = fx - ix, ty = fy - iy;
    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
    const x0 = ((ix % period) + period) % period, y0 = ((iy % period) + period) % period;
    const x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
    const a = g[y0 * period + x0], b = g[y0 * period + x1], c = g[y1 * period + x0], d = g[y1 * period + x1];
    return a + (b - a) * tx + (c - a) * ty + (a - b - c + d) * tx * ty;
  };
}

function fbm(periods, seed) {
  const ls = periods.map((p, i) => lattice(p, seed + i * 101));
  return (x, y) => {
    let s = 0, a = 0.5, n = 0;
    for (const l of ls) { s += l(x, y) * a; n += a; a *= 0.5; }
    return s / n;
  };
}

const cloud = fbm([4, 8, 16, 32, 64, 128], 7);
const landN = fbm([3, 6, 12, 24, 48, 96], 911);
const detail = fbm([16, 32, 64, 128, 256], 3331);
const speck = lattice(256, 77);

for (let y = 0; y < N; y++) {
  for (let x = 0; x < N; x++) {
    const u = x / N, v = y / N, i = (y * N + x) * 4;
    const c = cloud(u, v);
    // Stretch contrast so coverage has clear holes and clear decks.
    data[i] = Math.max(0, Math.min(255, (c - 0.5) * 2.4 * 255 + 128));
    data[i + 1] = Math.max(0, Math.min(255, (landN(u, v) - 0.5) * 2.6 * 255 + 128));
    data[i + 2] = Math.max(0, Math.min(255, detail(u, v) * 255));
    const s = speck(u, v);
    data[i + 3] = s > 0.72 ? Math.min(255, (s - 0.72) * 900) : 0;
  }
}

export const noiseTex = new THREE.DataTexture(data, N, N, THREE.RGBAFormat);
noiseTex.wrapS = noiseTex.wrapT = THREE.RepeatWrapping;
noiseTex.magFilter = THREE.LinearFilter;
noiseTex.minFilter = THREE.LinearMipmapLinearFilter;
noiseTex.generateMipmaps = true;
noiseTex.needsUpdate = true;

// Bilinear sample of one channel at texture coords (u, v), wrapping. Returns 0..1.
export function sample(u, v, ch) {
  const fx = (u - Math.floor(u)) * N - 0.5, fy = (v - Math.floor(v)) * N - 0.5;
  const ix = Math.floor(fx), iy = Math.floor(fy);
  const tx = fx - ix, ty = fy - iy;
  const w = (a) => ((a % N) + N) % N;
  const g = (xx, yy) => data[(w(yy) * N + w(xx)) * 4 + ch] / 255;
  const a = g(ix, iy), b = g(ix + 1, iy), c = g(ix, iy + 1), d = g(ix + 1, iy + 1);
  return a + (b - a) * tx + (c - a) * ty + (a - b - c + d) * tx * ty;
}

// Cloud scale and wind: kept here so the shader (via uniforms) and the CPU agree.
export const CLOUD = { scaleA: 1 / 26000, scaleB: 1 / 7000, windA: [3.2, 1.1], windB: [5.5, 2.0] };

// Cloud coverage at world (x, z) and time t, in 0..1. Must match cloudCov() in shaders.js.
export function cloudCov(x, z, t) {
  const a = sample((x + CLOUD.windA[0] * t) * CLOUD.scaleA, (z + CLOUD.windA[1] * t) * CLOUD.scaleA, 0);
  const b = sample((x + CLOUD.windB[0] * t) * CLOUD.scaleB + 0.37, (z + CLOUD.windB[1] * t) * CLOUD.scaleB + 0.61, 0);
  return a * 0.72 + b * 0.38 - 0.05;
}

// Density inside the cloud slab: f = 0 at the base, 1 at the top. Must match slabDensity() in shaders.js.
export function slabDensity(cov, f) {
  const shape = 0.6 + 0.3 * Math.pow(2 * f - 1, 2) + 0.06 * f;
  return cov - shape;
}
