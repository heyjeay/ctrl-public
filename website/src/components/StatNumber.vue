<script setup>
import { computed } from 'vue';

// A big monospace number whose digits roll into place the first time it scrolls into view (v-rise).
const props = defineProps({
  value: { type: String, required: true },
  unit: { type: String, default: '' },
  caption: { type: String, required: true },
});

const chars = computed(() => [...props.value]);
</script>

<template>
  <div v-rise class="stat">
    <p class="num" :aria-label="`${value} ${unit}`.trim()">
      <span v-for="(ch, i) in chars" :key="i" class="col" :style="{ '--i': i }" aria-hidden="true">
        <span v-if="/\d/.test(ch)" class="strip" :style="{ '--n': ch }">
          <span v-for="d in 10" :key="d">{{ d - 1 }}</span>
        </span>
        <template v-else>{{ ch }}</template>
      </span>
      <span v-if="unit" class="unit" aria-hidden="true">{{ unit }}</span>
    </p>
    <p class="caption">{{ caption }}</p>
  </div>
</template>

<style scoped>
.num {
  display: flex;
  align-items: flex-end;
  font-family: var(--font-mono);
  font-size: clamp(2.6rem, 5vw, 3.75rem);
  line-height: 1;
  letter-spacing: -0.04em;
}

.col {
  display: inline-block;
  height: 1em;
  overflow: hidden;
}

.strip {
  display: flex;
  flex-direction: column;
  transition: transform 1.4s cubic-bezier(0.2, 0.75, 0.15, 1);
  transition-delay: calc(var(--i) * 90ms + 150ms);
}

.strip > span {
  height: 1em;
  line-height: 1;
}

.in .strip {
  transform: translateY(calc(var(--n) * -1em));
}

.unit {
  margin: 0 0 0.3em 0.3em;
  font-size: 0.3em;
  letter-spacing: 0;
  color: var(--color-ink-2);
}

.caption {
  margin-top: 0.8rem;
  font-size: 14px;
  line-height: 1.45;
  color: var(--color-ink-2);
}

@media (prefers-reduced-motion: reduce) {
  .strip {
    transition: none;
  }
}
</style>
