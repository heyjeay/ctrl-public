<script setup>
import UiIcon from '@/components/UiIcon.vue';

// An iPhone running CTRL: status bar, large title, the screen's content (slot) and the tab bar.
defineProps({
  tab: { type: String, default: 'remote' },
  title: { type: String, required: true },
  label: { type: String, required: true }, // what the picture shows, for screen readers
});

const tabs = [
  { id: 'remote', icon: 'grid', label: 'Remote' },
  { id: 'trackpad', icon: 'trackpad', label: 'Trackpad' },
  { id: 'keyboard', icon: 'keyboard', label: 'Keyboard' },
  { id: 'screen', icon: 'monitor', label: 'Screen' },
];
</script>

<template>
  <figure class="ph" role="img" :aria-label="label">
    <div class="ph-screen" aria-hidden="true">
      <div class="ph-status">
        <span>9:41</span>
        <span class="ph-battery"><span /></span>
      </div>
      <div class="ph-head">
        <p class="ph-connected"><span class="ph-dot" />Desktop · Connected</p>
        <p class="ph-title">{{ title }}</p>
      </div>
      <slot />
      <div class="ph-tabbar">
        <span v-for="item in tabs" :key="item.id" class="ph-tab" :class="{ active: item.id === tab }">
          <UiIcon :name="item.icon" :size="19" />
          <span>{{ item.label }}</span>
        </span>
      </div>
    </div>
  </figure>
</template>

<style src="./phone.css"></style>
