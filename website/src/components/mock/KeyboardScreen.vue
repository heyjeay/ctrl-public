<script setup>
const rows = ['qwertyuiop', 'asdfghjkl', 'zxcvbnm'].map((row) => [...row]);
</script>

<template>
  <div class="ph-body">
    <div class="ph-field">Hello from the couch<span class="ph-caret" /></div>
    <div class="ph-chips">
      <span class="ph-chip">Esc</span>
      <span class="ph-chip">Tab</span>
      <span class="ph-chip on">Ctrl</span>
      <span class="ph-chip">Alt</span>
      <span class="ph-chip">Win</span>
      <span class="ph-chip">Del</span>
      <span class="ph-chip">←</span>
      <span class="ph-chip">→</span>
      <span class="ph-chip">F5</span>
    </div>
  </div>
  <div class="ph-keys">
    <div v-for="(row, i) in rows" :key="i" class="ph-krow">
      <span v-if="i === 2" class="ph-key mod">⇧</span>
      <span v-for="key in row" :key="key" class="ph-key">{{ key }}</span>
      <span v-if="i === 2" class="ph-key mod">⌫</span>
    </div>
    <div class="ph-krow">
      <span class="ph-key mod">123</span>
      <span class="ph-key space" />
      <span class="ph-key mod">return</span>
    </div>
  </div>
</template>
