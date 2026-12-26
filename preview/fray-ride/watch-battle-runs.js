// Watch me play: the big battles, chapter by chapter. Each chapter is a small story: where it is, the light, what the warlock does and
// how it is filmed. He reads his newspaper throughout.
import { R as R_, go, steer, halt, wait, until, arrive, cast, jump, slowmo, shots, regs, follow, sendTo, free, S, rel, chase, lead, flank, hoof, pass, move, orbit, front, arrow, strike } from './watch-battles.js';

const PI = Math.PI, W = window.Watch, P = () => W.g.P, X = () => P().pos.x, Z = () => P().pos.z, rad = () => Math.hypot(X(), Z());
const line = (role, count, n, x0, x1, z, face, cols, extra = {}) => Array.from({ length: count }, (_, i) => ({ role, n, x: count === 1 ? (x0 + x1) / 2 : x0 + (x1 - x0) * i / (count - 1), z, face, cols, ...extra }));
const of = (side, kind) => regs((r) => (side == null || r.side === side) && (kind == null || r.kind === kind)), FOOT = 0, BOW = 1, PIKE = 2, RIDER = 3, HORSEBOW = 4;
const nearest = (side, min = 14) => () => { let b = null, d = 1e9; for (const r of of(side)) { if (r.alive < 12) continue; const q = Math.hypot(r.cx - X(), r.cz - Z()); if (q > min && q < d) { d = q; b = r; } } return b; };
const nth = (side, kind, n = 0) => () => { const l = of(side, kind); return l[Math.min(n, l.length - 1)]; };
const spin = { end: {} };

