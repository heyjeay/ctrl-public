<script setup>
import { onMounted, ref } from 'vue';

import { paintArt } from '@/lib/dither';

// A pixel-art object for the feature cards. Drawn once; purely decorative.
const props = defineProps({
  shape: { type: String, required: true },
  label: { type: String, default: '' },
});

const canvas = ref(null);

onMounted(() => {
  paintArt(canvas.value, props.shape, { label: props.label });
});
</script>

<template>
  <canvas ref="canvas" class="art-canvas" width="144" height="144" aria-hidden="true" />
</template>

<style scoped>
.art-canvas {
  display: block;
  width: min(100%, 340px);
  aspect-ratio: 1;
  image-rendering: pixelated;
}
</style>
