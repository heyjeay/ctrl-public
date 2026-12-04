// Ordered (Bayer) dithering for the site's pixel art: the sky behind the hero, the feature icons and the
// footer wordmark. Each piece is drawn once per size on a small canvas and scaled up with crisp pixels,
// so after the first paint it costs nothing.

// 8×8 Bayer matrix: the threshold pattern that turns smooth shades into evenly spread pixels.
const BAYER = [
  0, 32, 8, 40, 2, 34, 10, 42, 48, 16, 56, 24, 50, 18, 58, 26, 12, 44, 4, 36, 14, 46, 6, 38, 60, 28, 52, 20, 62, 30,
  54, 22, 3, 35, 11, 43, 1, 33, 9, 41, 51, 19, 59, 27, 49, 17, 57, 25, 15, 47, 7, 39, 13, 45, 5, 37, 63, 31, 55, 23,
  61, 29, 53, 21,
];
const threshold = (x, y) => (BAYER[(y & 7) * 8 + (x & 7)] + 0.5) / 64;

// Sky (top) to page background (bottom)
export const SKY_PALETTE = ['#4659ff', '#2f40d4', '#151c5c', '#0a0a0b'];
// Shadow to highlight, for the objects
const ART_PALETTE = ['#0a0f33', '#1a28a3', '#3248f0', '#6c7dff', '#c4cbff'];

const rgb = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16));

/** Picks a palette index for a shade t in [0, 1], spreading the in-between shades as a pixel pattern. */
function dither(t, levels, x, y) {
  const v = Math.min(Math.max(t, 0), 1) * levels;
  const i = Math.floor(v);
  return v - i > threshold(x, y) ? Math.min(i + 1, levels) : i;
}

