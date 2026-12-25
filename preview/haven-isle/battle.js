// The rules of a creature battle: the same as unity/Assets/Elsewhere/Scripts/Haven/BattleCore.cs, line for line.
// Change both together, then run tools/haven-data/test.sh.
(function (root) {
  "use strict";
  class BattleCore {
    constructor(c, nerve, nerveMax, hasFriend, seed, hasUndertow = false, hasStarfall = false) {
      Object.assign(this, { moves: c.moves, foe: c.nerve, foeMax: c.nerve, power: c.power, kind: c.kind, nerve, nerveMax, hasFriend, hasUndertow, hasStarfall,
        trust: 0, turn: 0, signatureWait: 0, chickenTurns: 0, hindered: false, staggered: false, chickenUsed: false, friendUsed: false, undertowUsed: false, starfallUsed: false,
        end: "", log: [], rng: seed >>> 0 });
      this.intent = this.next(4);
    }
    next(n) { this.rng = (Math.imul(this.rng, 1664525) + 1013904223) >>> 0; return (this.rng >>> 16) % n; }
    get intends() { return this.chickenTurns > 0 ? "cluck" : this.staggered ? "dazed" : this.moves[this.intent].does; }
    can(s) {
      if (this.end) return false;
      if (s === "signature") return this.signatureWait === 0;
      if (s === "chicken") return !this.chickenUsed;
      if (s === "friend") return this.hasFriend && !this.friendUsed;
      if (s === "undertow") return this.hasUndertow && !this.undertowUsed;
      if (s === "starfall") return this.hasStarfall && !this.starfallUsed;
      return true;
    }
    say(who, what, amount = 0) { this.log.push({ who, what, amount }); }
    hurt(d, how) {
      if (this.intends === "guard" || this.chickenTurns > 0) d = (d + 1) >> 1;
      if (this.hindered) d = (d + 1) >> 1;
      this.foe = Math.max(0, this.foe - d);
      this.say("warlock", how, d);
    }
    upset(t) { this.trust = Math.max(0, this.trust - t); }
    play(s) {
      this.log = [];
      if (!this.can(s)) return;
      this.turn++;
      let intends = this.intends, ward = false, spent = true;
      if (s === "fireball") { this.hurt(5 + this.next(4), s); this.upset(8); }
      else if (s === "signature") { this.hurt(11 + this.next(5), s); this.upset(16); this.signatureWait = 4; }
      else if (s === "ward") { ward = true; spent = false; this.say("warlock", s); }
      else if (s === "kindness") {
        let t = this.kind;
        if (intends === "guard" || intends === "hinder" || intends === "cluck") t = Math.floor(t * 3 / 2);
        else if (intends === "dazed") t *= 2;
        else if (intends === "heavy") t = t >> 1;
        if (this.foe * 2 <= this.foeMax) t += 6;
        if (this.hindered) t = (t + 1) >> 1;
        this.trust = Math.min(100, this.trust + t);
        this.say("warlock", s, t);
      } else if (s === "chicken") { this.chickenUsed = true; this.chickenTurns = 2; this.staggered = false; intends = "cluck"; spent = false; this.say("warlock", s); }
      else if (s === "friend") {
        this.friendUsed = true;
        this.hurt(6, s);
        const h = Math.min(8, this.nerveMax - this.nerve);
        this.nerve += h;
        this.say("friend", "heal", h);
      } else if (s === "undertow") {
        this.undertowUsed = true;
        this.hurt(7 + this.next(3), s); this.upset(4);
        if (this.chickenTurns === 0) intends = "swept";
      } else if (s === "starfall") {
        this.starfallUsed = true;
        let d = 16 + this.next(7);
        if (this.hindered) d = (d + 1) >> 1;
        this.foe = Math.max(0, this.foe - d);
        this.say("warlock", s, d); this.upset(20);
      } else if (s === "slip") { this.end = "slipped"; this.say("warlock", s); return; }
      if (spent) this.hindered = false;
      if (this.signatureWait > 0) this.signatureWait--;
      if (this.foe === 0) { this.end = "won"; return; }
      if (this.trust >= 100) { this.end = "befriended"; return; }
      const wasStaggered = this.staggered;
      this.staggered = false;
      let hit = 0;
      if (intends === "cluck") { this.chickenTurns--; this.say("creature", intends); }
      else if (intends === "dazed" || intends === "swept" || intends === "guard") this.say("creature", intends);
      else if (intends === "strike") hit = this.power + this.next(3);
      else if (intends === "heavy") hit = this.power * 2 + this.next(4);
      else if (intends === "drain") hit = this.power;
      else if (intends === "hinder") { if (ward) this.say("creature", "warded"); else { this.hindered = true; this.say("creature", intends); } }
      if (hit > 0) {
        if (ward) hit = Math.floor(hit / 5);
        this.nerve = Math.max(0, this.nerve - hit);
        this.say("creature", intends, hit);
        if (intends === "drain" && !ward) { const h = Math.min(hit, this.foeMax - this.foe); this.foe += h; this.say("creature", "heal", h); }
        if (intends === "heavy" && ward) { this.staggered = true; this.say("creature", "staggered"); }
      }
      if (this.nerve === 0) { this.end = "lost"; return; }
      if (intends === "cluck" && this.chickenTurns > 0) return;
      if (wasStaggered) return;
      const n = this.next(4);
      this.intent = n === this.intent ? (n + 1) % 4 : n;
    }
  }
  root.BattleCore = BattleCore;
  if (typeof module !== "undefined") module.exports = BattleCore;
})(typeof self !== "undefined" ? self : globalThis);
