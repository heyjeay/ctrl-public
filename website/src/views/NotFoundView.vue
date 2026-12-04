<script setup>
import UiIcon from '@/components/UiIcon.vue';
</script>

<template>
  <div class="container-site max-w-3xl py-24 text-center sm:py-32">
    <p class="text-[15px] font-medium text-steel-300">404</p>
    <h1 class="mt-3 text-4xl font-bold tracking-tight">This page doesn't exist</h1>
    <p class="mt-4 text-fg-muted">The link may be old, or there's a typo in the address.</p>
    <RouterLink to="/" class="btn btn-glass glass mt-8">
      Back to CTRL
      <UiIcon name="arrow-right" :size="16" />
    </RouterLink>
  </div>
</template>
