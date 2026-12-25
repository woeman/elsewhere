// Plays seeded battles. "trace": one line a turn, to compare with the C# rules. "odds": how each way of playing does.
const fs = require("fs"), path = require("path"), B = require("../battle.js");
const data = JSON.parse(fs.readFileSync(path.join(__dirname, "../../../unity/Assets/Elsewhere/Resources/Haven/haven.json"), "utf8"));
const SP = ["fireball", "signature", "ward", "kindness", "chicken", "friend", "slip", "undertow", "starfall"];
if (process.argv[2] === "trace") {
  const out = [];
  data.creatures.forEach((c, ci) => { for (let g = 0; g < 200; g++) {
    const b = new B(c, 30, 30 + (g % 11) * 3, g % 2 === 1, 1000 * ci + g, g % 3 > 0, g % 5 > 1); let r = (g * 7919 + ci) >>> 0, n = 0;
    while (!b.end && n++ < 80) { r = (Math.imul(r, 69069) + 12345) >>> 0; const k = (r >>> 16) % 60; const s = k === 0 ? 6 : k > 50 ? 7 + k % 2 : k % 6; b.play(SP[s]);
      out.push([ci, g, s, b.foe, b.nerve, b.trust, b.intent, b.intends, b.signatureWait, b.end ? 1 : 0, b.log.map(e => e.who[0] + e.what + e.amount).join(",")].join(" ")); }
  } });
  console.log(out.join("\n"));
} else {
  const P = {
    mash: b => "fireball",
    thinker: b => b.intends === "heavy" ? "ward" : b.can("signature") && !b.hindered && b.intends !== "guard" ? "signature" : "fireball",
    kind: b => b.intends === "heavy" ? "ward" : b.can("chicken") && b.trust > 30 ? "chicken" : "kindness",
    justkind: b => "kindness" };
  for (const nerve of [30, 45]) for (const [pn, p] of Object.entries(P)) {
    console.log(`nerve ${nerve} ${pn}: ` + data.creatures.map(c => { let w = 0, t = 0; for (let i = 0; i < 2000; i++) { const b = new B(c, nerve, nerve, false, i * 77 + 5); while (!b.end) b.play(p(b)); if (b.end !== "lost") w++; t += b.turn; } return `${c.temperament[0]}${Math.round(w / 20)}%/${(t / 2000).toFixed(0)}`; }).join(" "));
  }
}
