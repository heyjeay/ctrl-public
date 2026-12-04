// Picks this visit's accent colour (config/themes.js), puts it on the page as --color-sky, and works out
// the shades the pixel art needs from it.

import { debug } from '@/config/site';
import { themes } from '@/config/themes';

const STORAGE_KEY = 'ctrl-theme';
let current = themes[0];

/** A random theme, avoiding the one this tab showed last (so a refresh always changes it). */
export function pickTheme() {
  let last = null;
  try {
    last = sessionStorage.getItem(STORAGE_KEY);
  } catch {
    // private mode or blocked storage: any theme will do
  }
  const choices = themes.length > 1 ? themes.filter((t) => t.name !== last) : themes;
  const theme = choices[Math.floor(Math.random() * choices.length)];
  try {
    sessionStorage.setItem(STORAGE_KEY, theme.name);
  } catch {
    // fine, it just might repeat next time
  }
  return theme;
}

export function applyTheme(theme) {
  current = theme;
  const root = document.documentElement;
  root.style.setProperty('--color-sky', theme.sky);
  root.dataset.theme = theme.name;
  document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme.sky);
  if (debug) console.debug('[ctrl] theme', theme.name);
}

const toRgb = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16));
const toHex = (rgb) => `#${rgb.map((c) => Math.round(c).toString(16).padStart(2, '0')).join('')}`;

/** `amount` of the way from colour a to colour b. */
export function mix(a, b, amount) {
  const x = toRgb(a);
  const y = toRgb(b);
  return toHex(x.map((c, i) => c + (y[i] - c) * amount));
}

/** The colours for the canvases, darkest last for the sky, darkest first for the others. */
export function palettes() {
  const sky = current.sky;
  return {
    sky: [sky, mix(sky, '#000000', 0.3), mix(sky, '#05060a', 0.7), '#0a0a0b'],
    art: [
      mix(sky, '#000000', 0.82),
      mix(sky, '#000000', 0.5),
      mix(sky, '#000000', 0.1),
      mix(sky, '#ffffff', 0.3),
      mix(sky, '#ffffff', 0.75),
    ],
    wordmark: [mix(sky, '#000000', 0.66), mix(sky, '#000000', 0.3), sky, mix(sky, '#ffffff', 0.4)],
  };
}
