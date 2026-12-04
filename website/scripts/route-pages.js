// GitHub Pages has no fallback for single-page apps. After `vite build`, every page gets its own
// index.html, so deep links like /ctrl-public/setup load with a 200, and 404.html covers anything else.

import { copyFileSync, mkdirSync } from 'node:fs';

import { pages } from '../src/config/pages.js';

const dist = new URL('../dist/', import.meta.url);
const index = new URL('index.html', dist);

for (const { path } of pages) {
  if (path === '/') continue;
  const dir = new URL(`.${path}/`, dist);
  mkdirSync(dir, { recursive: true });
  copyFileSync(index, new URL('index.html', dir));
}
copyFileSync(index, new URL('404.html', dist));
console.log(`route pages: ${pages.length - 1} pages + 404.html`);
