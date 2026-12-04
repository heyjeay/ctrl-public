<script setup>
import { onBeforeUnmount, onMounted, ref } from 'vue';

import { createSky } from '@/lib/dither';

// The blue sky breaking up into drifting pixel clouds.
// Runs at about 24 frames a second, only while it is on screen and the tab is visible (requestAnimationFrame
// pauses in background tabs). With reduced motion it is drawn once and stays still.
const props = defineProps({
  start: { type: Number, default: 0.5 },
  end: { type: Number, default: 0.96 },
});

const FRAME_MS = 1000 / 24;
const canvas = ref(null);
let sky = null;
let still = false;
let resizeObserver = null;
let viewObserver = null;
let resizeTimer = 0;
let raf = 0;
let running = false;
let onScreen = false;
let clock = 0; // animation time, advancing only while running
let lastTick = 0;
let lastDraw = 0;
let painted = '';

function size() {
  resizeTimer = 0;
  const el = canvas.value;
  if (!el) return;
  const { width, height } = el.getBoundingClientRect();
  const key = `${Math.round(width)}x${Math.round(height)}`;
  if (!width || !height || key === painted) return;
  painted = key;
  sky.resize(width, height, width < 700 ? 2 : 2.5);
  sky.frame(clock);
}

function tick(now) {
  raf = requestAnimationFrame(tick);
  clock += Math.min(now - lastTick, 100); // no jump after a pause
  lastTick = now;
  if (now - lastDraw < FRAME_MS) return;
  lastDraw = now;
  sky.frame(clock);
}

function play() {
  if (still || running || !onScreen) return;
  running = true;
  lastTick = performance.now();
  raf = requestAnimationFrame(tick);
}

function pause() {
  running = false;
  cancelAnimationFrame(raf);
}

onMounted(() => {
  still = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  sky = createSky(canvas.value, { start: props.start, end: props.end });
  size();

  resizeObserver = new ResizeObserver(() => {
    clearTimeout(resizeTimer);
    resizeTimer = setTimeout(size, 120);
  });
  resizeObserver.observe(canvas.value);

  viewObserver = new IntersectionObserver(([entry]) => {
    onScreen = entry.isIntersecting;
    if (onScreen) play();
    else pause();
  });
  viewObserver.observe(canvas.value);
});

onBeforeUnmount(() => {
  pause();
  resizeObserver?.disconnect();
  viewObserver?.disconnect();
  clearTimeout(resizeTimer);
});
</script>

<template>
  <canvas ref="canvas" class="sky-canvas" aria-hidden="true" />
</template>

<style scoped>
.sky-canvas {
  display: block;
  width: 100%;
  height: 100%;
  image-rendering: pixelated;
}
</style>
