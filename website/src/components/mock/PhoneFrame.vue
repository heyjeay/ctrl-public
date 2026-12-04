<script setup>
import UiIcon from '@/components/UiIcon.vue';

// An iPhone running CTRL: status bar, large title, the screen's content (slot) and the tab bar.
defineProps({
  title: { type: String, default: '' }, // large title; with no title and no status, no header at all
  label: { type: String, required: true }, // what the picture shows, for screen readers
  tab: { type: String, default: 'remote' },
  status: { type: String, default: 'Desktop · Connected' }, // empty: no connection line
  tabs: { type: Boolean, default: true },
  wallpaper: { type: String, default: 'steel' }, // steel | indigo | teal
});

const tabItems = [
  { id: 'remote', icon: 'grid', label: 'Remote' },
  { id: 'trackpad', icon: 'trackpad', label: 'Trackpad' },
  { id: 'keyboard', icon: 'keyboard', label: 'Keyboard' },
  { id: 'screen', icon: 'monitor', label: 'Screen' },
];
</script>

<template>
  <figure class="ph" role="img" :aria-label="label">
    <div class="ph-screen" :class="`ph-wall-${wallpaper}`" aria-hidden="true">
      <div class="ph-status">
        <span>9:41</span>
        <span class="ph-battery"><span /></span>
      </div>
      <div v-if="status || title" class="ph-head">
        <p v-if="status" class="ph-connected"><span class="ph-dot" />{{ status }}</p>
        <p v-if="title" class="ph-title">{{ title }}</p>
      </div>
      <slot />
      <div v-if="tabs" class="ph-tabbar">
        <span v-for="item in tabItems" :key="item.id" class="ph-tab" :class="{ active: item.id === tab }">
          <UiIcon :name="item.icon" :size="19" />
          <span>{{ item.label }}</span>
        </span>
      </div>
    </div>
  </figure>
</template>

<style src="./phone.css"></style>
