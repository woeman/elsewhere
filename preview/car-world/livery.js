// ART: paints a car's livery onto canvases that wrap its body. Used by the Rally Hall cars
// (legends-art.js). Each car's `paint(P)` draws in car-shaped coordinates, not pixels:
//
//   side space: u along the car (0 = tail, 1 = nose), y = metres above the ground
//   top space:  u along the car, lat = 0 on the centre line of the bonnet/roof/boot, 1 at the shoulder
//
// The body is two halves, each with its own canvas, so the right side is a true mirror of the
// left (stripes sweep the same way front to back) while words read the right way round on both.
import * as THREE from 'three';

export const TEX_W = 1024, TEX_H = 512;
const SIDE_V = 0.6, SIDE_Y = 1.6;   // side rows: v 0..0.6 for y 0..1.6 m
const TOP_V0 = 0.62;                // top rows: v 0.62 (shoulder) .. 1 (centre line)

// UVs the body loft uses (see carmodel.js). Kept here so painter and mesh agree.
export const sideV = y => Math.max(0, Math.min(SIDE_V, (y / SIDE_Y) * SIDE_V));
export const topV = lat => TOP_V0 + (1 - Math.max(0, Math.min(1, lat))) * (1 - TOP_V0);

export function paintLivery(spec, right) {
  const c = document.createElement('canvas'); c.width = TEX_W; c.height = TEX_H;
  const g = c.getContext('2d');
  const L = spec.length;
  const px = u => u * TEX_W;
  const pySide = y => TEX_H * (1 - sideV(y));
  const pyTop = lat => TEX_H * (1 - topV(lat));
  const pxPerMx = TEX_W / L, pxPerMy = TEX_H * SIDE_V / SIDE_Y;
  if (right) g.setTransform(-1, 0, 0, 1, TEX_W, 0);

  const path = (pts, map) => { g.beginPath(); pts.forEach(([a, b], i) => { const [x, y] = map(a, b); i ? g.lineTo(x, y) : g.moveTo(x, y); }); g.closePath(); };
  const P = {
    L,
    fill(color) { g.fillStyle = color; g.fillRect(0, 0, TEX_W, TEX_H); },
    // the whole side between two heights (the full length of the car)
    sideBand(color, y0, y1, u0 = -0.05, u1 = 1.05) { P.side(color, [[u0, y0], [u1, y0], [u1, y1], [u0, y1]]); },
    side(color, pts) { g.fillStyle = color; path(pts, (u, y) => [px(u), pySide(y)]); g.fill(); },
    // a stripe that runs along the side, following a height curve: ys = [[u, yCentre], ...], width in metres
    stripe(color, ys, w) {
      const top = ys.map(([u, y]) => [u, y + w / 2]), bot = ys.map(([u, y]) => [u, y - w / 2]).reverse();
      P.side(color, [...top, ...bot]);
    },
    top(color, pts) { g.fillStyle = color; path(pts, (u, lat) => [px(u), pyTop(lat)]); g.fill(); },
    topBand(color, u0, u1, lat0 = 0, lat1 = 1.2) { P.top(color, [[u0, lat0], [u1, lat0], [u1, lat1], [u0, lat1]]); },
    // the shoulder seam between side and top (painted in the gap rows so the join has no stray colour)
    shoulder(color, u0 = -0.05, u1 = 1.05) {
      g.fillStyle = color; g.fillRect(px(u0), pyTop(1.3), px(u1) - px(u0), pySide(1.0) - pyTop(1.3));
    },
    // words on the side: size = cap height in metres, reads the right way on both sides
    text(str, u, y, { size = 0.12, color = '#111', font = '800 ', family = '"Barlow Condensed", Arial Narrow, sans-serif', align = 'center', italic = false, stretch = 1, stroke = null } = {}) {
      g.save();
      g.translate(px(u), pySide(y));
      if (right) g.scale(-1, 1);
      g.scale((pxPerMx / pxPerMy) * stretch, 1);
      const hPx = size * pxPerMy * 1.35;
      g.font = `${italic ? 'italic ' : ''}${font}${Math.round(hPx)}px ${family}`;
      g.textAlign = align; g.textBaseline = 'middle';
      if (stroke) { g.lineWidth = hPx * 0.12; g.strokeStyle = stroke; g.lineJoin = 'round'; g.strokeText(str, 0, 0); }
      g.fillStyle = color; g.fillText(str, 0, 0);
      g.restore();
    },
    // a rounded panel on the side, centre (u, y), size in metres
    panel(color, u, y, w, h, r = 0.04) {
      g.save(); g.fillStyle = color;
      const x0 = px(u) - (w * pxPerMx) / 2, y0 = pySide(y) - (h * pxPerMy) / 2;
      g.beginPath(); g.roundRect(x0, y0, w * pxPerMx, h * pxPerMy, r * pxPerMy); g.fill(); g.restore();
    },
    // a rally door number: white panel with a black number
    number(n, u, y, { bg = '#f4f1e6', ink = '#111', w = 0.42, h = 0.3 } = {}) {
      P.panel(bg, u, y, w, h);
      P.text(String(n), u, y, { size: h * 0.62, color: ink });
    },
    roundel(n, u, y, { bg = '#f4f1e6', ink = '#111', r = 0.17 } = {}) {
      g.save(); g.fillStyle = bg; g.beginPath(); g.ellipse(px(u), pySide(y), r * pxPerMx, r * pxPerMy, 0, 0, 7); g.fill(); g.restore();
      P.text(String(n), u, y, { size: r * 1.05, color: ink });
    },
    // the driver and co-driver names on the rear side window line (painted on the body below it)
    crew(names, u, y, color = '#111') { P.text(names, u, y, { size: 0.045, color, font: '700 ' }); },
    g, px, pySide, pyTop,
  };
  spec.paint(P);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  return t;
}
