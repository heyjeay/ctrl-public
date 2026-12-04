<script setup>
// A feature chapter: big headline and intro, a demo card and a pixel-art card side by side, and three
// short points underneath.
defineProps({
  id: { type: String, required: true },
  eyebrow: { type: String, default: '' }, // small label above the headline, e.g. "Step 1"
  title: { type: String, required: true }, // "\n" breaks the line
  text: { type: String, required: true },
  points: { type: Array, required: true }, // [{ title, text }]
  flip: { type: Boolean, default: false }, // art card first
});
</script>

<template>
  <section :id="id" class="wrap feature" :aria-labelledby="`${id}-title`">
    <p v-if="eyebrow" v-rise class="label mb-4 text-sky-light">{{ eyebrow }}</p>
    <h2 :id="`${id}-title`" v-rise class="headline">{{ title }}</h2>
    <p v-rise class="intro">{{ text }}</p>
    <div class="pair" :class="{ flip }">
      <div v-rise class="card demo"><slot name="demo" /></div>
      <div v-rise class="card art"><slot name="art" /></div>
    </div>
    <div class="points">
      <div v-for="point in points" :key="point.title" v-rise>
        <h3 class="h3">{{ point.title }}</h3>
        <p class="copy mt-2">{{ point.text }}</p>
      </div>
    </div>
  </section>
</template>

<style scoped>
.feature {
  padding-top: clamp(6rem, 12vw, 10rem);
}

.intro {
  max-width: 560px;
  margin-top: 1.25rem;
  font-size: 17px;
  line-height: 1.55;
  color: var(--color-ink-2);
}

.pair {
  display: grid;
  gap: 1rem;
  margin-top: 3rem;
}

@media (min-width: 900px) {
  .pair {
    grid-template-columns: 1.35fr 1fr;
  }

  .pair.flip {
    grid-template-columns: 1fr 1.35fr;
  }

  .pair.flip .art {
    order: -1;
  }
}

.card {
  position: relative;
  display: grid;
  place-items: center;
  overflow: hidden;
  min-height: 300px;
}

.demo {
  padding: 2.5rem 1rem;
  background:
    radial-gradient(70% 60% at 50% 100%, color-mix(in srgb, var(--color-sky) 28%, transparent), transparent 70%),
    var(--color-surface);
}

.demo :deep(.ph) {
  zoom: 0.8;
}

.art {
  padding: 2rem;
  background: #0e0e10;
}

@media (min-width: 900px) {
  .card {
    min-height: 560px;
  }
}

.points {
  display: grid;
  gap: 1.75rem;
  margin-top: 2.5rem;
  padding-top: 2rem;
  border-top: 1px solid var(--color-hair);
}

@media (min-width: 768px) {
  .points {
    grid-template-columns: repeat(3, 1fr);
    gap: 2rem;
  }
}
</style>