// Smooth value noise, for cloud-like edges
function hash(x, y, seed) {
  let h = (x * 374761393 + y * 668265263 + seed * 982451653) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

function noise(x, y, seed) {
  const xi = Math.floor(x);
  const yi = Math.floor(y);
  const xf = x - xi;
  const yf = y - yi;
  const u = xf * xf * (3 - 2 * xf);
  const v = yf * yf * (3 - 2 * yf);
  const a = hash(xi, yi, seed);
  const b = hash(xi + 1, yi, seed);
  const c = hash(xi, yi + 1, seed);
  const d = hash(xi + 1, yi + 1, seed);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}

function clouds(x, y, seed) {
  return (noise(x, y, seed) * 0.57 + noise(x * 2, y * 2, seed + 1) * 0.29 + noise(x * 4, y * 4, seed + 2) * 0.14) - 0.5;
}

/**
 * The hero sky: transparent (the blue behind shows) at the top, breaking up into darker blues and then
 * the page background towards the bottom, with cloudy edges.
 * `start` and `end` are where the break-up begins and where it is complete, as fractions of the height.
 */
export function paintSky(canvas, width, height, { pixel = 2.5, start = 0.42, end = 0.96, seed = 11 } = {}) {
  const w = Math.max(1, Math.round(width / pixel));
  const h = Math.max(1, Math.round(height / pixel));
  canvas.width = w;
  canvas.height = h;
  const ctx = canvas.getContext('2d');
  const image = ctx.createImageData(w, h);
  const data = image.data;
  const palette = SKY_PALETTE.map(rgb);
  const levels = palette.length - 1;
  const span = end - start;

  for (let y = 0; y < h; y++) {
    const yn = y / h;
    const base = (yn - start) / span;
    if (base < -0.3) continue; // still pure sky
    const floor = (yn - (end - 0.04)) / 0.04; // forces full background at the very bottom
    for (let x = 0; x < w; x++) {
      const t = Math.max(base + clouds(x / 48, y / 17, seed) * 0.6, floor);
      if (t <= 0) continue;
      const i = dither(t, levels, x, y);
      if (i === 0) continue;
      const c = palette[i];
      const o = (y * w + x) * 4;
      data[o] = c[0];
      data[o + 1] = c[1];
      data[o + 2] = c[2];
      data[o + 3] = 255;
    }
  }
  ctx.putImageData(image, 0, 0);
}

// Objects, drawn in a 100×100 box: a body that gets extruded into a solid shape, plus marks on its face.
const SHAPES = {
  trackpad: {
    body: (p) => p.roundRect(12, 22, 72, 54, 10),
    marks(ctx) {
      ctx.strokeStyle = '#4a4a4a';
      ctx.lineWidth = 1.8;
      ctx.beginPath();
      ctx.moveTo(12, 62);
      ctx.lineTo(84, 62);
      ctx.moveTo(48, 62);
      ctx.lineTo(48, 76);
      ctx.stroke();
      ctx.fillStyle = '#3a3a3a';
      ctx.beginPath(); // pointer
      ctx.moveTo(40, 30);
      ctx.lineTo(40, 51);
      ctx.lineTo(45, 46);
      ctx.lineTo(49, 54);
      ctx.lineTo(52.5, 52.5);
      ctx.lineTo(48.5, 45);
      ctx.lineTo(55, 44.5);
      ctx.closePath();
      ctx.fill();
    },
  },
  key: {
    body: (p) => p.roundRect(20, 20, 56, 56, 12),
    marks(ctx, label) {
      ctx.fillStyle = 'rgba(255,255,255,0.35)';
      ctx.beginPath();
      ctx.roundRect(25, 23, 46, 42, 9);
      ctx.fill();
      ctx.fillStyle = '#353535';
      ctx.font = "700 15px 'Bricolage Grotesque Variable', sans-serif";
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillText(label || 'Ctrl', 48, 45);
    },
  },
  monitor: {
    body(p) {
      p.roundRect(10, 16, 76, 50, 6);
      p.rect(42, 66, 12, 10);
      p.roundRect(30, 75, 36, 6, 3);
    },
    marks(ctx) {
      const g = ctx.createLinearGradient(15, 20, 80, 62);
      g.addColorStop(0, '#5a5a5a');
      g.addColorStop(1, '#2c2c2c');
      ctx.fillStyle = g;
      ctx.beginPath();
      ctx.roundRect(15, 21, 66, 40, 3);
      ctx.fill();
      ctx.fillStyle = '#d0d0d0';
      ctx.beginPath(); // pointer on the screen
      ctx.moveTo(52, 30);
      ctx.lineTo(52, 47);
      ctx.lineTo(56, 43);
      ctx.lineTo(59, 50);
      ctx.lineTo(62, 48.7);
      ctx.lineTo(59, 42);
      ctx.lineTo(64, 41.5);
      ctx.closePath();
      ctx.fill();
    },
  },
  power: {
    stroke: 11,
    body(p) {
      p.arc(48, 52, 26, -Math.PI * 0.3, Math.PI * 1.3);
      p.moveTo(48, 18);
      p.lineTo(48, 46);
    },
  },
  shield: {
    body(p) {
      p.moveTo(48, 12);
      p.bezierCurveTo(60, 20, 72, 23, 82, 23);
      p.lineTo(82, 47);
      p.bezierCurveTo(82, 68, 67, 80, 48, 87);
      p.bezierCurveTo(29, 80, 14, 68, 14, 47);
      p.lineTo(14, 23);
      p.bezierCurveTo(24, 23, 36, 20, 48, 12);
      p.closePath();
    },
    marks(ctx) {
      ctx.strokeStyle = '#3a3a3a';
      ctx.lineWidth = 6;
      ctx.lineCap = 'round';
      ctx.lineJoin = 'round';
      ctx.beginPath();
      ctx.moveTo(34, 49);
      ctx.lineTo(44, 59);
      ctx.lineTo(63, 38);
      ctx.stroke();
    },
  },
  phone: {
    body: (p) => p.roundRect(28, 8, 42, 82, 10),
    marks(ctx) {
      const g = ctx.createLinearGradient(30, 12, 66, 86);
      g.addColorStop(0, '#585858');
      g.addColorStop(1, '#262626');
      ctx.fillStyle = g;
      ctx.beginPath();
      ctx.roundRect(32, 12, 34, 74, 7);
      ctx.fill();
      ctx.fillStyle = '#9a9a9a';
      ctx.beginPath();
      ctx.roundRect(36, 66, 26, 9, 4.5); // a tab bar
      ctx.fill();
      ctx.fillStyle = '#7a7a7a';
      ctx.beginPath();
      ctx.roundRect(36, 24, 26, 14, 3);
      ctx.roundRect(36, 41, 26, 14, 3);
      ctx.fill();
    },
  },
  download: {
    body(p) {
      p.moveTo(40, 12);
      p.lineTo(56, 12);
      p.lineTo(56, 42);
      p.lineTo(70, 42);
      p.lineTo(48, 66);
      p.lineTo(26, 42);
      p.lineTo(40, 42);
      p.closePath();
      p.roundRect(14, 72, 68, 12, 6);
    },
  },
};

function bodyPath(shape) {
  const p = new Path2D();
  shape.body(p);
  return p;
}

function fillBody(ctx, shape, path, style) {
  if (shape.stroke) {
    ctx.strokeStyle = style;
    ctx.lineWidth = shape.stroke;
    ctx.lineCap = 'round';
    ctx.stroke(path);
  } else {
    ctx.fillStyle = style;
    ctx.fill(path);
  }
}

/** A solid-looking object in dithered blues. `size` is the canvas resolution in pixels. */
export async function paintArt(canvas, name, { size = 144, label = '' } = {}) {
  const shape = SHAPES[name];
  if (!shape) return;
  if (label && document.fonts) {
    try {
      await document.fonts.load("700 15px 'Bricolage Grotesque Variable'");
    } catch {
      // draw with the fallback font
    }
  }

  const off = document.createElement('canvas');
  off.width = off.height = size;
  const ctx = off.getContext('2d', { willReadFrequently: true });
  ctx.scale(size / 100, size / 100);
  const path = bodyPath(shape);

  const depth = 12;
  for (let d = depth; d >= 1; d--) {
    ctx.save();
    ctx.translate(d * 0.5, d * 0.75);
    const g = Math.round(34 + (1 - d / depth) * 64);
    fillBody(ctx, shape, path, `rgb(${g},${g},${g})`);
    ctx.restore();
  }
  const light = ctx.createLinearGradient(14, 10, 84, 88);
  light.addColorStop(0, '#ffffff');
  light.addColorStop(0.5, '#bdbdbd');
  light.addColorStop(1, '#808080');
  fillBody(ctx, shape, path, light);
  shape.marks?.(ctx, label);

  const src = ctx.getImageData(0, 0, size, size).data;
  canvas.width = canvas.height = size;
  const out = canvas.getContext('2d');
  const image = out.createImageData(size, size);
  const data = image.data;
  const palette = ART_PALETTE.map(rgb);
  const levels = palette.length - 1;
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const o = (y * size + x) * 4;
      if (src[o + 3] < 128) continue;
      const lum = (src[o] * 0.3 + src[o + 1] * 0.59 + src[o + 2] * 0.11) / 255;
      const c = palette[dither(lum, levels, x, y)];
      data[o] = c[0];
      data[o + 1] = c[1];
      data[o + 2] = c[2];
      data[o + 3] = 255;
    }
  }
  out.putImageData(image, 0, 0);
}

