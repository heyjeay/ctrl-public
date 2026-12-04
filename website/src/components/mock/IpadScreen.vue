<script setup>
import desktop from '@/assets/desktop.jpg';
import UiIcon from '@/components/UiIcon.vue';

// An iPad in landscape running CTRL's Screen tab: a real Windows 11 desktop (a screenshot, assets/desktop.jpg)
// live in the middle, the tab bar on top and the display controls below. Sized in em, and the em follows the
// iPad's width (1.6% of it), so it scales like an image.
const tabs = ['Remote', 'Trackpad', 'Keyboard', 'Screen'];
</script>

<template>
  <figure class="ipad" role="img" aria-label="CTRL on an iPad, showing the PC's Windows desktop live in the Screen tab">
    <div class="ipad-body" aria-hidden="true">
      <div class="ipad-screen">
        <div class="status">
          <span>9:41&nbsp;&nbsp;Fri 5 Dec</span>
          <span class="status-right"><UiIcon name="wifi" :size="12" /><span class="battery"><span /></span></span>
        </div>

        <div class="tabs">
          <span v-for="tab in tabs" :key="tab" :class="{ active: tab === 'Screen' }">{{ tab }}</span>
        </div>

        <!-- The PC's desktop, as CTRL streams it -->
        <div class="desktop">
          <img :src="desktop" alt="" width="1600" height="1000" decoding="async" />
          <svg class="pointer" viewBox="0 0 16 16">
            <path d="M2 1v12l3.2-3.1 2.3 5 2.1-.9-2.3-4.9H12z" fill="#fff" stroke="#111" stroke-width="1" />
          </svg>
        </div>

        <div class="toolbar">
          <span class="chip"><UiIcon name="monitor" :size="12" />Monitor 1</span>
          <span class="chip">Fit</span>
          <span class="chip">Trackpad Mode<span class="switch" /></span>
          <span class="chip on">High</span>
        </div>
      </div>
    </div>
  </figure>
</template>

<style scoped>
.ipad {
  container-type: inline-size;
}

.ipad-body {
  padding: 1.3em;
  border-radius: 3em;
  background: linear-gradient(160deg, #3a4556, #151a22 38%, #0d1117 70%, #2a3341);
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.08),
    0 3em 7em -2em rgb(0 0 0 / 0.85);
  font-size: 1.6cqw;
}

.ipad-screen {
  position: relative;
  aspect-ratio: 1.43;
  overflow: hidden;
  border-radius: 1.8em;
  background:
    radial-gradient(70% 60% at 15% 0%, #4d6684 0%, transparent 60%),
    radial-gradient(60% 60% at 100% 80%, #2c3d55 0%, transparent 65%),
    linear-gradient(180deg, #1a2331, #0b0f15);
  color: #fff;
  font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;
}

.status {
  position: absolute;
  top: 0.75em;
  right: 1.6em;
  left: 1.6em;
  display: flex;
  justify-content: space-between;
  font-size: 0.8em;
  font-weight: 600;
}

.status-right {
  display: flex;
  align-items: center;
  gap: 0.5em;
}

.status-right :deep(svg) {
  width: 1.1em;
  height: 1.1em;
}

.battery {
  width: 1.9em;
  height: 0.9em;
  padding: 0.1em;
  border: 1px solid rgb(255 255 255 / 0.6);
  border-radius: 0.28em;
}

.battery > span {
  display: block;
  width: 72%;
  height: 100%;
  border-radius: 0.12em;
  background: #fff;
}

/* iPadOS floating tab bar */
.tabs {
  position: absolute;
  top: 2.3em;
  left: 50%;
  display: flex;
  gap: 0.2em;
  padding: 0.3em;
  border: 1px solid rgb(255 255 255 / 0.14);
  border-radius: 2em;
  background: rgb(30 38 50 / 0.6);
  box-shadow: inset 0 1px 0 rgb(255 255 255 / 0.15);
  font-size: 0.85em;
  font-weight: 600;
  transform: translateX(-50%);
}

.tabs span {
  padding: 0.45em 1em;
  border-radius: 2em;
  color: rgb(255 255 255 / 0.65);
}

.tabs .active {
  background: rgb(255 255 255 / 0.16);
  color: #fff;
}

/* The PC's desktop (16:10) */
.desktop {
  position: absolute;
  top: 6em;
  left: 50%;
  width: 47.5em;
  aspect-ratio: 16 / 10;
  overflow: hidden;
  border-radius: 0.9em;
  background: #030617;
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.14),
    0 1.5em 3em -1em rgb(0 0 0 / 0.6);
  transform: translateX(-50%);
}

.desktop img {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.pointer {
  position: absolute;
  top: 46%;
  left: 63%;
  width: 1.4em;
  height: 1.4em;
  filter: drop-shadow(0 1px 1px rgb(0 0 0 / 0.5));
}

/* Display controls, a floating glass bar */
.toolbar {
  position: absolute;
  bottom: 1.2em;
  left: 50%;
  display: flex;
  gap: 0.4em;
  padding: 0.35em;
  border: 1px solid rgb(255 255 255 / 0.14);
  border-radius: 2em;
  background: rgb(30 38 50 / 0.6);
  box-shadow: inset 0 1px 0 rgb(255 255 255 / 0.15);
  font-size: 0.8em;
  font-weight: 600;
  white-space: nowrap;
  transform: translateX(-50%);
}

.chip {
  display: flex;
  align-items: center;
  gap: 0.5em;
  padding: 0.5em 1em;
  border-radius: 2em;
  background: rgb(255 255 255 / 0.1);
}

.chip :deep(svg) {
  width: 1.1em;
  height: 1.1em;
}

.chip.on {
  background: rgb(255 255 255 / 0.9);
  color: #0b1017;
}

.switch {
  position: relative;
  width: 2.2em;
  height: 1.3em;
  border-radius: 1em;
  background: #4cc771;
}

.switch::after {
  content: '';
  position: absolute;
  top: 0.12em;
  right: 0.12em;
  width: 1.06em;
  height: 1.06em;
  border-radius: 50%;
  background: #fff;
}
</style>
