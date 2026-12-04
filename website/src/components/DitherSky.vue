<script setup>
import { onBeforeUnmount, onMounted, ref } from 'vue';

import { paintSky } from '@/lib/dither';

// The blue sky breaking up into pixels. Repaints only when its size changes (debounced).
const props = defineProps({
  start: { type: Number, default: 0.5 },
  end: { type: Number, default: 0.96 },
});

const canvas = ref(null);
let resizeObserver = null;
let timer = 0;
let painted = '';

function paint() {
  timer = 0;
  const el = canvas.value;
  if (!el) return;
  const { width, height } = el.getBoundingClientRect();
  const key = `${Math.round(width)}x${Math.round(height)}`;
  if (!width || !height || key === painted) return;
  painted = key;
  paintSky(el, width, height, { start: props.start, end: props.end, pixel: width < 700 ? 2 : 2.5 });
}

onMounted(() => {
  paint();
  resizeObserver = new ResizeObserver(() => {
    clearTimeout(timer);
    timer = setTimeout(paint, 120);
  });
  resizeObserver.observe(canvas.value);
});

onBeforeUnmount(() => {
  resizeObserver?.disconnect();
  clearTimeout(timer);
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
