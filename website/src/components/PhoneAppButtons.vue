<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

// One button per phone app that is out; until one is, a single "coming soon" placeholder.
defineProps({
  tone: { type: String, default: 'outline' }, // outline | sky (on the blue hero)
});

const available = site.phoneApps.filter((app) => app.url);
</script>

<template>
  <template v-if="available.length">
    <a v-for="app in available" :key="app.platform" :href="app.url" class="btn" :class="`btn-${tone}`" rel="noopener">
      <UiIcon name="smartphone" :size="17" />
      {{ app.label }}
    </a>
  </template>
  <span v-else class="btn" :class="`btn-${tone}`" aria-disabled="true">
    <UiIcon name="smartphone" :size="17" />
    Phone app coming soon
  </span>
</template>
