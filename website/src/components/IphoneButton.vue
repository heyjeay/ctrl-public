<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

const app = site.iphoneApp;
</script>

<template>
  <a v-if="app.url" :href="app.url" class="btn btn-glass glass" rel="noopener">
    <UiIcon name="smartphone" :size="18" />
    {{ app.label }}
  </a>
  <span v-else class="btn btn-glass glass" aria-disabled="true">
    <UiIcon name="smartphone" :size="18" />
    iPhone app coming soon
  </span>
</template>