// ================================================================== the ford
const LINES_FORD = (f) => {
  f.warmup = 0.5; f.spawn = { x: 0, z: -96, yaw: 0 };
  f.hosts[0].regiments = [...line('rider', 5, 64, -56, 56, -112, 0, 11, { hold: true }), ...line('foot', 3, 170, -190, -98, -100, 0, 34, { hold: true }), ...line('foot', 3, 170, 98, 190, -100, 0, 34, { hold: true }), ...line('archer', 2, 100, -120, 120, -135, 0, 40, { hold: true })];
  f.hosts[1].regiments = [...line('foot', 7, 200, -126, 126, 118, PI, 34, { hold: true }), ...line('pike', 2, 120, -60, 60, 132, PI, 40, { hold: true }), ...line('archer', 3, 110, -90, 90, 150, PI, 44, { hold: true })];
};
const smoke = (list) => ({ show }) => { for (const [x, z, s = 1, k = 'smoke'] of list) show.burn(x, z, s, k); };
const sunrise = {
  title: 'Sunrise charge', say: 'Sunrise at the ford', key: 'ford-lines', place: 'ford', secs: 90, tweak: LINES_FORD, at: [0, -96, 0], mood: ['dawn', 'golden'], light: { az: 1.9 }, build: smoke([[-210, 210], [240, 250, 1.3]]),
  shots: () => [S(6, move({ a: [-150, 1.5, 104], b: [-60, 1.7, 106], la: [-60, 2.4, 125], lb: [40, 2.0, 122], fov: 24 })), S(5.5, move({ a: [66, 1.7, -96], b: [30, 1.8, -95], la: [-20, 2.2, -112], fov: 24 })), S(6, rel({ from: [-3.6, 1.7, 5.8], to: [-2.6, 2.1, 4.4], look: [0.2, 2.6, 0], fov: 36 })), S(5, rel({ from: [0.8, 3.6, -9], to: [0.4, 3.0, -6.8], look: [0, 2.3, 12], fov: 40 }))],
  *act() {
    yield* wait(17.5); go([[0, -70, 'walk'], [0, -56, 'trot']], 'on'); yield* wait(4.5);
    follow(of(0, RIDER)); go([[0, -40, 'canter'], [0, 0, 'canter'], [0, 300, 'gallop']]);
    shots([S(4.5, lead(14, 2.0, 27, -3)), S(4, flank(14, 1.8, 34, [7, -5])), S(3.2, pass({ ahead: 34, side: 2.4, u: 0.4, fov: [58, 26] })), S(3, hoof(1.8)), S(4, front({ who: nth(0, RIDER, 2), d: 86, fov: 10, side: 3, push: 0.55 })), S(9, chase(10, 3.6, 48))]);
    yield* until(() => Z() > 84, 40); shots([S(3.6, rel({ from: [5, 1.8, 9], to: [3.4, 1.6, 5], look: [0, 2.2, -2], fov: 42 }), { slow: 0.35 }), S(4, chase(8, 2.8, 54), { slow: 0.75 }), S(4, move({ a: [-24, 2, 126], b: [-14, 1.6, 124], la: () => [X() * 0.4, 1.8, 116], fov: 34 }), { slow: 0.5 }), S(5, flank(12, 2.4, 36))]);
    free(of(0).filter((r) => r.kind !== RIDER)); yield* until(() => Z() > 172, 14);
    go([[24, 196, 'canter'], [56, 190, 'trot'], [64, 176, 'walk']]); free(of(0, RIDER)); yield* wait(2.5);
    shots([S(8, orbit({ r: [15, 40], h: [3, 20], a: 0.4, w: 0.13, fov: 44 })), S(9, move({ a: [-90, 5, 60], b: [-40, 30, 20], la: [0, 2, 118], fov: [28, 40] }))]); yield* wait(16);
  },
};
// two walls of horses meet in the river, in the rain
const STORM_FORD = (f) => {
  f.warmup = 0.5; f.spawn = { x: 0, z: -118, yaw: 0 };
  f.hosts[0].regiments = [...line('rider', 5, 60, -56, 56, -132, 0, 11, { hold: true }), ...line('foot', 2, 160, -130, 130, -110, 0, 32, { hold: true }), ...line('archer', 2, 110, -120, 120, -140, 0, 44, { hold: true })];
  f.hosts[1].regiments = [...line('rider', 5, 66, -60, 60, 128, PI, 12, { hold: true }), ...line('foot', 2, 160, -130, 130, 110, PI, 32, { hold: true }), ...line('archer', 2, 110, -120, 120, 140, PI, 44, { hold: true })];
};
const headon = {
  title: 'Head on in the storm', say: 'Then the weather turned', key: 'ford-storm', place: 'ford', secs: 80, tweak: STORM_FORD, at: [0, -118, 0], mood: ['storm', 'after'], light: { az: 1.1, end: {} }, build: smoke([[-150, 40], [170, -30]]),
  shots: () => [S(5, move({ a: [40, 1.4, 118], b: [20, 1.3, 117], la: [-6, 2.4, 128], fov: 24 })), S(4.5, move({ a: [-34, 1.6, -118], b: [-16, 1.8, -117], la: [2, 2.6, -124], fov: 28 })), S(4, rel({ from: [2.6, 2.4, 5], to: [2.2, 2.6, 4], look: [0, 2.8, 0], fov: 34 }))],
  *act({ show }) {
    yield* wait(8); show.bolt(); yield* wait(4.5); follow(of(0, RIDER)); go([[0, -90, 'trot'], [0, -60, 'canter'], [0, 120, 'gallop']]); yield* wait(1); show.bolt();
    sendTo(of(1, RIDER), (r, i) => [r.spec.x, -200, PI]);
    shots([S(3.4, front({ who: nth(1, RIDER, 2), d: 80, fov: 11, side: -3 })), S(3.4, lead(15, 1.8, 28, 3)), S(3, front({ who: nth(1, RIDER, 1), d: 60, fov: 15, side: 4 })), S(9, chase(11, 3.4, 44))]);
    yield* until(() => { const r = nth(1, RIDER, 2)(); return !r || r.cz - Z() < 24; }, 14);
    show.bolt(); shots([S(4.2, rel({ from: [9, 1.5, 6], to: [7, 1.7, 2], look: [0, 2, 3], fov: 46 }), { slow: 0.32 }), S(3.4, chase(8, 2.7, 56), { slow: 0.6 }), S(3.5, move({ a: () => [X() + 14, 1.4, Z() + 26], la: () => [X(), 1.8, Z()], fov: 36 }), { slow: 0.6 })]);
    yield* until(() => Z() > 60, 12); go([[10, 78, 'canter'], [30, 70, 'canter'], [36, 40, 'canter'], [30, 26, 'trot']]); free(of()); yield* wait(3);
    shots([S(5, orbit({ r: [12, 20], h: [2, 6], a: 2, w: 0.2, fov: 44 }))]); yield* wait(2.5);
    yield* cast('Y', nearest(1), { shot: [S(3.6, strike(), { slow: 0.4 }), S(4, flank(9, 1.7, 40))] }); yield* wait(4.5);
    go([[0, 20, 'canter'], [-50, 14, 'canter'], [-100, 6, 'canter']]); yield* cast('X', nearest(1), { shot: [S(3.4, strike({ r: 14 }), { slow: 0.45 }), S(5, chase(10, 3.2, 46)), S(8, move({ a: [-120, 3, 30], b: [-150, 22, 50], la: [20, 3, 0], fov: [34, 46] }))] }); yield* wait(14);
  },
};
// the river line at first light, seen from a walking horse
const RIVER_LINE = (f) => { for (const h of f.hosts) for (const r of h.regiments) { r.x *= 0.52; if (r.role === 'rider') r.x *= 1.15; } f.warmup = 26; f.spawn = { x: -150, z: -40, yaw: 1.3 }; };
const riverwalk = {
  title: 'The long way round', say: 'He was only passing through', key: 'ford-river', place: 'ford', secs: 72, tweak: RIVER_LINE, at: [-128, -26, 1.4], mood: ['fore', 'dawn'], light: { az: 1.2, end: {} }, hand: 0.2, build: smoke([[-60, -80, 1, 'fire'], [40, -84, 1, 'fire'], [120, 90]]),
  shots: () => [S(9, move({ a: [-150, 2, -44], b: [-128, 1.6, -44], la: [-90, 2, -10], fov: 26 })), S(8, flank(11, 1.9, 30, [3, -2])), S(9, move({ a: [-60, 1.7, -44], b: [-40, 2.2, -42], la: [-64, 2, 0], lb: [-30, 2, 4], fov: 24 })), S(8, lead(9, 2.2, 32, -2)), S(8, chase(12, 3.6, 38)), S(9, orbit({ r: [14, 26], h: [2, 9], a: 3.4, w: 0.1, fov: 38 })), S(7, flank(-13, 1.9, 26, [2, -2])), S(12, move({ a: [60, 4, -60], b: [90, 24, -80], la: () => [X(), 2, Z()], lb: [-20, 0, 10], fov: [24, 40] }))],
  *act() { go([[-80, -20, 'walk'], [-20, -18, 'walk'], [30, -14, 'walk'], [80, -20, 'walk'], [160, -30, 'walk']]); yield* wait(68); },
};
// thunder, fire and wind along the bank
const stormplay = {
  title: 'Thunder on the bank', say: 'Page two was no better', key: 'ford-river2', place: 'ford', secs: 70, tweak: RIVER_LINE, at: [-150, -52, 1.4], mood: ['storm', 'storm'], light: { az: 0.9 }, build: smoke([[60, 70], [-90, 60, 1.2]]),
  shots: () => [S(5, move({ a: [-126, 1.2, -46], b: [-120, 1.4, -44], la: () => [X(), 2.2, Z()], fov: 30 })), S(5, lead(10, 1.8, 34))],
  *act() { go([[-100, -48, 'canter'], [-40, -44, 'canter']], 'on'); yield* wait(5); yield* mischief(['Y', 'X', 'B', 'X', 'Y', 'X'], [[-40, -44], [30, -46], [90, -40], [40, -62], [-60, -58], [-110, -44], [-40, -40]], 1); shots([S(9, move({ a: () => [X() + 20, 3, Z() - 14], b: () => [X() + 30, 22, Z() - 40], la: () => [X(), 2, Z() + 6], fov: 42 }))]); yield* wait(8); },
};
function* mischief(keys, loop, side = null, rest = 4.6) { // gallop a loop and spoil things for whoever is nearest
  let i = 0; const again = () => go([...loop.slice(i % loop.length), ...loop].map((p) => [p[0], p[1], 'gallop'])); again();
  const rides = [() => S(5, chase(9, 3.2, 50)), () => S(5, lead(11, 1.8, 34, W.range(-3, 3))), () => S(5, flank(W.pick([10, -10]), 1.7, 36, [5, -4])), () => S(4, pass({ ahead: 36, side: W.pick([2.6, -2.6]), u: 0.5 })), () => S(4, hoof(W.pick([1.8, -1.8])))]; let n = Math.floor(W.rnd() * 5);
  for (const k of keys) { yield* cast(k, nearest(side, 18), { shot: k === 'B' ? [S(3.4, rel({ from: [4, 2.6, -8], to: [3, 2.2, -6], look: [0, 1.6, 16], fov: 50 }), { slow: 0.4 }), rides[n++ % 5]()] : [S(k === 'Y' ? 3 : 3.6, strike({ r: W.range(13, 19) }), { slow: 0.42 }), rides[n++ % 5](), rides[n++ % 5]()] }); yield* wait(rest); }
}

