<script setup>
import { site } from '@/config/site';

// App screenshots, listed in config/site.js. Hidden until there are some.
const base = import.meta.env.BASE_URL;
const shots = site.screenshots;
</script>

<template>
  <section v-if="shots.length" class="mt-24 sm:mt-32" aria-labelledby="shots-title">
    <div class="container-site">
      <h2 id="shots-title" class="text-3xl font-semibold tracking-tight sm:text-4xl">A look at the app</h2>
      <p class="mt-3 max-w-2xl text-fg-muted">The remote in your pocket, the way it looks on your phone.</p>
    </div>
    <div class="container-site strip mt-10">
      <figure v-for="shot in shots" :key="shot.src" class="shot">
        <div class="frame">
          <img :src="base + shot.src" :alt="shot.alt" width="1179" height="2556" loading="lazy" decoding="async" />
        </div>
        <figcaption>{{ shot.caption }}</figcaption>
      </figure>
    </div>
  </section>
</template>

<style scoped>
/* A row that scrolls sideways on phones and sits centred on wide screens */
.strip {
  display: flex;
  gap: 1.25rem;
  overflow-x: auto;
  padding-bottom: 1rem;
  scroll-snap-type: x mandatory;
  scrollbar-width: none;
}

.strip::-webkit-scrollbar {
  display: none;
}

.shot {
  flex: 0 0 min(15rem, 64vw);
  scroll-snap-align: center;
}

@media (min-width: 1024px) {
  .strip {
    justify-content: center;
    overflow: visible;
    scroll-snap-type: none;
  }

  .shot {
    flex: 1 1 0;
    min-width: 0;
    max-width: 15rem;
  }
}

.frame {
  padding: 7px;
  border-radius: 42px;
  background: linear-gradient(160deg, #3a4556, #151a22 38%, #0d1117 70%, #2a3341);
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.08),
    0 30px 60px -30px rgb(0 0 0 / 0.85);
}

.frame img {
  display: block;
  width: 100%;
  height: auto;
  aspect-ratio: 1179 / 2556;
  object-fit: cover;
  border-radius: 35px;
  background: #0b0f15;
}

figcaption {
  margin-top: 0.9rem;
  text-align: center;
  font-size: 0.9rem;
  color: var(--color-fg-muted);
}
</style>
