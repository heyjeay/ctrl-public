<script setup>
import UiIcon from '@/components/UiIcon.vue';

// An iPad in landscape running CTRL's Screen tab: the PC's Windows 11 desktop live in the middle (a dark
// blue wallpaper drawn here, File Explorer and a music player), the tab bar on top and the display
// controls below. Sized in em, and the em follows the iPad's width (1.6% of it), so it scales like an image.
const tabs = ['Remote', 'Trackpad', 'Keyboard', 'Screen'];
const sidebar = ['Home', 'Gallery', 'Desktop', 'Downloads', 'Documents', 'Pictures', 'Music'];
const folders = ['Desktop', 'Downloads', 'Documents', 'Pictures', 'Music', 'Videos'];
const taskbar = [
  { id: 'start' },
  { id: 'search' },
  { id: 'taskview' },
  { id: 'explorer', running: true },
  { id: 'browser', running: true },
  { id: 'terminal' },
  { id: 'music', running: true, active: true },
  { id: 'settings' },
];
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
          <svg class="wallpaper" viewBox="0 0 1600 1000" preserveAspectRatio="xMidYMid slice">
            <defs>
              <linearGradient id="wp-a" x1="0" y1="0.2" x2="1" y2="0.8">
                <stop offset="0" stop-color="#0d2fd0" />
                <stop offset="0.45" stop-color="#1c46ff" />
                <stop offset="1" stop-color="#071160" />
              </linearGradient>
              <linearGradient id="wp-b" x1="0" y1="0" x2="1" y2="0.3">
                <stop offset="0" stop-color="#2452ff" />
                <stop offset="0.6" stop-color="#0b1f9e" />
                <stop offset="1" stop-color="#050c45" />
              </linearGradient>
              <linearGradient id="wp-c" x1="0" y1="1" x2="0.3" y2="0">
                <stop offset="0" stop-color="#8cc4ff" />
                <stop offset="0.35" stop-color="#2f6bff" />
                <stop offset="1" stop-color="#0a1a7a" />
              </linearGradient>
              <radialGradient id="wp-glow" cx="0.5" cy="0.5" r="0.5">
                <stop offset="0" stop-color="#4d86ff" stop-opacity="0.85" />
                <stop offset="1" stop-color="#4d86ff" stop-opacity="0" />
              </radialGradient>
              <filter id="wp-blur" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="34" /></filter>
              <filter id="wp-soft" x="-10%" y="-10%" width="120%" height="120%"><feGaussianBlur stdDeviation="6" /></filter>
            </defs>
            <rect width="1600" height="1000" fill="#030617" />
            <path d="M-80 300 C 180 170 520 190 760 360 C 930 480 860 760 760 1060 L -80 1060 Z" fill="url(#wp-a)" />
            <ellipse cx="430" cy="500" rx="360" ry="250" fill="url(#wp-glow)" filter="url(#wp-blur)" />
            <path
              d="M-60 210 C 320 70 860 30 1660 -60 L 1660 40 C 1120 90 640 180 200 360 C 120 300 40 250 -60 260 Z"
              fill="url(#wp-b)"
            />
            <path d="M120 240 C 520 130 960 70 1620 10" fill="none" stroke="#8fb6ff" stroke-opacity="0.45" stroke-width="4" filter="url(#wp-soft)" />
            <path d="M1060 1060 C 1060 780 1140 520 1360 250 C 1430 170 1520 100 1660 60 L 1660 1060 Z" fill="#0a1d8c" opacity="0.85" />
            <path d="M1240 1060 C 1210 860 1260 640 1420 420 C 1480 340 1560 280 1660 240 L 1660 1060 Z" fill="url(#wp-c)" />
            <path d="M1270 1060 C 1250 880 1300 680 1440 470" fill="none" stroke="#bfe0ff" stroke-opacity="0.5" stroke-width="5" filter="url(#wp-soft)" />
            <path d="M760 360 C 860 430 900 520 880 640" fill="none" stroke="#6f9bff" stroke-opacity="0.35" stroke-width="6" filter="url(#wp-soft)" />
          </svg>

          <div class="icons">
            <span class="dicon"><i class="bin" /><b>Recycle Bin</b></span>
            <span class="dicon"><i class="thispc" /><b>This PC</b></span>
          </div>

          <!-- File Explorer -->
          <div class="win win-explorer">
            <div class="titlebar">
              <span class="wtab"><i class="mini-folder" />Home</span>
              <span class="controls"><i class="min" /><i class="max" /><i class="close" /></span>
            </div>
            <div class="toolbar-row">
              <span class="nav">‹&nbsp;&nbsp;›</span>
              <span class="address">Home</span>
              <span class="search">Search Home</span>
            </div>
            <div class="explorer-body">
              <ul class="side">
                <li v-for="(item, i) in sidebar" :key="item" :class="{ on: i === 0 }">{{ item }}</li>
              </ul>
              <div class="main">
                <p class="section">Quick access</p>
                <div class="folders">
                  <span v-for="folder in folders" :key="folder" class="folder"><i />{{ folder }}</span>
                </div>
              </div>
            </div>
          </div>

          <!-- Music player -->
          <div class="win win-player">
            <div class="titlebar"><span class="app-title">Media Player</span><span class="controls"><i class="min" /><i class="max" /><i class="close" /></span></div>
            <div class="player-body">
              <div class="cover" />
              <div class="track">
                <p class="title">Late Night Drive</p>
                <p class="artist">Synth Collective</p>
                <div class="progress"><span /></div>
                <p class="times"><span>1:42</span><span>4:05</span></p>
                <div class="buttons">
                  <UiIcon name="skip-back" :size="10" />
                  <span class="play"><UiIcon name="pause" :size="10" /></span>
                  <UiIcon name="skip-forward" :size="10" />
                </div>
              </div>
            </div>
          </div>

          <svg class="pointer" viewBox="0 0 16 16">
            <path d="M2 1v12l3.2-3.1 2.3 5 2.1-.9-2.3-4.9H12z" fill="#fff" stroke="#111" stroke-width="1" />
          </svg>

          <div class="taskbar">
            <div class="apps">
              <span v-for="app in taskbar" :key="app.id" class="app" :class="[app.id, { running: app.running, active: app.active }]">
                <i />
              </span>
            </div>
            <div class="tray">
              <span class="tray-icons">⌃&nbsp;&nbsp;<UiIcon name="wifi" :size="9" /><UiIcon name="volume" :size="9" /></span>
              <span class="clock"><b>9:41 PM</b><b>12/5/2026</b></span>
            </div>
          </div>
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