/**
 * A big word in round halftone dots, for the footer. Drawn at the screen's pixel density; `cell` is the
 * dot spacing in CSS pixels. Returns the height it used, in CSS pixels.
 */
export async function paintWordmark(canvas, text, cssWidth, { cell = 7, seed = 5 } = {}) {
  if (document.fonts) {
    try {
      await document.fonts.load("800 100px 'Bricolage Grotesque Variable'");
    } catch {
      // the fallback font is fine
    }
  }
  const cols = Math.max(10, Math.floor(cssWidth / cell));
  const probe = document.createElement('canvas').getContext('2d');
  probe.font = "800 100px 'Bricolage Grotesque Variable', sans-serif";
  const m = probe.measureText(text);
  const fontSize = (cols * 0.995 * 100) / m.width;
  const ascent = (m.actualBoundingBoxAscent / 100) * fontSize;
  const descent = (m.actualBoundingBoxDescent / 100) * fontSize;
  const rows = Math.ceil(ascent + descent) + 1;

  const mask = document.createElement('canvas');
  mask.width = cols;
  mask.height = rows;
  const mctx = mask.getContext('2d', { willReadFrequently: true });
  mctx.font = `800 ${fontSize}px 'Bricolage Grotesque Variable', sans-serif`;
  mctx.textBaseline = 'alphabetic';
  mctx.fillStyle = '#fff';
  mctx.fillText(text, (cols - (m.width / 100) * fontSize) / 2, ascent + 0.5);
  const alpha = mctx.getImageData(0, 0, cols, rows).data;

  const dpr = Math.min(window.devicePixelRatio || 1, 2);
  canvas.width = Math.round(cols * cell * dpr);
  canvas.height = Math.round(rows * cell * dpr);
  const ctx = canvas.getContext('2d');
  ctx.scale(dpr, dpr);
  const palette = ['#151c5c', '#2f40d4', '#4659ff', '#8d9bff'];
  const levels = palette.length - 1;
  const radius = cell * 0.4;
  for (let y = 0; y < rows; y++) {
    for (let x = 0; x < cols; x++) {
      if (alpha[(y * cols + x) * 4 + 3] < 128) continue;
      const t = 0.92 - (y / rows) * 0.55 + clouds(x / 9, y / 6, seed) * 0.5;
      ctx.fillStyle = palette[dither(t, levels, x, y)];
      ctx.beginPath();
      ctx.arc(x * cell + cell / 2, y * cell + cell / 2, radius, 0, Math.PI * 2);
      ctx.fill();
    }
  }
  return rows * cell;
}
