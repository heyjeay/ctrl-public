<script setup>
defineProps({
  q: { type: String, required: true },
  open: { type: Boolean, default: false },
});
</script>

<template>
  <details class="fold" :open="open">
    <summary>
      <span>{{ q }}</span>
      <span class="plus" aria-hidden="true" />
    </summary>
    <div class="answer"><slot /></div>
  </details>
</template>

<style scoped>
.fold {
  border-top: 1px solid var(--color-hair);
}

.fold:last-of-type {
  border-bottom: 1px solid var(--color-hair);
}

summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 22px 0;
  cursor: pointer;
  list-style: none;
  font-size: 16px;
  font-weight: 500;
}

summary::-webkit-details-marker {
  display: none;
}

.plus {
  position: relative;
  flex: none;
  width: 12px;
  height: 12px;
}

.plus::before,
.plus::after {
  content: '';
  position: absolute;
  top: 5px;
  left: 0;
  width: 12px;
  height: 2px;
  border-radius: 1px;
  background: var(--color-ink-2);
  transition: transform 200ms ease;
}

.plus::after {
  transform: rotate(90deg);
}

.fold[open] .plus::after {
  transform: rotate(0deg);
}

.answer {
  padding: 0 2.5rem 22px 0;
  font-size: 15px;
  line-height: 1.6;
  color: var(--color-ink-2);
}

@media (prefers-reduced-motion: reduce) {
  .plus::before,
  .plus::after {
    transition: none;
  }
}
</style>
