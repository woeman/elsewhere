// Battlefields: the shape of each place (terrain, water, where things stand) and how its battle is laid out.
// Mechanics only. Colours and meshes come from art.js; names from words.js.
import { makeNoise, smooth, clamp } from './noise.js';

const TAU = Math.PI * 2;
const yawTo = (x, z, tx, tz) => Math.atan2(tx - x, tz - z);

// Regiment helper: role is one of foot, archer, pike, rider, horsebow.
// face is yaw (0 = looking along +Z). cols = soldiers per rank.
const R = (role, n, x, z, face, cols, extra = {}) => ({ role, n, x, z, face, cols, ...extra });

function line(role, count, n, x0, x1, z, face, cols, extra) {
  const out = [];
  for (let i = 0; i < count; i++) out.push(R(role, n, count === 1 ? (x0 + x1) / 2 : x0 + (x1 - x0) * i / (count - 1), z, face, cols, extra));
  return out;
}

export function makeField(id, quality = 1) {
  const q = quality; // scales soldier counts
  const N = (n) => Math.max(12, Math.round(n * q));
  const f = { id, size: 1600, res: 256, water: null, ground: () => ({}), trees: () => 0, rocks: () => 0, bushes: () => 0, grass: () => 1 };

  if (id === 'home') {
    const nz = makeNoise(11);
    f.size = 900; f.res = 192; f.water = 0;
    f.height = (x, z) => {
      let h = 1.6 + nz.fbm(x / 160, z / 160, 4) * 8 * smooth(40, 160, -z) + Math.max(0, -z - 60) * 0.12;
      h += nz.ridge(x / 300, z / 300, 4) * 70 * smooth(200, 420, -z);
      const shore = smooth(-2, 14, z + nz.fbm(x / 60, 3) * 6);
      h = h * (1 - shore) + (-4) * shore;
      const hub = (1 - smooth(0, 40, Math.max(x - 30, -46 - x, -z - 45, 0))) * (1 - shore);
      return h * (1 - hub) + 1.6 * hub;
    };
    f.ground = (x, z, h) => ({ sand: smooth(1.4, 0.6, h) + (z > -6 ? smooth(-6, 0, z) : 0) * 0.7 });
    f.trees = (x, z, h, s) => (z < -70 && s < 0.6 && h > 6 ? 0.35 * (0.5 + nz.fbm(x / 90, z / 90)) : 0);
    f.rocks = (x, z, h, s) => (s > 0.5 ? 0.3 : 0.01);
    f.grass = (x, z, h) => (h > 1.3 ? 1 : 0);
    f.spawn = { x: 9, z: -12, yaw: Math.PI };
    f.portal = { x: 12, z: -30, yaw: Math.PI };
    f.hosts = null;
    f.castle = { x: -160, z: -360 };
    return f;
  }

  if (id === 'ford') {
    const nz = makeNoise(21);
    f.size = 1700; f.water = -0.4;
    const riverZ = (x) => 14 * Math.sin(x / 110) + 6 * Math.sin(x / 37);
    f.riverZ = riverZ;
    f.height = (x, z) => {
      const r = Math.hypot(x * 0.8, z);
      let h = 0.00012 * r * r;
      h += nz.fbm(x / 260, z / 260, 4) * 22 * smooth(150, 420, r);
      h += Math.pow(nz.ridge(x / 420, z / 420, 6), 1.5) * 300 * smooth(430, 800, r);
      h += nz.fbm(x / 45, z / 45, 3) * 1.4;
      const w = 1 - smooth(200, 330, Math.max(Math.abs(x) * 0.75, Math.abs(z)));
      h = h * (1 - w) + (0.8 + nz.fbm(x / 70, z / 70, 3) * 0.9) * w;
      const d = Math.abs(z - riverZ(x));
      const bed = Math.abs(x) < 230 ? -0.95 : -2.2;
      h = h + (bed - h) * smooth(11, 4, d) * (h > bed ? 1 : 0);
      const dl = Math.hypot(x - 560, z + 160);
      h -= 16 * smooth(170, 60, dl);
      return h;
    };
    f.ground = (x, z, h, s) => ({
      accent: smooth(0.15, 0.45, nz.fbm(x / 70 + 9, z / 70)) * smooth(2, 10, h) * (1 - smooth(0.45, 0.7, s)),
      sand: smooth(0.4, -0.6, h) * 0.8,
      mud: smooth(220, 120, Math.abs(z - riverZ(x)) * 6 + Math.abs(x) * 0.25) * 0.5,
    });
    f.trees = (x, z, h, s) => (h > 18 && h < 150 && s < 0.7 ? smooth(0.05, 0.35, nz.fbm(x / 140, z / 140)) * 0.6 : 0);
    f.rocks = (x, z, h, s) => (s > 0.55 ? 0.6 : h > 8 ? 0.04 : 0);
    f.bushes = (x, z, h, s) => (h > 3 && h < 80 && s < 0.5 ? smooth(0.2, 0.5, nz.fbm(x / 70 + 9, z / 70)) : 0);
    f.spawn = { x: -250, z: -190 }; f.spawn.yaw = yawTo(f.spawn.x, f.spawn.z, 0, 0);
    // Hosts: 0 = Thistle Host (south, facing north), 1 = Ironwold Legion (north, facing south)
    f.hosts = [
      { face: 0, rear: { x: 0, z: -380 },
        regiments: [
          ...line('foot', 6, N(150), -250, 250, -55, 0, 25),
          ...line('archer', 2, N(90), -150, 150, -110, 0, 30),
          R('rider', N(50), -330, -70, 0.3, 10), R('rider', N(50), 330, -70, -0.3, 10),
        ],
        reserves: [...line('foot', 4, N(150), -200, 200, -360, 0, 25), R('rider', N(60), 0, -380, 0, 12), ...line('foot', 3, N(140), -150, 150, -380, 0, 25)] },
      { face: Math.PI, rear: { x: 0, z: 380 },
        regiments: [
          ...line('foot', 6, N(160), -260, 260, 60, Math.PI, 26),
          ...line('archer', 2, N(90), -160, 160, 115, Math.PI, 30),
          R('rider', N(55), -340, 80, Math.PI - 0.3, 11), R('rider', N(55), 340, 80, Math.PI + 0.3, 11),
        ],
        reserves: [...line('pike', 3, N(150), -180, 180, 360, Math.PI, 20), ...line('foot', 4, N(150), -200, 200, 380, Math.PI, 25), R('rider', N(60), 0, 390, Math.PI, 12)] },
    ];
    f.warmup = 26;
    return f;
  }

  if (id === 'longbow') {
    const nz = makeNoise(33);
    f.size = 1500;
    const inField = (x, z) => Math.abs(x) < 125 + nz.fbm(z / 80, 1) * 15 && z > -190 && z < 330;
    f.height = (x, z) => {
      const r = Math.hypot(x, z);
      let h = nz.fbm(x / 300, z / 300, 4) * 12 * smooth(110, 280, Math.abs(x)) + 0.00005 * r * r;
      h += Math.pow(nz.ridge(x / 380, z / 380, 5), 1.6) * 160 * smooth(500, 720, r);
      h += 3.5 * Math.exp(-((z + 165) ** 2) / 1800) * (1 - smooth(120, 200, Math.abs(x)));  // the bowmen's low rise
      h += nz.fbm(x / 30, z / 30, 2) * 0.5;
      return h;
    };
    f.ground = (x, z) => ({ mud: inField(x, z) ? 0.35 + 0.65 * smooth(-0.2, 0.4, nz.fbm(x / 25, z / 25, 3)) * smooth(-140, 40, z) : 0, accent: inField(x, z) ? 0 : 0.35 });
    f.trees = (x, z, h, s) => {
      const ax = Math.abs(x);
      if (ax > 140 && ax < 520 && z > -420 && z < 420) return 0.95;
      return (ax > 140 || z < -230 || z > 360) && s < 0.7 ? 0.18 : 0;
    };
    f.rocks = (x, z, h, s) => (s > 0.6 ? 0.4 : 0.003);
    f.grass = (x, z) => (inField(x, z) ? 0.25 : 1);
    f.spawn = { x: 0, z: -330 }; f.spawn.yaw = yawTo(f.spawn.x, f.spawn.z, 0, 40);
    f.stakes = { z: -140, x0: -115, x1: 115 };
    f.hosts = [
      { face: 0, rear: { x: 0, z: -340 },
        regiments: [
          R('archer', N(130), -95, -152, 0, 44, { hold: true }), R('archer', N(130), 95, -152, 0, 44, { hold: true }),
          R('archer', N(110), -30, -158, 0, 36, { hold: true }), R('archer', N(110), 30, -158, 0, 36, { hold: true }),
          R('foot', N(110), 0, -172, 0, 22, { hold: true }),
        ],
        reserves: [R('foot', N(120), 0, -320, 0, 24), R('archer', N(120), -60, -330, 0, 40), R('archer', N(120), 60, -330, 0, 40), R('foot', N(120), 0, -340, 0, 24)] },
      { face: Math.PI, rear: { x: 0, z: 420 },
        regiments: [
          ...line('foot', 4, N(150), -90, 90, 120, Math.PI, 20, { heavy: true }),
          R('rider', N(60), -85, 210, Math.PI, 12), R('rider', N(60), 85, 210, Math.PI, 12),
          ...line('foot', 3, N(150), -70, 70, 240, Math.PI, 22, { heavy: true }),
        ],
        reserves: [...line('foot', 4, N(150), -80, 80, 400, Math.PI, 20, { heavy: true }), R('rider', N(70), 0, 420, Math.PI, 14), ...line('foot', 3, N(150), -60, 60, 430, Math.PI, 20, { heavy: true })] },
    ];
    f.warmup = 14;
    return f;
  }

  if (id === 'steppe') {
    const nz = makeNoise(47);
    f.size = 2800; f.res = 256;
    f.height = (x, z) => {
      const r = Math.hypot(x, z);
      let h = nz.fbm(x / 520, z / 520, 4) * 9 + nz.fbm(x / 130, z / 130, 2) * 1.4;
      h += 10 * Math.exp(-((x + 330) ** 2 + (z + 220) ** 2) / (150 * 150));
      h += Math.pow(nz.ridge(x / 520, z / 520, 6), 1.4) * 520 * smooth(950, 1350, r);
      h -= 6 * smooth(70, 0, r) * 0; // keep the ring flat
      return h;
    };
    f.ground = (x, z, h) => ({ accent: smooth(0.1, 0.5, nz.fbm(x / 200, z / 200)) * 0.6, mud: smooth(60, 30, Math.hypot(x, z)) * 0.5 });
    f.trees = () => 0;
    f.rocks = (x, z, h, s) => (s > 0.5 ? 0.5 : 0.002);
    f.spawn = { x: -330, z: -220 }; f.spawn.yaw = yawTo(f.spawn.x, f.spawn.z, 0, 0);
    f.wagons = { r: 52, n: 30, gap: 0.0 };
    f.yurts = { x: 380, z: 260, n: 14 };
    const ring = [];
    for (let i = 0; i < 4; i++) { const a = i * TAU / 4 + 0.4; ring.push(R('pike', N(110), Math.sin(a) * 30, Math.cos(a) * 30, a, 11, { hold: true })); }
    f.hosts = [
      { face: 0, rear: { x: 520, z: 380 }, regiments: [
          ...Array.from({ length: 8 }, (_, i) => { const a = i * TAU / 8; return R('horsebow', N(60), Math.sin(a) * 140, Math.cos(a) * 140, a + Math.PI / 2, 10, { circle: 105 + (i % 3) * 18, dir: i % 2 ? 1 : -1 }); }),
          R('rider', N(70), 250, 200, -2.3, 14), R('rider', N(70), -250, 220, 2.3, 14),
        ],
        reserves: [...Array.from({ length: 6 }, (_, i) => R('horsebow', N(60), 520 + i * 10, 380, -2.2, 10, { circle: 110 + (i % 3) * 18, dir: i % 2 ? 1 : -1 })), R('rider', N(80), 520, 400, -2.2, 14), R('rider', N(80), 540, 360, -2.2, 14)] },
      { face: 0, rear: { x: 0, z: 0 }, regiments: [
          ...ring, R('archer', N(90), 0, 8, 0, 15, { hold: true }), R('archer', N(90), 0, -8, Math.PI, 15, { hold: true }), R('foot', N(80), 12, 0, Math.PI / 2, 10, { hold: true }),
        ],
        reserves: [R('pike', N(110), -620, -560, 0.8, 11), R('foot', N(110), -640, -540, 0.8, 12), R('pike', N(110), -600, -580, 0.8, 11)] },
    ];
    f.warmup = 18;
    return f;
  }

  if (id === 'pass') {
    const nz = makeNoise(59);
    f.size = 1700;
    const meander = (z) => 40 * Math.sin(z / 260) * smooth(60, 250, Math.abs(z));
    const floor = (z) => (z < 0 ? -z * 0.05 : 0.00008 * z * z + 0.02 * z);
    f.height = (x, z) => {
      const dx = Math.abs(x - meander(z));
      let h = floor(z) + nz.fbm(x / 60, z / 60, 3) * 1.6;
      h += 170 * smooth(75, 180, dx) * (0.7 + 0.3 * nz.ridge(x / 90, z / 90, 4));
      h += Math.pow(nz.ridge(x / 300, z / 300, 6), 1.4) * 320 * smooth(160, 520, dx);
      return h;
    };
    const base = f.height(0, 0) - 1;
    f.wall = { z: 0, x0: -105, x1: 105, base, height: 14, thick: 8, towers: [-62, 62], gateX: 0, ladders: [-88, -75, -48, -32, 26, 42, 76, 90] };
    f.wall.top = base + f.wall.height;
    f.ground = (x, z, h, s) => ({ accent: smooth(0.4, 0.8, s) * 0.5, mud: Math.abs(x) < 90 && z > 0 && z < 320 ? 0.5 : 0 });
    f.trees = (x, z, h, s) => (s < 0.55 && h > 30 && h < 170 ? 0.22 : 0);
    f.rocks = (x, z, h, s) => (s > 0.45 ? 0.7 : 0.02);
    f.grass = () => 0;
    f.spawn = { x: 25, z: 300 }; f.spawn.yaw = yawTo(f.spawn.x, f.spawn.z, 0, 0);
    const W = f.wall;
    f.hosts = [
      { face: Math.PI * 0, wall: true, rear: { x: 0, z: -200 }, regiments: [
          ...line('foot', 4, N(70), -80, 80, W.z, 0, 35, { onWall: true }),
          ...line('archer', 2, N(60), -50, 50, W.z - 1.5, 0, 30, { onWall: true }),
          ...line('foot', 2, N(120), -40, 40, -60, 0, 24, { hold: true, inner: true }),
        ],
        reserves: [...line('foot', 3, N(70), -70, 70, W.z, 0, 35, { onWall: true }), ...line('archer', 2, N(60), -50, 50, W.z - 1.5, 0, 30, { onWall: true }), ...line('foot', 2, N(70), -60, 60, W.z, 0, 35, { onWall: true })] },
      { face: Math.PI, siege: true, rear: { x: 0, z: 520 }, regiments: [
          ...line('foot', 6, N(170), -70, 70, 60, Math.PI, 26, { torches: 0.18 }),
          ...line('foot', 5, N(170), -60, 60, 150, Math.PI, 26, { torches: 0.2 }),
          ...line('archer', 3, N(110), -60, 60, 95, Math.PI, 36, { fire: true }),
        ],
        reserves: Array.from({ length: 12 }, (_, i) => R('foot', N(170), -60 + (i % 5) * 30, 470 + (i % 3) * 20, Math.PI, 26, { torches: 0.25 })) },
    ];
    f.warmup = 42;
    return f;
  }
  throw new Error('unknown field ' + id);
}
