// Watch me play: what gets driven. Each chapter is one car, one piece of the map, one kind of light.
// path: [road, from, to] in fractions of that road (the ring may run past 1), or a list of points for open ground.
// drift: how sideways (0 none, 1 plenty). pace: how close to the tyres' limit. top: mph. season: 0 spring, 1 summer, 2 autumn, 3 winter.
const quick = ['chase', 'low', 'side', 'lead', 'track', 'track', 'drone', 'front', 'wheel', 'heli', 'bonnet'];
const showy = ['side', 'lead', 'track', 'track', 'drone', 'front', 'top', 'low', 'chase', 'wheel'];
const icy = ['side', 'lead', 'drone', 'top', 'heli', 'front', 'low', 'wheel', 'close'];
const calm = ['far', 'track', 'far', 'drone', 'side', 'close', 'heli', 'front', 'chase', 'lead'];
const ring = (cx, cz, rx, rz, turns, a0 = 0, dir = 1) => Array.from({ length: Math.round(turns * 8) + 1 }, (_, i) => [cx + Math.sin(a0 + dir * i * Math.PI / 4) * rx, cz + Math.cos(a0 + dir * i * Math.PI / 4) * rz]);
const eight = (cx, cz, a, b, turns) => Array.from({ length: Math.round(turns * 12) + 1 }, (_, i) => { const t = i * Math.PI / 6; return [cx + a * Math.sin(t), cz + b * Math.sin(2 * t)]; });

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
  },
};
