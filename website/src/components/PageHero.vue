<script setup>
import DitherSky from '@/components/DitherSky.vue';

// The blue header of the inner pages: title and intro on the sky, breaking up into the page below.
defineProps({
  title: { type: String, required: true },
  lead: { type: String, default: '' },
});
</script>

<template>
  <header class="page-hero">
    <div class="sky" aria-hidden="true"><DitherSky :start="0.28" :end="0.98" /></div>
    <div class="wrap content">
      <h1 class="display">{{ title }}</h1>
      <p v-if="lead" class="lead mt-5 max-w-2xl text-white/90">{{ lead }}</p>
      <slot />
    </div>
  </header>
</template>

<style scoped>
.page-hero {
  position: relative;
  isolation: isolate;
  padding: 150px 0 clamp(120px, 14vw, 200px);
  color: #fff;
}

.sky {
  position: absolute;
  inset: 0;
  z-index: -1;
  background: var(--color-sky);
}

.content {
  position: relative;
}
</style>
