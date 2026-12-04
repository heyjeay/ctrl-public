<script setup>
import SiteLayout from '@/layout/SiteLayout.vue';
</script>

<template>
  <SiteLayout>
    <RouterView v-slot="{ Component, route }">
      <Transition name="page" mode="out-in">
        <component :is="Component" :key="route.path" />
      </Transition>
    </RouterView>
  </SiteLayout>
</template>
