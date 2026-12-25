// Plays the same script as tools/living-data/swarm-test/Program.cs. "stats" instead checks how every real group behaves over a minute.
const { Swarm, KINDS } = require("../swarm.js");
const hill = (x, z) => Math.sin(x / 20) * 4 + Math.cos(z / 17) * 3;
if (process.argv[2] === "stats") {
  global.window = {}; require("../living.js");
  let bad = 0;
  for (const c of window.LIVING.creatures) {
    const s = new Swarm(c.swarm, c.count, 11, [0, 0, 0], c.range, c.low, c.high, hill, c.tune), n = c.count, R = s.rule;
    let far = 0, over = 0, close = 0, seen = 0, order = 0, nan = false;
    for (let t = 0; t < 3600; t++) {
      s.step(1 / 60);
      if (t % 60 || t < 600) continue;
      seen++; const v = [0, 0, 0];
      for (let i = 0; i < n; i++) {
        const [x, y, z] = s.pos.subarray(i * 3, i * 3 + 3), l = Math.hypot(...s.vel.subarray(i * 3, i * 3 + 3)) || 1; if (!isFinite(x + y + z)) nan = true;
        far = Math.max(far, Math.hypot(x, z)); const h = y - hill(x, z); over = Math.max(over, h - c.high, c.low - h);
        for (let k = 0; k < 3; k++) v[k] += s.vel[i * 3 + k] / l / n;
        let b = 1e9; for (let j = 0; j < n; j++) if (j !== i) b = Math.min(b, Math.hypot(x - s.pos[j * 3], y - s.pos[j * 3 + 1], z - s.pos[j * 3 + 2])); close += b / n;
      }
      order += Math.hypot(...v);
    }
    const ok = !nan && far < c.range * 1.6 && over < Math.max(3, (c.high - c.low) * .25) && close / seen > R.space * .5; if (!ok) bad++;
    console.log(ok ? "ok  " : "BAD ", c.id.padEnd(13), "together", (order / seen).toFixed(2), " apart", (close / seen).toFixed(2) + "m of", R.space, " strayed", far.toFixed(0) + "m of", c.range, " out of its layer by", Math.max(0, over).toFixed(1) + "m");
  }
  process.exit(bad ? 1 : 0);
}
for (const [kind, count, range, low, high] of [["flock", 80, 60, 8, 40], ["shoal", 50, 25, 1, 8], ["pack", 9, 40, 0, 0], ["herd", 14, 45, 0, 0]]) {
  const s = new Swarm(kind, count, 7, [10, 0, -5], range, low, high, hill);
  for (let i = 0; i < 240; i++) {
    if (i === 80) s.carry(5, 1, -3);
    if (i === 120) s.threats = [[s.pos[0], s.pos[1], s.pos[2] + 1, 1]];
    if (i === 160) s.threats = [];
    if (i === 170 && kind === "pack") s.quarry = [0, 20, 8];
    s.step(1 / 60);
    if (i % 40 === 39) for (let k = 0; k < count; k += 7) console.log(kind, i, k, ...[0, 1, 2].map(q => s.pos[k * 3 + q].toFixed(4)), s.alarm[k].toFixed(4));
  }
}