// ================================================================== the muddy field between two woods
const BOWS = (f) => {
  f.warmup = 0.5; f.spawn = { x: -96, z: -112, yaw: 1.5 };
  f.hosts[0].regiments = [R('archer', 132, -72, -152, 0, 44), R('archer', 132, 0, -152, 0, 44), R('archer', 132, 72, -152, 0, 44), R('foot', 110, 0, -172, 0, 40), R('rider', 60, -60, -196, 0, 12), R('rider', 60, 0, -200, 0, 12), R('rider', 60, 60, -196, 0, 12)];
  f.hosts[1].regiments = [...line('rider', 4, 64, -66, 66, 70, PI, 12, { hold: true }), ...line('foot', 4, 170, -72, 72, 20, PI, 30, { heavy: true, hold: true })];
};
const R = (role, n, x, z, face, cols, extra = {}) => ({ role, n, x, z, face, cols, hold: true, ...extra });
const arrows = {
  title: 'Under the arrows', say: 'Hollowmere, raining arrows', key: 'bows', place: 'longbow', secs: 84, tweak: BOWS, at: [-96, -118, 1.5], mood: ['grey', 'after'], light: { az: 0.5, end: { bow: 1 } }, build: smoke([[100, 120], [-110, 90]]),
  shots: () => [S(5.5, move({ a: [-70, 1.7, -147], b: [-34, 1.7, -147], la: [-40, 1.8, -153], lb: [0, 1.8, -153], fov: 36 })), S(3.4, arrow(0)), S(4, flank(11, 1.8, 34, [5, -4])), S(4, move({ a: [-20, 1.3, -96], la: () => [X(), 2, Z()], fov: 30 }))],
  *act() {
    for (const r of of(0, BOW)) r.volleyT = 4.6 + W.rnd() * 0.5; yield* wait(5); go([[-60, -112, 'canter'], [0, -104, 'gallop'], [60, -100, 'gallop'], [86, -92, 'canter'], [80, -76, 'canter'], [40, -70, 'canter']]); yield* wait(3);
    sendTo(of(1, RIDER), (r) => [r.spec.x, -170, PI]); yield* wait(5.5);
    shots([S(4, front({ who: nth(1, RIDER, 2), d: 70, fov: 12, side: 3 })), S(3.6, chase(10, 3.4, 46)), S(3, arrow(0))]); yield* until(() => { const r = nearest(1, 0)(); return !r || of(1, RIDER).some((q) => q.cz < -10); }, 12);
    const kn = () => of(1, RIDER).sort((a, b) => Math.hypot(a.cx - X(), a.cz - Z()) - Math.hypot(b.cx - X(), b.cz - Z()))[0];
    yield* cast('X', kn, { shot: [S(3.4, strike({ r: 15 }), { slow: 0.4 }), S(3, flank(10, 1.7, 36))] }); go([[0, -80, 'gallop'], [-40, -86, 'gallop'], [-80, -96, 'canter']]); yield* wait(2.4);
    yield* cast('Y', kn, { shot: [S(3, strike({ r: 18 }), { slow: 0.4 }), S(3, lead(11, 1.8, 34)), S(3, arrow(0))] }); yield* wait(3); yield* cast('B', kn, { shot: [S(3, rel({ from: [4, 2.6, -8], to: [3, 2.2, -6], look: [0, 1.6, 16], fov: 50 }), { slow: 0.45 }), S(5, chase(10, 3.4, 44))] });
    yield* wait(3.5); free(of(1, RIDER)); go([[-60, -130, 'canter'], [0, -128, 'canter'], [0, -100, 'canter'], [0, 120, 'gallop']]); yield* wait(4.5); follow(of(0, RIDER), { back: 5 });
    shots([S(4.5, lead(15, 2, 28, -3)), S(3.5, pass({ ahead: 36, side: 2.6, u: 0.4 })), S(8, chase(10, 3.4, 46))]); yield* until(() => Z() > -14, 16);
    shots([S(4, rel({ from: [6, 1.8, 9], to: [4, 1.7, 5], look: [0, 2.2, -2], fov: 42 }), { slow: 0.35 }), S(4, chase(8, 2.8, 52), { slow: 0.7 })]); yield* until(() => Z() > 66, 12); free(of()); go([[20, 100, 'canter'], [50, 96, 'trot']]); shots([S(11, move({ a: () => [X() + 11, 1.8, Z() + 5], b: () => [X() + 30, 9, Z() + 15], la: () => [X(), 4.4, Z()], lb: () => [X() - 10, 12, Z() - 5], fov: [50, 60] }))]); yield* wait(10.5);
  },
};
const woodwalk = {
  title: 'Leaves', say: 'Mind the leaves', key: 'wood', place: 'longbow', secs: 70, tweak: (f) => { f.warmup = 16; f.hosts[1].regiments.forEach((r) => { r.z -= 100; }); f.spawn = { x: -146, z: -40, yaw: 0 }; }, at: [-134, -120, 0.1], mood: ['wood', 'wood'], light: { az: 0.2 }, hand: 0.2,
  shots: () => [S(9, move({ a: [-150, 1.6, -96], b: [-146, 2.0, -92], la: () => [X(), 2.2, Z()], fov: 28 })), S(8, lead(9, 2.1, 32, 2)), S(9, flank(12, 2.0, 28, [2, -2])), S(3.4, arrow(0)), S(9, chase(12, 3.4, 36)), S(8, move({ a: () => [X() - 12, 2, Z() + 6], b: () => [X() - 9, 2.6, Z() + 4], la: () => [X() + 6, 1.8, Z()], fov: 34 })), S(9, orbit({ r: [12, 20], h: [2, 6], a: 4.4, w: 0.1, fov: 38 })), S(12, move({ a: [-150, 6, 60], b: [-120, 30, 80], la: () => [X(), 2, Z()], lb: [0, 0, -40], fov: [28, 44] }))],
  *act() { go([[-126, -70, 'walk'], [-120, -20, 'walk'], [-122, 30, 'walk'], [-128, 80, 'walk']]); yield* wait(60); },
};
const woodplay = {
  title: 'Knights in the mud', say: 'Somebody had to help', key: 'wood2', place: 'longbow', secs: 66, tweak: (f) => { f.warmup = 20; f.hosts[1].regiments.forEach((r) => { r.z -= 110; }); }, at: [-90, -90, 1.2], mood: ['grey', 'after'], light: { az: 0.4, end: {} }, build: smoke([[90, 60], [-90, 90]]),
  shots: () => [S(5, front({ who: nth(1, FOOT, 1), d: 44, fov: 18, side: 3 })), S(4, lead(11, 1.8, 34))],
  *act() { go([[-60, -100, 'canter'], [0, -104, 'gallop']], 'on'); yield* wait(6); yield* mischief(['X', 'B', 'Y', 'X', 'B', 'Y'], [[0, -106], [70, -104], [96, -60], [104, 0], [96, -50], [40, -108], [-60, -106], [-100, -60]], 1); shots([S(9, orbit({ r: [16, 36], h: [3, 20], a: 1, w: 0.12, fov: 44 }))]); yield* wait(8); },
};

