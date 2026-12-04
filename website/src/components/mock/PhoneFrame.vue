<script setup>
import UiIcon from '@/components/UiIcon.vue';

// An iPhone Pro running CTRL: titanium band with side buttons, black bezel, Dynamic Island, status bar,
// large title, the screen's content (slot) and the tab bar.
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
    <span class="ph-side action" aria-hidden="true" />
    <span class="ph-side volume-up" aria-hidden="true" />
    <span class="ph-side volume-down" aria-hidden="true" />
    <span class="ph-side power" aria-hidden="true" />
    <span class="ph-side camera-control" aria-hidden="true" />
    <div class="ph-bezel" aria-hidden="true">
      <div class="ph-screen" :class="`ph-wall-${wallpaper}`">
        <span class="ph-island" />
        <div class="ph-status">
          <span class="ph-time">9:41</span>
          <span class="ph-status-right">
            <span class="ph-signal"><i /><i /><i /><i /></span>
            <UiIcon name="wifi" :size="15" />
            <span class="ph-battery"><span /></span>
          </span>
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
    </div>
  </figure>
</template>

<style src="./phone.css"></style>
