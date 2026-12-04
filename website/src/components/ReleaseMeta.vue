<script setup>
import { useLatestRelease } from '@/composables/useLatestRelease';

const { release } = useLatestRelease();
</script>

<template>
  <p class="fine">v{{ release.version }} · {{ release.sizeMb }} MB · Windows 10 and 11</p>
</template>
