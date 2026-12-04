<script setup>
import UiIcon from '@/components/UiIcon.vue';

const power = [
  { icon: 'lock', label: 'Lock' },
  { icon: 'moon', label: 'Sleep' },
  { icon: 'rotate', label: 'Restart' },
  { icon: 'power', label: 'Shut Down' },
];
</script>

<template>
  <div class="ph-body">
    <div class="ph-cell">
      <p class="ph-label">Media</p>
      <div class="ph-media">
        <span class="ph-round"><UiIcon name="skip-back" :size="17" /></span>
        <span class="ph-round big"><UiIcon name="pause" :size="20" /></span>
        <span class="ph-round"><UiIcon name="skip-forward" :size="17" /></span>
      </div>
    </div>
    <div class="ph-cell">
      <p class="ph-label">Volume</p>
      <div class="ph-volume">
        <UiIcon name="volume" :size="17" />
        <span class="ph-track"><span class="ph-fill" /><span class="ph-knob" /></span>
        <span class="ph-value">64</span>
      </div>
    </div>
    <div class="ph-cell">
      <p class="ph-label">Power</p>
      <div class="ph-grid2">
        <span v-for="item in power" :key="item.label" class="ph-tile">
          <UiIcon :name="item.icon" :size="16" />
          {{ item.label }}
        </span>
      </div>
    </div>
  </div>
</template>
