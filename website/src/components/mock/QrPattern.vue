<script>
// A decorative QR-style pattern (not a real code), the same every time.
const N = 29;

function random(seed) {
  let a = seed;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const next = random(20261205);
const inFinder = (x, y) => (x < 8 && y < 8) || (x >= N - 8 && y < 8) || (x < 8 && y >= N - 8);
let modules = '';
for (let y = 0; y < N; y++) {
  for (let x = 0; x < N; x++) {
    if (!inFinder(x, y) && next() < 0.47) modules += `M${x} ${y}h1v1h-1z`;
  }
}
const eyes = [
  [0, 0],
  [N - 7, 0],
  [0, N - 7],
].map(([x, y]) => `M${x} ${y}h7v7h-7zM${x + 1} ${y + 1}v5h5v-5zM${x + 2} ${y + 2}h3v3h-3z`);

export default {
  setup: () => ({ N, modules, eyes }),
};
</script>

<template>
  <svg :viewBox="`-1.5 -1.5 ${N + 3} ${N + 3}`" shape-rendering="crispEdges" aria-hidden="true">
    <rect x="-1.5" y="-1.5" :width="N + 3" :height="N + 3" fill="#fff" />
    <path :d="modules" fill="#0b1220" />
    <path v-for="eye in eyes" :key="eye" :d="eye" fill="#0b1220" fill-rule="evenodd" />
  </svg>
</template>
