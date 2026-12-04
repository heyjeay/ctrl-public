<script setup>
import KeyboardScreen from '@/components/mock/KeyboardScreen.vue';
import PairScreen from '@/components/mock/PairScreen.vue';
import PhoneFrame from '@/components/mock/PhoneFrame.vue';
import RemoteScreen from '@/components/mock/RemoteScreen.vue';
import ScreenScreen from '@/components/mock/ScreenScreen.vue';
import SettingsScreen from '@/components/mock/SettingsScreen.vue';
import TrackpadScreen from '@/components/mock/TrackpadScreen.vue';
import { site } from '@/config/site';

// "A look at the app": the shots listed in config/site.js, either real screenshots (`src`) or
// placeholders drawn in HTML (`mock`). Hidden while the list is empty.
const base = import.meta.env.BASE_URL;
const shots = site.screenshots;

const MOCKS = {
  pair: { screen: PairScreen, frame: { status: '', tabs: false } },
  settings: { screen: SettingsScreen, frame: { title: 'Settings', status: '', tabs: false } },
  remote: { screen: RemoteScreen, frame: { title: 'Remote', tab: 'remote' } },
  trackpad: { screen: TrackpadScreen, frame: { title: 'Trackpad', tab: 'trackpad' } },
  keyboard: { screen: KeyboardScreen, frame: { title: 'Keyboard', tab: 'keyboard' } },
  screen: { screen: ScreenScreen, frame: { title: 'Screen', tab: 'screen' } },
};
</script>

<template>
  <section v-if="shots.length" class="pt-[clamp(6rem,12vw,10rem)]" aria-labelledby="shots-title">
    <div class="wrap">
      <h2 id="shots-title" v-rise class="headline">A look at the app.</h2>
    </div>
    <div class="wrap strip mt-12">
      <figure v-for="shot in shots" :key="shot.src || shot.mock + shot.caption" v-rise class="shot">
        <div v-if="shot.mock && MOCKS[shot.mock]" class="mock">
          <PhoneFrame v-bind="MOCKS[shot.mock].frame" :wallpaper="shot.wallpaper || 'steel'" :label="shot.alt">
            <component :is="MOCKS[shot.mock].screen" />
          </PhoneFrame>
        </div>
        <div v-else class="frame">
          <img :src="base + shot.src" :alt="shot.alt" width="1179" height="2556" loading="lazy" decoding="async" />
        </div>
        <figcaption class="fine">{{ shot.caption }}</figcaption>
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

.mock {
  display: flex;
  justify-content: center;
}

.mock :deep(.ph) {
  zoom: 0.74;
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
  color: var(--color-ink-2);
}
</style>
