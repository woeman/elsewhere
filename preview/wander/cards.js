// Painted card art for worlds that don't have a picture yet. paintCard(ctx, w, h, art, t) draws one frame;
// t is seconds, so the cards drift gently while the menu is open.
(function () {
  function rnd(seed) { var s = seed >>> 0; return function () { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; }; }
  function sky(c, w, h, stops) {
    var g = c.createLinearGradient(0, 0, 0, h);
    stops.forEach(function (s, i) { g.addColorStop(i / (stops.length - 1), s); });
    c.fillStyle = g; c.fillRect(0, 0, w, h);
  }
  function stars(c, w, h, n, seed, t, maxY) {
    var r = rnd(seed);
    for (var i = 0; i < n; i++) {
      var x = r() * w, y = r() * h * (maxY || 1), s = r() * 1.6 + 0.3, tw = 0.5 + 0.5 * Math.sin(t * (0.6 + r() * 2) + i);
      c.globalAlpha = 0.3 + 0.7 * tw; c.fillStyle = "#fff8ea"; c.fillRect(x, y, s, s);
    }
    c.globalAlpha = 1;
  }
  function glow(c, x, y, r, col) {
    var g = c.createRadialGradient(x, y, 0, x, y, r);
    g.addColorStop(0, col); g.addColorStop(1, "rgba(0,0,0,0)");
    c.fillStyle = g; c.beginPath(); c.arc(x, y, r, 0, 7); c.fill();
  }

  var P = {
    sea: function (c, w, h, t) {
      sky(c, w, h, ["#0b1a2e", "#2a4e6e", "#d99a6c"]);
      glow(c, w * 0.72, h * 0.5, h * 0.45, "rgba(255,200,140,.55)");
      c.fillStyle = "#ffd9a0"; c.beginPath(); c.arc(w * 0.72, h * 0.52, h * 0.07, 0, 7); c.fill();
      // islands
      c.fillStyle = "#13243a";
      [[0.08, 0.2], [0.35, 0.12], [0.88, 0.16]].forEach(function (p) {
        c.beginPath(); c.ellipse(w * p[0], h * 0.56, w * p[1], h * 0.08, 0, Math.PI, 0); c.fill();
      });
      for (var k = 0; k < 6; k++) {
        var y = h * (0.56 + k * 0.08);
        c.fillStyle = ["#1d4766", "#173d59", "#12324b", "#0e283d", "#0a1f30", "#071724"][k];
        c.beginPath(); c.moveTo(0, h);
        for (var x = 0; x <= w; x += 6) c.lineTo(x, y + Math.sin(x * 0.03 + t * (1 + k * 0.3) + k) * (3 + k * 1.5));
        c.lineTo(w, h); c.fill();
      }
      // longship
      var bx = w * 0.3 + Math.sin(t * 0.5) * 6, by = h * 0.7 + Math.sin(t * 1.3) * 3;
      c.fillStyle = "#2a160c";
      c.beginPath(); c.moveTo(bx - 44, by - 8); c.quadraticCurveTo(bx, by + 14, bx + 44, by - 8); c.lineTo(bx + 50, by - 22); c.lineTo(bx + 38, by - 6); c.lineTo(bx - 38, by - 6); c.lineTo(bx - 50, by - 22); c.fill();
      c.fillRect(bx - 1.5, by - 62, 3, 56);
      c.fillStyle = "#b8452e"; c.fillRect(bx - 22, by - 58, 44, 34);
      c.fillStyle = "#e8d6b0"; for (var s = 0; s < 3; s++) c.fillRect(bx - 22 + s * 15, by - 58, 7, 34);
      // pixie trail
      for (var i = 0; i < 18; i++) glow(c, bx - 50 - i * 9, by - 4 + Math.sin(t * 3 + i) * 4, 5, "rgba(160,255,220," + (0.6 - i * 0.03) + ")");
    },
    snow: function (c, w, h, t) {
      sky(c, w, h, ["#4d5f86", "#a7b6d4", "#eef2fa"]);
      var r = rnd(7);
      // slope
      c.fillStyle = "#f6f8fc"; c.beginPath(); c.moveTo(0, h * 0.35); c.lineTo(w, h * 0.95); c.lineTo(w, h); c.lineTo(0, h); c.fill();
      c.fillStyle = "#c9d3e6"; c.beginPath(); c.moveTo(0, h * 0.42); c.lineTo(w * 0.7, h); c.lineTo(0, h); c.fill();
      // pines
      for (var i = 0; i < 9; i++) {
        var x = r() * w, y = h * 0.35 + (x / w) * h * 0.6 + 6 + r() * 40, s = 10 + r() * 12;
        c.fillStyle = "#26364a"; c.beginPath(); c.moveTo(x, y - s * 2.2); c.lineTo(x - s * 0.7, y); c.lineTo(x + s * 0.7, y); c.fill();
      }
      // saucer
      var ux = w * 0.22 + Math.sin(t * 0.7) * 10, uy = h * 0.2 + Math.sin(t * 1.4) * 4;
      glow(c, ux, uy + 30, 46, "rgba(170,255,210,.35)");
      c.fillStyle = "#9aa6b8"; c.beginPath(); c.ellipse(ux, uy, 34, 8, 0, 0, 7); c.fill();
      c.fillStyle = "#c8f3ff"; c.beginPath(); c.ellipse(ux, uy - 5, 13, 9, 0, Math.PI, 0); c.fill();
      // skier carving
      var sx = w * (0.45 + 0.06 * Math.sin(t * 0.9)), sy = h * 0.35 + (sx / w) * h * 0.6 - 4;
      c.strokeStyle = "rgba(120,140,180,.6)"; c.lineWidth = 2; c.beginPath();
      for (var k = 0; k < 30; k++) { var px = sx - k * 6, py = h * 0.35 + (px / w) * h * 0.6 - 2 + Math.sin(k * 0.4 + t) * 3; k ? c.lineTo(px, py) : c.moveTo(px, py); }
      c.stroke();
      c.fillStyle = "#d33f49"; c.fillRect(sx - 3, sy - 16, 6, 12);
      c.fillStyle = "#1c2230"; c.fillRect(sx - 10, sy - 3, 20, 2.5);
      // snowfall
      for (var j = 0; j < 60; j++) { var fx = (r() * w + t * 8) % w, fy = (r() * h + t * (14 + r() * 10)) % h; c.fillStyle = "rgba(255,255,255,.8)"; c.fillRect(fx, fy, 2, 2); }
    },
    orbit: function (c, w, h, t) {
      sky(c, w, h, ["#030208", "#0a0618", "#05030c"]);
      // milky way band
      var g = c.createLinearGradient(0, h, w, 0); g.addColorStop(0.3, "rgba(0,0,0,0)"); g.addColorStop(0.5, "rgba(150,110,220,.18)"); g.addColorStop(0.7, "rgba(0,0,0,0)");
      c.fillStyle = g; c.fillRect(0, 0, w, h);
      stars(c, w, h, 160, 3, t);
      // aurora
      for (var a = 0; a < 3; a++) {
        c.strokeStyle = ["rgba(80,255,170,.25)", "rgba(200,90,255,.2)", "rgba(90,180,255,.2)"][a]; c.lineWidth = 14;
        c.beginPath(); for (var x = 0; x <= w; x += 8) { var y = h * (0.12 + a * 0.06) + Math.sin(x * 0.02 + t * 0.7 + a) * 12; x ? c.lineTo(x, y) : c.moveTo(x, y); } c.stroke();
      }
      var cx = w * 0.5, cy = h * 0.56;
      // accretion disc
      c.save(); c.translate(cx, cy); c.scale(1, 0.32);
      for (var r2 = 90; r2 > 40; r2 -= 3) { c.strokeStyle = "hsla(" + (20 + r2) + ",100%," + (40 + (90 - r2) * 0.6) + "%,.35)"; c.lineWidth = 3; c.beginPath(); c.arc(0, 0, r2, 0, 7); c.stroke(); }
      c.restore();
      c.fillStyle = "#000"; c.beginPath(); c.arc(cx, cy, 30, 0, 7); c.fill();
      c.strokeStyle = "rgba(255,190,120,.8)"; c.lineWidth = 2; c.beginPath(); c.arc(cx, cy, 31, 0, 7); c.stroke();
      // planets
      [[130, 0.3, 14, "#ff5ea8"], [180, 0.18, 20, "#5ef0ff"], [230, 0.12, 11, "#c6ff5e"]].forEach(function (p, i) {
        var ang = t * p[1] + i * 2.1, px = cx + Math.cos(ang) * p[0], py = cy + Math.sin(ang) * p[0] * 0.32;
        glow(c, px, py, p[2] * 2.2, "rgba(255,255,255,.12)");
        c.fillStyle = p[3]; c.beginPath(); c.arc(px, py, p[2], 0, 7); c.fill();
        c.fillStyle = "rgba(0,0,0,.35)"; c.beginPath(); c.arc(px + p[2] * 0.35, py + p[2] * 0.2, p[2], 0, 7); c.fill();
      });
    },
    // Skate Lab: a concrete plaza, a quarter pipe at each end and a rail between them
    concrete: function (c, w, h, t) {
      sky(c, w, h, ["#5f7568", "#93a696", "#c3cdb8"]);
      var i, g = h * 0.62;
      c.fillStyle = "#6f8576"; [[0.08, 0.3], [0.2, 0.42], [0.31, 0.26], [0.6, 0.36], [0.72, 0.5], [0.86, 0.3]].forEach(function (b) { c.fillRect(w * b[0], g - h * b[1], w * 0.1, h * b[1]); });
      c.fillStyle = "#8d9c8e"; c.fillRect(0, g, w, h - g);
      c.strokeStyle = "rgba(40,55,46,.25)"; c.lineWidth = 1;
      for (i = -8; i <= 8; i++) { c.beginPath(); c.moveTo(w * (0.5 + i * 0.05), g); c.lineTo(w * (0.5 + i * 0.22), h); c.stroke(); }
      for (i = 1; i < 5; i++) { c.beginPath(); c.moveTo(0, g + (h - g) * i * i / 22); c.lineTo(w, g + (h - g) * i * i / 22); c.stroke(); }
      [0, 1].forEach(function (side) {
        c.save(); if (side) { c.translate(w, 0); c.scale(-1, 1); }
        c.fillStyle = "#55685b"; c.beginPath(); c.moveTo(0, g + h * 0.16); c.lineTo(0, g - h * 0.2); c.lineTo(w * 0.05, g - h * 0.2);
        c.quadraticCurveTo(w * 0.07, g + h * 0.14, w * 0.27, g + h * 0.16); c.fill();
        c.strokeStyle = "#dcf96a"; c.lineWidth = 2; c.beginPath(); c.moveTo(0, g - h * 0.2); c.lineTo(w * 0.055, g - h * 0.2); c.stroke(); c.restore();
      });
      c.strokeStyle = "#26332b"; c.lineWidth = 3; c.beginPath(); c.moveTo(w * 0.36, g + h * 0.16); c.lineTo(w * 0.36, g + h * 0.06); c.lineTo(w * 0.64, g + h * 0.06); c.lineTo(w * 0.64, g + h * 0.16); c.stroke();
      // a board sliding along the rail
      var x = w * (0.5 + 0.11 * Math.sin(t * 0.9)), y = g + h * 0.035;
      c.lineWidth = 4; c.strokeStyle = "#e0523c"; c.beginPath(); c.moveTo(x - 17, y - 4); c.lineTo(x - 12, y); c.lineTo(x + 12, y); c.lineTo(x + 17, y - 4); c.stroke();
    },
    road: function (c, w, h, t) {
      sky(c, w, h, ["#2a1640", "#d0506a", "#ffb35c"]);
      glow(c, w * 0.5, h * 0.55, h * 0.5, "rgba(255,190,90,.6)");
      c.fillStyle = "#ffd27a"; c.beginPath(); c.arc(w * 0.5, h * 0.55, h * 0.16, Math.PI, 0); c.fill();
      c.fillStyle = "#3a1a3a"; c.beginPath(); c.moveTo(0, h * 0.55);
      for (var x = 0; x <= w; x += 20) c.lineTo(x, h * 0.55 - Math.abs(Math.sin(x * 0.013 + 1)) * 30); c.lineTo(w, h * 0.55); c.fill();
      c.fillStyle = "#1c0f22"; c.fillRect(0, h * 0.55, w, h * 0.45);
      c.fillStyle = "#2b2030"; c.beginPath(); c.moveTo(w * 0.47, h * 0.55); c.lineTo(w * 0.53, h * 0.55); c.lineTo(w * 0.95, h); c.lineTo(w * 0.05, h); c.fill();
      for (var i = 0; i < 8; i++) {
        var f = ((i / 8 + t * 0.35) % 1), y = h * 0.55 + f * f * h * 0.45, s = 1 + f * 10;
        c.fillStyle = "#ffe3a0"; c.fillRect(w * 0.5 - s * 0.3, y, s * 0.6, s * 1.6);
      }
      // car
      var cx = w * 0.5 + Math.sin(t * 0.8) * 14, cy = h * 0.86;
      c.fillStyle = "#101018"; c.fillRect(cx - 34, cy - 14, 68, 18); c.fillRect(cx - 22, cy - 26, 44, 14);
      glow(c, cx - 26, cy - 6, 12, "rgba(255,40,60,.9)"); glow(c, cx + 26, cy - 6, 12, "rgba(255,40,60,.9)");
    },
    field: function (c, w, h, t) {
      sky(c, w, h, ["#3b2a3c", "#b26a4e", "#e6b479"]);
      glow(c, w * 0.2, h * 0.45, h * 0.4, "rgba(255,210,140,.5)");
      c.fillStyle = "#4b4a2a"; c.beginPath(); c.moveTo(0, h * 0.62); for (var x = 0; x <= w; x += 10) c.lineTo(x, h * 0.6 + Math.sin(x * 0.01) * 10); c.lineTo(w, h); c.lineTo(0, h); c.fill();
      c.fillStyle = "#2c2c18"; c.fillRect(0, h * 0.8, w, h * 0.2);
      // banners on the far line
      var r = rnd(11);
      for (var i = 0; i < 12; i++) {
        var bx = w * (0.45 + i * 0.045), by = h * 0.6 + Math.sin(bx * 0.01) * 10;
        c.fillStyle = "#1d1a14"; c.fillRect(bx, by - 30, 2, 30);
        c.fillStyle = i % 2 ? "#8c1f24" : "#d9c27a";
        c.beginPath(); c.moveTo(bx + 2, by - 30); c.lineTo(bx + 14 + Math.sin(t * 4 + i) * 3, by - 26); c.lineTo(bx + 2, by - 21); c.fill();
      }
      // rider
      var hx = w * 0.3 + Math.sin(t * 0.6) * 8, hy = h * 0.8, gallop = Math.sin(t * 9) * 3;
      c.fillStyle = "#1a120e";
      c.beginPath(); c.ellipse(hx, hy - 22 + gallop, 26, 11, 0, 0, 7); c.fill();
      c.fillRect(hx + 18, hy - 42 + gallop, 8, 22);
      c.beginPath(); c.ellipse(hx + 28, hy - 42 + gallop, 10, 6, -0.5, 0, 7); c.fill();
      for (var l = 0; l < 4; l++) c.fillRect(hx - 18 + l * 11, hy - 14 + gallop, 4, 14 + Math.sin(t * 9 + l * 1.6) * 4);
      c.fillRect(hx - 4, hy - 50 + gallop, 9, 20);
      c.beginPath(); c.arc(hx, hy - 55 + gallop, 6, 0, 7); c.fill();
      c.strokeStyle = "#1a120e"; c.lineWidth = 2.5; c.beginPath(); c.moveTo(hx + 4, hy - 44 + gallop); c.lineTo(hx + 52, hy - 70 + gallop); c.stroke();
      // dust
      for (var d = 0; d < 14; d++) glow(c, hx - 30 - d * 8 - r() * 6, hy - 4 - r() * 8, 8, "rgba(230,190,140,.18)");
    },
    cloud: function (c, w, h, t) {
      sky(c, w, h, ["#4f86c6", "#9cc8ec", "#f4e6d8"]);
      glow(c, w * 0.8, h * 0.18, h * 0.3, "rgba(255,250,220,.7)");
      var r = rnd(5);
      for (var layer = 0; layer < 3; layer++) {
        for (var i = 0; i < 7; i++) {
          var x = ((r() * w * 1.4 + t * (6 + layer * 8)) % (w * 1.4)) - w * 0.2, y = h * (0.35 + layer * 0.22) + r() * 20;
          c.fillStyle = ["rgba(255,255,255,.55)", "rgba(255,255,255,.75)", "rgba(255,255,255,.95)"][layer];
          for (var p = 0; p < 5; p++) { c.beginPath(); c.arc(x + p * 18, y - Math.sin(p * 1.3) * 10, 18 + layer * 4, 0, 7); c.fill(); }
        }
        if (layer === 1) {
          // dragon
          var dx = w * 0.45 + Math.sin(t * 0.5) * 30, dy = h * 0.4 + Math.sin(t * 0.9) * 10, flap = Math.sin(t * 3) * 18;
          c.fillStyle = "#24402e";
          c.beginPath(); c.moveTo(dx - 40, dy); c.quadraticCurveTo(dx, dy - 10, dx + 36, dy - 4); c.lineTo(dx + 48, dy - 10); c.lineTo(dx + 40, dy + 2); c.quadraticCurveTo(dx, dy + 8, dx - 40, dy); c.fill();
          c.beginPath(); c.moveTo(dx - 40, dy); c.quadraticCurveTo(dx - 70, dy + 6, dx - 86, dy - 6); c.lineTo(dx - 40, dy + 3); c.fill();
          c.beginPath(); c.moveTo(dx - 6, dy - 4); c.lineTo(dx - 30, dy - 40 - flap); c.lineTo(dx + 10, dy - 30 - flap * 0.6); c.lineTo(dx + 12, dy - 4); c.fill();
          c.fillStyle = "#ffcf5a"; c.fillRect(dx + 42, dy - 9, 2, 2);
        }
      }
    },
    space: function (c, w, h, t) {
      sky(c, w, h, ["#02020a", "#070a1e", "#120a24"]);
      stars(c, w, h, 220, 9, t);
      // ringed giant
      var gx = w * 0.78, gy = h * 0.38;
      glow(c, gx, gy, 90, "rgba(255,170,110,.2)");
      var g = c.createRadialGradient(gx - 15, gy - 15, 5, gx, gy, 50); g.addColorStop(0, "#f3c48a"); g.addColorStop(1, "#6a3a2a");
      c.fillStyle = g; c.beginPath(); c.arc(gx, gy, 48, 0, 7); c.fill();
      c.save(); c.translate(gx, gy); c.rotate(-0.35); c.scale(1, 0.25); c.strokeStyle = "rgba(230,200,160,.7)"; c.lineWidth = 6; c.beginPath(); c.arc(0, 0, 80, 0, 7); c.stroke(); c.restore();
      // ship
      var sx = w * 0.32 + Math.sin(t * 0.6) * 12, sy = h * 0.6 + Math.sin(t * 1.1) * 6;
      for (var i = 0; i < 20; i++) glow(c, sx - 40 - i * 7, sy + 2 + i * 0.8, 9 - i * 0.3, "rgba(120,180,255," + (0.5 - i * 0.022) + ")");
      c.fillStyle = "#b9b2a8"; c.beginPath(); c.moveTo(sx + 46, sy); c.lineTo(sx - 30, sy - 12); c.lineTo(sx - 38, sy); c.lineTo(sx - 30, sy + 12); c.fill();
      c.fillStyle = "#7a3e2a"; c.beginPath(); c.moveTo(sx - 10, sy - 6); c.lineTo(sx - 30, sy - 26); c.lineTo(sx - 26, sy - 6); c.fill();
      c.beginPath(); c.moveTo(sx - 10, sy + 6); c.lineTo(sx - 30, sy + 26); c.lineTo(sx - 26, sy + 6); c.fill();
      c.fillStyle = "#9fe6ff"; c.beginPath(); c.ellipse(sx + 18, sy - 3, 9, 4, 0, 0, 7); c.fill();
    },
  };

  window.paintCard = function (ctx, w, h, art, t) {
    ctx.save();
    (P[art] || P.space)(ctx, w, h, t || 0);
    ctx.restore();
  };
})();