// ================================================================== the steppe and the ring of wagons
const RING = (f) => { f.warmup = 14; f.spawn = { x: -230, z: -190, yaw: 0.9 }; const h = f.hosts[0].regiments; h.push(...line('horsebow', 4, 56, -300, -190, -215, 0.88, 12, { circle: 0 })); };
const inring = (r0, a, n, st, pc) => Array.from({ length: n }, (_, i) => { const q = a + st * (i + 1); return [Math.sin(q) * r0, Math.cos(q) * r0, pc, 4]; });
const wagons = {
  title: 'Over the wagons', say: 'The Ring of Wagons', key: 'ring', place: 'steppe', secs: 88, tweak: RING, at: [-236, -196, 0.88], mood: ['golden', 'golden'], light: { az: 2.6, elev: 0.2, dens: 0.0006 }, reach: 80, build: smoke([[24, 30], [-20, -30], [40, -20]]),
  shots: () => [S(6, move({ a: [-190, 3, -120], b: [-160, 5, -110], la: [0, 4, 0], fov: 20 })), S(4.5, lead(11, 1.9, 30, -2)), S(4, flank(15, 1.9, 34, [8, -5]))],
  *act() {
    const pack = of(0, HORSEBOW).filter((r) => !r.spec.circle); sendTo(pack, (r) => [r.spec.x, r.spec.z, 0.88], 'hold'); yield* wait(5); follow(pack, { back: 15, gap: 40, mode: 'circle', boost: 1.55 }); go([[-200, -166, 'canter'], [-150, -124, 'gallop'], [-90, -76, 'gallop'], [0, 0, 'gallop']]);
    yield* wait(9); shots([S(4, pass({ ahead: 38, side: 3, u: 0.5 })), S(3.6, hoof(1.9)), S(12, chase(10, 3.4, 46))]); yield* until(() => rad() < 96, 20); pack.forEach((r) => { r.order = null; r.spec = { ...r.spec, circle: 112 }; });
    shots([S(6, move({ a: () => [-44, 1.3, -30], la: () => [X(), 2, Z()], fov: 42 }))]); yield* until(() => rad() < 64, 10); slowmo(0.35, 3.4); yield* until(() => rad() < 58.5, 5); jump(); yield* wait(2.6); const a = Math.atan2(X(), Z()); yield* until(() => !P().air, 3);
    go([...inring(43.5, a, 9, 0.3, 'canter')]); shots([S(4.5, chase(8, 3, 54)), S(4, flank(-7, 1.7, 44, [3, -3])), S(9, orbit({ c: () => [0, 0, 0], r: [70, 62], h: [16, 26], a: a + 1.5, w: 0.14, fov: 44 }))]);
    yield* until(() => R_.i >= 5, 14); yield* cast('B', [0, 0], { shot: [S(3, rel({ from: [-3, 2.8, -8], to: [-2, 2.4, -6], look: [4, 1.6, 12], fov: 54 }), { slow: 0.45 }), S(6, chase(9, 3.2, 50))] }); yield* until(() => R_.done || R_.i >= 9, 12);
    const b = Math.atan2(X(), Z()) + 0.35; go([[Math.sin(b) * 150, Math.cos(b) * 150, 'gallop']], 'on'); yield* until(() => rad() > 45.4, 5); jump(); shots([S(3.4, rel({ from: [6, 0.9, 10], to: [5, 1, 7], look: [0, 1.6, 0], fov: 46 }), { slow: 0.35 }), S(4, chase(10, 3.2, 48))]);
    yield* wait(4); follow(pack, { back: 15, gap: 44, mode: 'circle', boost: 1.55 }); go([[Math.sin(b) * 320, Math.cos(b) * 320, 'gallop']], 'on'); yield* wait(3); shots([S(5, lead(16, 2.2, 28, -4)), S(5, flank(18, 2, 30, [6, -6])), S(9, move({ a: () => [X() + 30, 6, Z() + 26], b: () => [X() + 40, 26, Z() + 40], la: () => [X(), 2, Z()], fov: 40 }))]); yield* wait(16);
  },
};
const windriders = {
  title: 'Racing the wind riders', say: 'Racing the wind riders', key: 'wind', place: 'steppe', secs: 74, at: [-520, 160, 1.57], mood: ['sunset', 'dusk'], light: { az: 3.3, dens: 0.0007, end: { az: 3.3, stars: 0.8, exposure: 1.6, sunI: 2.6 } }, reach: 90,
  tweak: (f) => { f.warmup = 6; f.hosts[0].regiments.push(...line('horsebow', 6, 52, 0, 0, 0, 0, 13, { hold: true }).map((r, i) => ({ ...r, x: -545, z: 60 + i * 40, face: 1.57 }))); },
  shots: () => [S(6, move({ a: [-470, 1.5, 150], b: [-474, 1.8, 158], la: [-530, 3, 164], fov: 22 })), S(5, rel({ from: [-3.4, 2.2, 5.4], to: [-2.6, 2.5, 4.4], look: [0, 2.6, 0], fov: 38 }))],
  *act() {
    const pack = of(0, HORSEBOW).filter((r) => r.spec.hold); yield* wait(6); go([[-440, 160, 'trot'], [-380, 168, 'canter'], [-200, 180, 'gallop'], [-40, 210, 'gallop'], [120, 260, 'gallop'], [260, 330, 'gallop'], [380, 420, 'gallop'], [470, 470, 'canter']]); yield* wait(2); follow(pack, { back: 13, gap: 38, mode: 'circle', boost: 1.6 });
    yield* wait(3); shots([S(5, lead(15, 2, 26, -3)), S(5, flank(18, 2, 30, [8, -6])), S(3.6, pass({ ahead: 44, side: 3, u: 0.45 })), S(5, front({ who: () => pack[2], d: 80, fov: 13, side: 4 })), S(5, chase(12, 3.6, 42)), S(3.6, hoof(-1.9)), S(6, orbit({ r: [22, 34], h: [4, 14], a: 0.4, w: 0.2, fov: 44 })), S(5, flank(-16, 2, 28, [5, -5])), S(6, lead(20, 2.6, 22, 5)), S(12, move({ a: () => [X() + 26, 3, Z() + 18], b: () => [X() + 44, 16, Z() + 30], la: () => [X() - 6, 3, Z() - 4], fov: [38, 46] }))]); yield* wait(53);
  },
};
const starwalk = {
  title: 'Campfires', say: 'Nobody slept much', key: 'camp', place: 'steppe', secs: 70, at: [262, 176, 0.9], mood: ['dusk', 'night'], light: { az: 2.2, stars: 1, end: { moon: 0, cloud: 0.12, stars: 1, exposure: 1.4 } }, hand: 0.2,
  tweak: (f) => { f.warmup = 10; f.hosts[0].regiments.push(...line('rider', 3, 48, 330, 400, 196, 2.6, 12, { hold: true }), ...line('foot', 3, 60, 300, 330, 262, 1.6, 12, { hold: true })); f.hosts[0].regiments.forEach((r) => { if (r.circle) r.fire = true; }); },
  build: ({ show }) => { for (const [x, z] of [[290, 200], [322, 226], [350, 250], [306, 244], [372, 222], [396, 262], [342, 284]]) show.burn(x, z, 0.8, 'fire'); },
  shots: () => [S(9, move({ a: [280, 1.4, 206], b: [286, 1.7, 208], la: () => [X(), 2.2, Z()], fov: 30 })), S(8, lead(8, 2.2, 34, 2)), S(9, flank(-10, 1.9, 32, [2, -2])), S(9, move({ a: [318, 1.0, 214], b: [326, 1.3, 216], la: [322, 1.6, 228], lb: [340, 2.4, 240], fov: 36 })), S(8, chase(11, 3, 40)), S(9, orbit({ r: [13, 22], h: [1.6, 5], a: 5, w: 0.1, fov: 42, up: 4 })), S(20, move({ a: () => [X() - 8, 3, Z() - 14], b: () => [X() - 14, 26, Z() - 34], la: () => [X(), 6, Z()], lb: () => [X() + 10, 44, Z() + 40], fov: [40, 56] }))],
  *act() { go([[290, 188, 'walk'], [312, 212, 'walk'], [336, 236, 'walk'], [360, 246, 'walk'], [400, 280, 'walk']]); yield* wait(68); },
};
const steppeplay = {
  title: 'Wagon trouble', say: 'They had started it', key: 'ring2', place: 'steppe', secs: 66, tweak: (f) => { f.warmup = 14; f.hosts[0].regiments.forEach((r) => { if (r.circle) r.fire = true; }); }, at: [-150, -40, 0.4], mood: ['sunset', 'dusk'], light: { az: 3.0, end: { az: 3.0 } }, reach: 80, build: smoke([[10, 34], [-30, -20]]),
  shots: () => [S(5, move({ a: [-190, 2, -60], b: [-180, 3, -50], la: [0, 3, 0], fov: 22 })), S(4, chase(9, 3.2, 48))],
  *act() { const L = Array.from({ length: 12 }, (_, i) => { const a = -1.4 + i * 0.52; return [Math.sin(a) * 86, Math.cos(a) * 86]; }); go(L.map((p) => [...p, 'gallop']), 'on'); yield* wait(6); yield* mischief(['X', 'Y', 'X', 'B', 'Y', 'X'], L); shots([S(9, orbit({ c: () => [0, 0, 0], r: [90, 120], h: [10, 34], a: 1, w: 0.1, fov: 44 }))]); yield* wait(8); },
};

