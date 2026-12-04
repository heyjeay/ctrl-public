<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

// One button per phone app that is out; until one is, a single "coming soon" placeholder.
const available = site.phoneApps.filter((app) => app.url);
</script>

<template>
  <template v-if="available.length">
    <a v-for="app in available" :key="app.platform" :href="app.url" class="btn btn-glass glass" rel="noopener">
      <UiIcon name="smartphone" :size="18" />
      {{ app.label }}
    </a>
  </template>
  <span v-else class="btn btn-glass glass" aria-disabled="true">
    <UiIcon name="smartphone" :size="18" />
    Phone app coming soon
  </span>
</template>
