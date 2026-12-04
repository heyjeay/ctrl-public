<script setup>
defineProps({
  title: { type: String, required: true },
  lead: { type: String, default: '' },
});
</script>

<template>
  <header class="pt-14 sm:pt-20">
    <h1 class="text-4xl font-bold tracking-tight sm:text-5xl">{{ title }}</h1>
    <p v-if="lead" class="mt-5 max-w-2xl text-lg leading-relaxed text-fg-muted">{{ lead }}</p>
    <slot />
  </header>
</template>
