<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

defineProps({
  tone: { type: String, default: 'white' }, // white | blue
  size: { type: String, default: 'lg' }, // lg | sm
  label: { type: String, default: 'Download for Windows' },
});
</script>

<template>
  <a :href="site.downloadUrl" class="btn" :class="[`btn-${tone}`, { 'btn-sm': size === 'sm' }]">
    <UiIcon name="windows" :size="size === 'sm' ? 13 : 15" />
    {{ label }}
  </a>
</template>