// ================================================================== the pass at night
const mx = (z) => 40 * Math.sin(z / 260) * Math.min(1, Math.max(0, (Math.abs(z) - 60) / 190));
const LANE = (warm = 34) => (f) => {
  f.warmup = warm; f.spawn = { x: 34, z: 330, yaw: PI };
  const rows = []; for (const [z, t] of [[78, 0.25], [150, 0.3], [205, 0.3], [262, 0.35]]) for (const x of [-62, -32, 32, 62]) rows.push({ role: 'foot', n: 130, x: mx(z) + x, z, face: PI, cols: 20, torches: t, ...(z > 140 ? { hold: true } : {}) });
  f.hosts[1].regiments = [...rows, ...line('archer', 2, 110, -46, 46, 104, PI, 30, { fire: true, hold: true }), ...line('foot', 5, 150, -78, 78, 34, PI, 26, { torches: 0.22 }), ...line('foot', 4, 150, -66, 66, 52, PI, 26, { torches: 0.22 })];
};
const RUMBLE = ({ show }) => { for (const [x, z, s, k] of [[mx(230) + 14, 230, 1.1, 'fire'], [mx(170) - 14, 170, 1.1, 'fire'], [15, 120, 1.1, 'fire'], [-15, 84, 1.2, 'fire'], [-58, 30, 1.5, 'fire'], [64, 28, 1.4, 'fire'], [-40, -40, 1.3, 'smoke'], [50, -60, 1.4, 'smoke']]) show.burn(x, z, s, k); };
const ladders = {
  title: 'Night of ladders', say: 'The wall, a little after ten', key: 'lane', place: 'pass', secs: 84, tweak: LANE(), at: [mx(330), 330, PI], mood: ['ember', 'snownight'], light: { az: -1.4, end: { az: -1.0 } }, build: RUMBLE,
  shots: () => [S(6, move({ a: [mx(290) - 8, 3, 290], b: [mx(270) - 4, 8, 270], la: [0, 14, 0], fov: 26 })), S(4.5, lead(10, 1.9, 34, -2)), S(3.6, pass({ ahead: 40, side: 3, u: 0.5 }))],
  *act({ show }) {
    const L = [300, 250, 200, 150, 110, 80].map((z) => [mx(z), z, 'gallop', 9]); yield* wait(4); go(L); yield* wait(9.6); shots([S(4.5, chase(9, 3, 50)), S(3.6, hoof(1.8)), S(9, flank(9, 1.7, 40, [5, -4]))]); yield* until(() => Z() < 92, 22); go([[-10, 74, 'canter'], [-40, 70, 'canter']]);
    yield* cast('X', [-48, 1], { shot: [S(3.8, strike({ r: 24, h: 3.4, up: 6, fov: 48 }), { slow: 0.5 }), S(4, flank(-9, 1.8, 40))] }); yield* wait(4.4); go([[0, 66, 'canter'], [50, 70, 'canter']]);
    yield* cast('Y', [40, 1], { shot: [S(3, strike({ r: 24, h: 3.4, up: 6, fov: 48 }), { slow: 0.45 }), S(4, lead(10, 2, 36)), S(5, move({ a: [-90, 20, 12], b: [-60, 20, 12], la: [-20, 14, 3], lb: [30, 14, 2], fov: 40 }))] }); yield* wait(9.5); show.bolt();
    go([[20, 60, 'gallop'], [-40, 58, 'gallop'], [-70, 74, 'canter'], [-20, 86, 'canter']]); yield* cast('X', [-6, 1], { shot: [S(3.4, strike({ r: 24, h: 3.4, up: 6, fov: 48 }), { slow: 0.5 }), S(4, chase(9, 3, 48))] }); yield* wait(6); yield* cast('Y', [-62, 0], { shot: [S(3, strike({ r: 24, h: 3.4, up: 6, fov: 48 }), { slow: 0.4 }), S(5, orbit({ r: [12, 18], h: [2, 5], a: 3, w: 0.16, fov: 42 })), S(12, move({ a: [30, 12, 110], b: [44, 46, 190], la: [0, 12, 0], fov: [36, 46] }))] }); yield* wait(17);
  },
};
const torchwalk = {
  title: 'Queue for the wall', say: 'There was a queue', key: 'lane2', place: 'pass', secs: 72, tweak: LANE(30), at: [mx(316), 316, PI], mood: ['snownight', 'aurora'], light: { az: -1.0, end: { az: -0.6 } }, hand: 0.2, build: RUMBLE,
  shots: () => [S(9, lead(10, 2.2, 30, -2)), S(8, flank(10, 1.9, 32, [2, -2])), S(9, move({ a: [mx(262) - 24, 1.7, 246], b: [mx(262) - 34, 1.9, 246], la: [mx(262) - 34, 1.8, 262], lb: [mx(262) - 50, 1.8, 262], fov: 30 })), S(9, chase(12, 3.2, 40)), S(8, flank(-9, 2, 34, [2, -2])), S(9, orbit({ r: [13, 20], h: [1.6, 5], a: 0.4, w: 0.1, up: 4, fov: 44 })), S(22, move({ a: () => [X() + 8, 4, Z() + 16], b: () => [X() + 14, 30, Z() + 50], la: () => [X(), 6, Z() - 10], lb: () => [X(), 60, Z() - 120], fov: [42, 58] }))],
  *act() { go([290, 262, 236, 210, 180, 150].map((z) => [mx(z), z, 'walk', 4])); yield* wait(70); },
};
const wallplay = {
  title: 'Knocking', say: 'He did knock first', key: 'lane3', place: 'pass', secs: 62, tweak: LANE(40), at: [0, 120, PI], mood: ['snownight', 'snownight'], light: { az: -0.9 }, build: RUMBLE,
  shots: () => [S(4.5, move({ a: [10, 1.6, 84], la: () => [X(), 2.4, Z()], fov: 36 })), S(4, chase(9, 3, 48))],
  *act({ show }) { const wall = (x) => [S(3.2, strike({ r: 24, h: 3.4, up: 6, fov: 48 }), { slow: 0.45 })]; const L = [[-10, 78], [-60, 72], [-80, 80], [0, 86], [70, 74], [80, 84], [0, 70]]; go(L.map((p) => [...p, 'gallop'])); yield* wait(5); let i = 0;
    for (const [k, x] of [['X', -30], ['Y', -60], ['X', 10], ['Y', 60], ['X', 44]]) { yield* cast(k, [x, 1], { shot: [...wall(x), [S(4, lead(10, 1.9, 36)), S(4, flank(9, 1.8, 38)), S(4, chase(9, 3, 48)), S(4, hoof()), S(4, lead(10, 2, 34, 3))][i++]] }); if (R_.done) go(L.map((p) => [...p, 'gallop'])); yield* wait(4); if (i === 3) show.bolt(); } shots([S(9, move({ a: [30, 10, 100], b: [40, 40, 170], la: [0, 12, 0], fov: [36, 46] }))]); yield* wait(8.5); },
};
// the road up the valley is kept open: no pines on it
const CLEAR = ({ G }) => { for (const o of G.world.root.children) if (o.isInstancedMesh && o.userData.kind === 'tree') { const a = o.instanceMatrix.array; for (let i = 0; i < o.count; i++) { const x = a[i * 16 + 12], z = a[i * 16 + 14]; if (z > 520 && Math.abs(x - mx(z)) < 24) for (let k = 0; k < 12; k++) a[i * 16 + k] = 0; } o.instanceMatrix.needsUpdate = true; } };
const northlights = {
  title: 'Up the valley', say: 'Home, by the scenic route', key: 'valley', place: 'pass', secs: 62, tweak: (f) => { f.warmup = 0.2; f.hosts[1].regiments = line('rider', 3, 44, mx(560) - 28, mx(560) + 28, 548, 0, 11, { hold: true }); f.hosts[0].regiments = f.hosts[0].regiments.slice(0, 4); f.hosts[1].reserves = []; }, at: [mx(580), 580, 0], build: CLEAR, mood: ['aurora', 'aurora'], light: { az: 0.9 }, reach: 80,
  shots: () => [S(6, move({ a: () => [X() + 4, 1.3, Z() + 12], b: () => [X() + 3, 1.5, Z() + 9], la: () => [X(), 2.4, Z()], fov: 36 }))],
  *act() { const pack = of(1, RIDER); yield* wait(5); go([600, 640, 680, 720, 760, 790].map((z, i) => [mx(z), z, i ? 'canter' : 'trot', 8])); yield* wait(1.5); follow(pack, { back: 7, gap: 26, boost: 1 }); shots([S(7, lead(15, 1.6, 36, -3)), S(6, rel({ from: [6, 1.1, 8], to: [4, 1.3, 5], look: [0, 3, 0], fov: 50 })), S(6, flank(13, 1.2, 44, [5, -4])), S(4, hoof()), S(24, move({ a: () => [X() + 6, 1.8, Z() + 16], b: () => [X() + 10, 7, Z() + 34], la: () => [X(), 4, Z()], lb: () => [X(), 60, Z() - 130], fov: [48, 62] }))]); yield* wait(26); go([[mx(796), 796, 'walk']]); yield* wait(16); },
};