/* ---------- The PC's desktop (16:10), Windows 11 in dark mode ---------- */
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
  font-family: 'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif;
  transform: translateX(-50%);
}

.wallpaper {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
}

.icons {
  position: absolute;
  top: 0.8em;
  left: 0.7em;
  display: grid;
  gap: 0.9em;
}

.dicon {
  display: grid;
  justify-items: center;
  gap: 0.2em;
  width: 3.6em;
}

.dicon i {
  width: 1.9em;
  height: 1.9em;
  border-radius: 0.3em;
}

.dicon .bin {
  border-radius: 0.2em 0.2em 0.5em 0.5em;
  background: linear-gradient(180deg, rgb(255 255 255 / 0.55), rgb(190 210 235 / 0.25));
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.5);
}

.dicon .thispc {
  background:
    linear-gradient(#2b8bff, #1557d6) 50% 20% / 85% 60% no-repeat,
    linear-gradient(#cfd6e2, #cfd6e2) 50% 92% / 45% 10% no-repeat;
}

.dicon b {
  font-size: 0.5em;
  font-weight: 400;
  text-align: center;
  text-shadow: 0 1px 2px rgb(0 0 0 / 0.9);
}

.win {
  position: absolute;
  overflow: hidden;
  border-radius: 0.55em;
  background: #202020;
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.1),
    0 1em 2.5em -0.4em rgb(0 0 0 / 0.65);
  color: #f2f2f2;
}

.titlebar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 1.8em;
  padding-left: 0.6em;
  background: #1b1b1b;
}

.wtab {
  display: flex;
  align-items: center;
  gap: 0.4em;
  align-self: flex-end;
  height: 1.45em;
  padding: 0 1.2em 0 0.6em;
  border-radius: 0.45em 0.45em 0 0;
  background: #2b2b2b;
  font-size: 0.55em;
}

