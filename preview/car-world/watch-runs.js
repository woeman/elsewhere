// Watch me play: what gets driven. Each chapter is one car, one piece of the map, one kind of light.
// path: [road, from, to] in fractions of that road (the ring may run past 1), or a list of points for open ground.
// drift: how sideways (0 none, 1 plenty). pace: how close to the tyres' limit. top: mph. season: 0 spring, 1 summer, 2 autumn, 3 winter.
const quick = ['chase', 'low', 'side', 'lead', 'track', 'track', 'drone', 'front', 'wheel', 'heli', 'bonnet'];
const showy = ['side', 'lead', 'track', 'track', 'drone', 'front', 'top', 'low', 'chase', 'wheel'];
const icy = ['side', 'lead', 'drone', 'top', 'heli', 'front', 'low', 'wheel', 'close'];
const calm = ['far', 'track', 'far', 'drone', 'side', 'close', 'heli', 'front', 'chase', 'lead'];
const ring = (cx, cz, rx, rz, turns, a0 = 0, dir = 1) => Array.from({ length: Math.round(turns * 8) + 1 }, (_, i) => [cx + Math.sin(a0 + dir * i * Math.PI / 4) * rx, cz + Math.cos(a0 + dir * i * Math.PI / 4) * rz]);
const eight = (cx, cz, a, b, turns) => Array.from({ length: Math.round(turns * 12) + 1 }, (_, i) => { const t = i * Math.PI / 6; return [cx + a * Math.sin(t), cz + b * Math.sin(2 * t)]; });

const CASTLE = [150, -165], STONES = [900, -10], LIGHT = [850, 838]; // see: what the far cameras try to keep in the picture

