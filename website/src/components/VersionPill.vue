<script setup>
import { useLatestRelease } from '@/composables/useLatestRelease';
import { site } from '@/config/site';

const { release } = useLatestRelease();
</script>

<template>
  <a :href="site.releasesUrl" class="vpill">
    <span class="version">v{{ release.version }}</span>
    What’s new
    <span aria-hidden="true">→</span>
  </a>
</template>

<style scoped>
.vpill {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  height: 30px;
  padding: 0 12px 0 4px;
  border-radius: 999px;
  background: rgb(255 255 255 / 0.14);
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.28);
  color: #fff;
  font-size: 13px;
  transition: background-color 150ms ease;
}

.vpill:hover {
  background: rgb(255 255 255 / 0.22);
}

.version {
  display: inline-flex;
  align-items: center;
  height: 22px;
  padding: 0 8px;
  border-radius: 999px;
  background: #fff;
  color: var(--color-sky);
  font-family: var(--font-mono);
  font-size: 12px;
  font-weight: 600;
}
</style>
