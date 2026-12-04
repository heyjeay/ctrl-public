<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';
</script>

<template>
  <a :href="site.downloadUrl" class="btn btn-primary">
    <UiIcon name="windows" :size="17" />
    Download for Windows
  </a>
</template>