export const RUNS = {
  shots: { quick, showy, calm },
  styles: {
    hoon: { title: 'Sideways', shots: showy, rhythm: 0.85, chapters: [
      { title: 'The pass, sideways', say: 'The pass, sideways', car: 'thunder', season: 2.2, mood: ['gold', 'sunset'], drift: 1, pace: 0.92, top: 95, legs: [{ path: [['ring', 0.292, 0.425]], secs: 46, open: 'lead' }] },
      { title: 'The loch froze', say: 'The loch froze', car: 'taiga', season: 3.2, mood: ['morning', 'day'], drift: 1, pace: 0.95, top: 60, shots: icy, legs: [{ path: [ring(-220, -150, 46, 42, 1.6, 2)], half: 14, secs: 22, open: 'drone' }, { path: [eight(-200, -150, 95, 38, 2)], half: 14, secs: 26, open: 'side' }] },
      { title: 'Forest stage', say: 'Forest stage', car: 'taiga', season: 2.3, mood: ['morning', 'morning'], drift: 1, pace: 0.95, top: 100, legs: [{ path: [['stage', 0.02, 0.6]], secs: 52, open: 'drone' }] },
      { title: 'Three jumps', say: 'Three jumps', car: 'kestrel', season: 1.2, mood: ['day', 'day'], drift: 0, pace: 1, top: 125, legs: [
        { path: [['ring', 0.045, 0.1]], secs: 16, v0: 40, open: 'low' }, { path: [['ring', 0.795, 0.86]], secs: 17, v0: 40, open: 'side', mood: ['gold', 'gold'] }, { path: [['stage', 0.33, 0.56]], secs: 20, v0: 26, top: 90, drift: 1, open: 'chase', season: 2.2, mood: ['gold', 'gold'] }] },
      { title: 'Fresh snow', say: 'Fresh snow', car: 'moss', season: 3.2, mood: ['snow', 'snow'], drift: 1, pace: 0.92, top: 85, legs: [{ path: [['stage', 0.46, 0.14]], secs: 34, open: 'track' }] },
      { title: 'Last light', say: 'Last light', car: 'comet', season: 3.2, mood: ['sunset', 'dusk'], drift: 1, pace: 0.95, top: 60, shots: icy, legs: [{ path: [eight(-190, -150, 105, 42, 3)], half: 14, secs: 46, open: 'heli' }] },
    ] },
    // slow roads and old cars: far cameras, long shots, nobody in a hurry
    sunday: { title: 'Sunday drive', shots: calm, rhythm: 1.55, chapters: [
      { title: 'Early, with the mist in', say: 'Early, with the mist in', car: 'brackley', season: 0.3, mood: ['mist', 'morning'], drift: 0, pace: 0.6, top: 42, legs: [{ see: CASTLE, path: [['glen', 0.06, 0.62]], secs: 58, open: 'far' }] },
      { title: 'Past the standing stones', say: 'Past the standing stones', car: 'comet', season: 1.2, mood: ['morning', 'day'], drift: 0, pace: 0.6, top: 40, legs: [{ see: STONES, path: [['moor', 0.95, 0.05]], secs: 42, open: 'drone' }] },
      { title: 'One road, one year', say: 'One road, one year', car: 'brackley', season: 0.4, year: 3.0, mood: ['day', 'day'], drift: 0, pace: 0.6, top: 45, legs: [{ path: [['ring', 0.135, 0.31]], secs: 72, open: 'far' }] },
      { title: 'Down to the lighthouse', say: 'Down to the lighthouse', car: 'brackley', season: 1.6, mood: ['gold', 'dusk'], drift: 0, pace: 0.6, top: 46, legs: [{ see: LIGHT, path: [['ring', 0.72, 0.895]], secs: 78, open: 'far' }] },
    ] },
    // the long one
    grand: { title: 'All roads', shots: quick, rhythm: 1.15, chapters: [
      { title: 'First light', say: 'First light', car: 'brackley', season: 0.2, mood: ['mist', 'morning'], drift: 0, pace: 0.72, top: 58, shots: calm, legs: [{ path: [['ring', 0.10, 0.285]], secs: 60, open: 'far' }, { see: CASTLE, path: [['glen', 0.02, 0.66]], secs: 46, open: 'track' }] },
      { title: 'Spring rain', say: 'Spring rain', car: 'comet', season: 0.5, mood: ['rain', 'rain'], drift: 0.7, pace: 0.8, top: 74, legs: [{ see: CASTLE, path: [['glen', 0.96, 0.18]], secs: 52, open: 'low' }, { path: [['ring', 0.25, 0.375]], secs: 38, open: 'drone' }] },
      { title: 'Red car, white cliffs', say: 'Red car, white cliffs', car: 'rosso', season: 1.4, mood: ['day', 'gold'], drift: 0, pace: 0.95, top: 104, legs: [{ path: [['ring', 0.42, 0.86]], secs: 80, open: 'heli' }] },
      { title: 'Forest stage', say: 'Forest stage', car: 'taiga', season: 2.3, mood: ['morning', 'gold'], drift: 1, pace: 0.95, top: 100, shots: showy, legs: [{ path: [['stage', 0.02, 0.6]], secs: 52, open: 'drone' }, { path: [['stage', 0.96, 0.52]], secs: 42, open: 'side' }] },
      { title: 'The pass, sideways', say: 'The pass, sideways', car: 'thunder', season: 2.6, mood: ['gold', 'sunset'], drift: 1, pace: 0.92, top: 95, shots: showy, legs: [{ path: [['ring', 0.285, 0.425]], secs: 46, open: 'lead' }, { path: [['ring', 0.40, 0.27]], secs: 42, open: 'top' }] },
      { title: 'Storm on the moor', say: 'Storm on the moor', car: 'kestrel', season: 1.8, mood: ['storm', 'storm'], drift: 0.8, pace: 0.88, top: 105, legs: [{ path: [['ring', 0.865, 0.985]], secs: 34, open: 'front' }, { path: [['ring', 0.02, 0.15]], secs: 36, open: 'drone' }, { path: [['moor', 0.03, 0.97]], secs: 34, open: 'low' }] },
      { title: 'After dark', say: 'After dark', car: 'ardent', season: 2.5, mood: ['dusk', 'night'], drift: 0, pace: 0.9, top: 98, legs: [{ path: [['ring', 0.87, 0.44]], secs: 88, open: 'track' }] },
      { title: 'One road, one year', say: 'One road, one year', car: 'halden', season: 0.2, year: 3.15, mood: ['morning', 'snow'], drift: 0, pace: 0.8, top: 74, legs: [{ path: [['ring', 0.10, 0.425]], secs: 96, open: 'far' }] },
      { title: 'Fresh snow', say: 'Fresh snow', car: 'moss', season: 3.2, mood: ['snow', 'snow'], drift: 1, pace: 0.92, top: 85, shots: showy, legs: [{ path: [['stage', 0.46, 0.14]], secs: 34, open: 'track' }, { path: [['moor', 0.97, 0.03]], secs: 32, open: 'chase' }] },
      { title: 'Over the loch', say: 'Over the loch', car: 'volta', season: 3.3, mood: ['aurora', 'aurora'], drift: 0.75, pace: 0.9, top: 72, shots: icy, legs: [{ path: [[[-380, -190], [-300, -165], [-200, -130], [-90, -115], [20, -110], [100, -112], [165, -104], [214, -124], [226, -168], [198, -206], [140, -222], [70, -205], [0, -190], [-80, -185]]], half: 14, secs: 56, open: 'far' }, { path: [eight(-200, -150, 100, 40, 2)], half: 14, secs: 42, open: 'heli' }] },
      { title: 'Silver before sunrise', say: 'Silver before sunrise', car: 'vesper', season: 1.0, mood: ['dusk', 'morning'], drift: 0, pace: 0.95, top: 88, legs: [{ path: [['ring', 0.27, 0.012]], secs: 56, open: 'low' }] },
      { title: 'Jumps', say: 'Jumps', car: 'kestrel', season: 2.1, mood: ['gold', 'gold'], drift: 0, pace: 1, top: 125, legs: [{ path: [['ring', 0.045, 0.1]], secs: 16, v0: 40, open: 'low' }, { path: [['ring', 0.795, 0.86]], secs: 17, v0: 40, open: 'side', mood: ['sunset', 'sunset'], season: 1.3 }, { path: [['stage', 0.33, 0.56]], secs: 20, v0: 26, top: 90, drift: 1, open: 'chase', season: 2.2 }] },
      { title: 'Last light', say: 'Last light', car: 'comet', season: 3.2, mood: ['sunset', 'dusk'], drift: 1, pace: 0.95, top: 60, shots: icy, legs: [{ path: [eight(-190, -150, 105, 42, 3)], half: 14, secs: 52, open: 'heli' }] },
      { title: 'Home by the coast', say: 'Home by the coast', car: 'brackley', season: 1.6, mood: ['dusk', 'night'], drift: 0, pace: 0.6, top: 46, shots: calm, legs: [{ see: LIGHT, path: [['ring', 0.735, 0.895]], secs: 72, open: 'far' }] },
    ] },
  },
};
