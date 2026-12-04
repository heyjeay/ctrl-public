<script setup>
import { useLatestRelease } from '@/composables/useLatestRelease';

const { release } = useLatestRelease();
</script>

<template>
  <p class="text-[13px] text-fg-subtle">
    Free download · Windows 10 and 11 · v{{ release.version }} · {{ release.sizeMb }} MB
  </p>
</template>
