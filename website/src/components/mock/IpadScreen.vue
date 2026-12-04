<script setup>
import desktop from '@/assets/desktop.jpg';
import UiIcon from '@/components/UiIcon.vue';

// An iPad Pro in landscape running CTRL's Screen tab, full screen: a real Windows 11 desktop
// (assets/desktop.jpg, built from real window captures) with CTRL's tab bar floating on top.
// Sized in em, and the em follows the iPad's width (1.6% of it), so it scales like an image.
const tabs = ['Remote', 'Trackpad', 'Keyboard', 'Screen'];
</script>

<template>
  <figure class="ipad" role="img" aria-label="CTRL on an iPad Pro, showing the PC's Windows desktop full screen in the Screen tab">
    <div class="frame" aria-hidden="true">
      <span class="button volume-up" />
      <span class="button volume-down" />
      <span class="button top" />
      <div class="bezel">
        <span class="camera" />
        <div class="screen">
          <img :src="desktop" alt="" width="1716" height="1200" decoding="async" />
          <div class="status">
            <span>9:41&nbsp;&nbsp;Fri 5 Dec</span>
            <span class="status-right"><UiIcon name="wifi" :size="12" />100%<span class="battery"><span /></span></span>
          </div>
          <div class="tabs">
            <span v-for="tab in tabs" :key="tab" :class="{ active: tab === 'Screen' }">{{ tab }}</span>
          </div>
          <!-- On Spotify's play button -->
          <svg class="pointer" viewBox="0 0 16 16">
            <path d="M2 1v12l3.2-3.1 2.3 5 2.1-.9-2.3-4.9H12z" fill="#fff" stroke="#111" stroke-width="1" />
          </svg>
        </div>
      </div>
    </div>
  </figure>
</template>

<style scoped>
.ipad {
  container-type: inline-size;
  padding: 0.5% 0.5% 0 0; /* room for the buttons on the top and right edges */
}

/* Space Black aluminium band */
.frame {
  position: relative;
  padding: 0.3em;
  border-radius: 3.9em;
  background: linear-gradient(145deg, #74777d 0%, #2d2f33 12%, #1b1c1f 50%, #2d2f33 88%, #74777d 100%);
  box-shadow:
    inset 0 0 0 1px rgb(255 255 255 / 0.16),
    0 0 0 1px rgb(0 0 0 / 0.6),
    0 3em 7em -2em rgb(0 0 0 / 0.85);
  font-size: 1.6cqw;
}

.button {
  position: absolute;
  border-radius: 0.2em;
  background: linear-gradient(180deg, #6a6d73, #2b2d31);
}

/* Landscape with the camera on top: volume buttons on the top edge, top button on the right */
.volume-up,
.volume-down {
  top: -0.2em;
  width: 2.6em;
  height: 0.28em;
}

.volume-up {
  right: 7.6em;
}

.volume-down {
  right: 10.8em;
}

.top {
  top: 5.5em;
  right: -0.2em;
  width: 0.28em;
  height: 3em;
  background: linear-gradient(90deg, #6a6d73, #2b2d31);
}

/* Black glass around the display */
.bezel {
  position: relative;
  padding: 1.05em;
  border-radius: 3.6em;
  background: #040404;
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.05);
}

.camera {
  position: absolute;
  top: 0.38em;
  left: 50%;
  width: 0.34em;
  height: 0.34em;
  border-radius: 50%;
  background: radial-gradient(circle at 40% 35%, #34476a, #070a10 62%);
  transform: translateX(-50%);
}

.screen {
  position: relative;
  aspect-ratio: 1.43;
  overflow: hidden;
  border-radius: 2.5em;
  background: #000;
  color: #fff;
  font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;
}

.screen img {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.status {
  position: absolute;
  top: 0.7em;
  right: 1.8em;
  left: 1.8em;
  display: flex;
  justify-content: space-between;
  font-size: 0.78em;
  font-weight: 600;
  text-shadow: 0 1px 2px rgb(0 0 0 / 0.5);
}

.status-right {
  display: flex;
  align-items: center;
  gap: 0.45em;
}

.status-right :deep(svg) {
  width: 1.15em;
  height: 1.15em;
}

.battery {
  width: 1.9em;
  height: 0.9em;
  padding: 0.1em;
  border: 1px solid rgb(255 255 255 / 0.7);
  border-radius: 0.28em;
}

.battery > span {
  display: block;
  width: 100%;
  height: 100%;
  border-radius: 0.12em;
  background: #fff;
}

/* CTRL's floating tab bar, Liquid Glass style */
.tabs {
  position: absolute;
  top: 2.1em;
  left: 50%;
  display: flex;
  gap: 0.2em;
  padding: 0.28em;
  border: 1px solid rgb(255 255 255 / 0.22);
  border-radius: 2em;
  background: rgb(26 30 40 / 0.5);
  box-shadow:
    inset 0 1px 0 rgb(255 255 255 / 0.25),
    0 0.6em 1.6em rgb(0 0 0 / 0.35);
  -webkit-backdrop-filter: blur(14px) saturate(160%);
  backdrop-filter: blur(14px) saturate(160%);
  font-size: 0.8em;
  font-weight: 600;
  transform: translateX(-50%);
}

.tabs span {
  padding: 0.45em 1em;
  border-radius: 2em;
  color: rgb(255 255 255 / 0.75);
}

.tabs .active {
  background: rgb(255 255 255 / 0.22);
  color: #fff;
}

.pointer {
  position: absolute;
  top: 82%;
  left: 58.7%;
  width: 1.3em;
  height: 1.3em;
  filter: drop-shadow(0 1px 1px rgb(0 0 0 / 0.5));
}
</style>