.mini-folder {
  width: 1em;
  height: 0.8em;
  border-radius: 0.15em;
  background: linear-gradient(180deg, #ffd56a, #f0b429);
}

.app-title {
  font-size: 0.55em;
  color: #cfcfcf;
}

.controls {
  display: flex;
  align-self: stretch;
}

.controls i {
  position: relative;
  width: 2.3em;
}

.controls i::before {
  content: '';
  position: absolute;
  top: 50%;
  left: 50%;
  width: 0.65em;
  transform: translate(-50%, -50%);
}

.controls .min::before {
  height: 1px;
  background: #d0d0d0;
}

.controls .max::before {
  height: 0.6em;
  border: 1px solid #d0d0d0;
  border-radius: 0.1em;
}

.controls .close::before {
  height: 0.65em;
  background:
    linear-gradient(45deg, transparent calc(50% - 0.5px), #d0d0d0 calc(50% - 0.5px), #d0d0d0 calc(50% + 0.5px), transparent calc(50% + 0.5px)),
    linear-gradient(-45deg, transparent calc(50% - 0.5px), #d0d0d0 calc(50% - 0.5px), #d0d0d0 calc(50% + 0.5px), transparent calc(50% + 0.5px));
}

/* File Explorer */
.win-explorer {
  top: 1.6em;
  left: 5.2em;
  width: 25.5em;
  height: 17.2em;
}

.toolbar-row {
  display: flex;
  align-items: center;
  gap: 0.6em;
  height: 1.9em;
  padding: 0 0.7em;
  background: #2b2b2b;
  border-bottom: 1px solid rgb(255 255 255 / 0.06);
  font-size: 0.55em;
  color: #cfcfcf;
}

.address {
  flex: 1;
  padding: 0.35em 0.8em;
  border-radius: 0.4em;
  background: #1f1f1f;
}

.search {
  width: 30%;
  padding: 0.35em 0.8em;
  border-radius: 0.4em;
  background: #1f1f1f;
  color: #8a8a8a;
}

.explorer-body {
  display: flex;
  height: calc(100% - 3.7em);
}

.side {
  width: 6.2em;
  padding: 0.5em 0.3em;
  border-right: 1px solid rgb(255 255 255 / 0.06);
  font-size: 0.5em;
  list-style: none;
}

.side li {
  padding: 0.35em 0.6em;
  border-radius: 0.35em;
  color: #d6d6d6;
}

.side li.on {
  background: rgb(255 255 255 / 0.08);
}

.main {
  flex: 1;
  padding: 0.7em 0.9em;
}

.section {
  font-size: 0.55em;
  font-weight: 600;
  color: #d6d6d6;
}

.folders {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 0.7em 0.5em;
  margin-top: 0.7em;
}

.folder {
  display: grid;
  justify-items: center;
  gap: 0.3em;
  font-size: 0.5em;
  color: #e6e6e6;
}

.folder i {
  width: 4.6em;
  height: 3.6em;
  border-radius: 0.35em;
  background:
    linear-gradient(180deg, #ffd56a, #f0b429) 0 0.6em / 100% calc(100% - 0.6em) no-repeat,
    linear-gradient(#e7a91f, #e7a91f) 0 0 / 45% 1em no-repeat;
}

/* Music player */
.win-player {
  top: 8.2em;
  left: 22.8em;
  width: 22em;
  height: 12.6em;
  background: #1c1c1c;
}

.player-body {
  display: flex;
  gap: 1em;
  padding: 0.9em;
}

.cover {
  flex: none;
  width: 8.8em;
  height: 8.8em;
  border-radius: 0.45em;
  background:
    radial-gradient(60% 60% at 30% 30%, #8f7dff, transparent 70%),
    linear-gradient(135deg, #3b2fb0, #142a6b);
}

.track {
  flex: 1;
  min-width: 0;
  padding-top: 0.5em;
}

.title {
  font-size: 0.95em;
  font-weight: 700;
}

.artist {
  margin-top: 0.25em;
  font-size: 0.7em;
  color: rgb(255 255 255 / 0.55);
}

.progress {
  height: 0.3em;
  margin-top: 1.4em;
  border-radius: 1em;
  background: rgb(255 255 255 / 0.16);
}

.progress span {
  display: block;
  width: 42%;
  height: 100%;
  border-radius: 1em;
  background: #fff;
}

.times {
  display: flex;
  justify-content: space-between;
  margin-top: 0.35em;
  font-size: 0.5em;
  color: rgb(255 255 255 / 0.55);
}

.buttons {
  display: flex;
  align-items: center;
  gap: 1.1em;
  margin-top: 0.7em;
  color: rgb(255 255 255 / 0.8);
}

.buttons :deep(svg) {
  width: 0.9em;
  height: 0.9em;
}

.buttons .play {
  display: grid;
  place-items: center;
  width: 2.2em;
  height: 2.2em;
  border-radius: 50%;
  background: #fff;
  color: #1c1c1c;
}

.pointer {
  position: absolute;
  top: 19.4em;
  left: 33.6em;
  width: 1.4em;
  height: 1.4em;
}

/* Taskbar */
.taskbar {
  position: absolute;
  right: 0;
  bottom: 0;
  left: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  height: 2.4em;
  background: rgb(28 30 38 / 0.82);
  box-shadow: inset 0 1px 0 rgb(255 255 255 / 0.06);
}

.apps {
  display: flex;
  gap: 0.25em;
}

.app {
  position: relative;
  display: grid;
  place-items: center;
  width: 1.9em;
  height: 1.9em;
  border-radius: 0.35em;
}

.app.active {
  background: rgb(255 255 255 / 0.08);
}

.app.running::after {
  content: '';
  position: absolute;
  bottom: 0.05em;
  width: 0.35em;
  height: 0.12em;
  border-radius: 1em;
  background: #9a9a9a;
}

.app.active::after {
  width: 0.7em;
  background: #6cb4ff;
}

.app i {
  width: 1.2em;
  height: 1.2em;
}

.app.start i {
  background:
    linear-gradient(135deg, #64b5ff, #2a7cf0) 0 0 / 46% 46% no-repeat,
    linear-gradient(135deg, #64b5ff, #2a7cf0) 100% 0 / 46% 46% no-repeat,
    linear-gradient(135deg, #64b5ff, #2a7cf0) 0 100% / 46% 46% no-repeat,
    linear-gradient(135deg, #64b5ff, #2a7cf0) 100% 100% / 46% 46% no-repeat;
}

.app.search i {
  width: 0.9em;
  height: 0.9em;
  border-radius: 50%;
  box-shadow: inset 0 0 0 0.14em #e6e6e6;
}

.app.taskview i {
  border-radius: 0.2em;
  background:
    linear-gradient(#e6e6e6, #e6e6e6) 0 0 / 60% 60% no-repeat,
    linear-gradient(#9fa3ab, #9fa3ab) 100% 100% / 60% 60% no-repeat;
  opacity: 0.85;
}

.app.explorer i {
  height: 1em;
  border-radius: 0.15em;
  background: linear-gradient(180deg, #ffd56a, #f0b429);
}

.app.browser i {
  border-radius: 50%;
  background: conic-gradient(from 200deg, #2fd0c0, #3b82f6, #2fd0c0);
}

.app.terminal i {
  border-radius: 0.22em;
  background:
    linear-gradient(#e6e6e6, #e6e6e6) 30% 40% / 25% 12% no-repeat,
    #2c2c2c;
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.2);
}

.app.music i {
  border-radius: 0.3em;
  background: linear-gradient(135deg, #8f7dff, #4b3fd1);
}

.app.settings i {
  border-radius: 50%;
  background: radial-gradient(circle, #2b2f3a 28%, #b9c0cc 30%, #b9c0cc 60%, transparent 62%);
}

.tray {
  position: absolute;
  right: 0.8em;
  display: flex;
  align-items: center;
  gap: 0.8em;
  color: #e6e6e6;
}

.tray-icons {
  display: flex;
  align-items: center;
  gap: 0.45em;
  font-size: 0.55em;
}

.tray-icons :deep(svg) {
  width: 1.3em;
  height: 1.3em;
}

.clock {
  display: grid;
  justify-items: end;
  font-size: 0.48em;
  line-height: 1.35;
}

.clock b {
  font-weight: 400;
}

/* ---------- Display controls, a floating glass bar ---------- */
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
