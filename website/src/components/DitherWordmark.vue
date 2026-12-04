<script setup>
import { onBeforeUnmount, onMounted, ref } from 'vue';

import { paintWordmark } from '@/lib/dither';

// The giant dotted CTRL at the bottom of every page. Repaints when its width changes.
const wrap = ref(null);
const canvas = ref(null);
let resizeObserver = null;
let timer = 0;
let paintedWidth = 0;

function paint() {
  timer = 0;
  if (!wrap.value || !canvas.value) return;
  const width = Math.round(wrap.value.clientWidth);
  if (!width || width === paintedWidth) return;
  paintedWidth = width;
  paintWordmark(canvas.value, 'CTRL', width, { cell: width < 640 ? 5 : 7 });
}

onMounted(() => {
  paint();
  resizeObserver = new ResizeObserver(() => {
    clearTimeout(timer);
    timer = setTimeout(paint, 150);
  });
  resizeObserver.observe(wrap.value);
});

onBeforeUnmount(() => {
  resizeObserver?.disconnect();
  clearTimeout(timer);
});
</script>

<template>
  <div ref="wrap" aria-hidden="true">
    <canvas ref="canvas" class="wordmark-canvas" width="0" height="0" />
  </div>
</template>

<style scoped>
.wordmark-canvas {
  display: block;
  width: 100%;
  height: auto;
}
</style>