// ================================================================== home by the sea
const home = {
  title: 'Home for breakfast', say: 'Home in time for breakfast', key: 'home', place: 'home', secs: 60, at: [-372, -9, 1.57], mood: ['pink', 'dawn'], light: { az: 1.1, shafts: 0.35, mist: 0.15, end: { az: 1.0, shafts: 0.3, mist: 0.1, dens: 0.0009 } }, tweak: () => {}, build: smoke([[-10, -36, 0.4, 'fire']]),
  shots: () => [S(7, move({ a: [-335, 1.0, 1], b: [-332, 1.2, -1], la: () => [X(), 2.2, Z()], fov: 28 })), S(6, flank(-14, 1.6, 34, [6, -5])), S(6, lead(11, 1.7, 32, -2)), S(4, hoof(-1.8)), S(7, chase(12, 3.2, 44)), S(8, flank(-11, 1.3, 36, [5, -4])), S(20, move({ a: () => [X() - 7, 2, Z() - 11], b: () => [X() - 20, 11, Z() - 34], la: () => [X() + 1, 2.4, Z()], lb: () => [X() + 8, 5, Z() + 20], fov: [38, 48] }))],
  *act() { yield* wait(1); go([[-320, -7, 'canter'], [-260, -5, 'canter'], [-200, -6, 'canter'], [-160, -8, 'trot'], [-130, -9, 'walk'], [-104, -9, 'walk']]); yield* wait(47); },
};

// the same places met again in the long version keep their own words
const again = (c, o) => ({ ...c, ...o });
export const RUNS = {
  charge: { title: 'The charge', chapters: [sunrise, arrows, wagons, ladders] },
  stroll: { title: 'A walk through the war', chapters: [riverwalk, woodwalk, starwalk, torchwalk] },
  meddle: { title: 'Meddling', chapters: [stormplay, woodplay, steppeplay, wallplay] },
  saga: { title: 'The long day', chapters: [riverwalk, sunrise, headon, again(stormplay, { mood: ['storm', 'after'] }), woodwalk, arrows, woodplay, wagons, steppeplay, windriders, starwalk, ladders, torchwalk, wallplay, northlights, home] },
};
