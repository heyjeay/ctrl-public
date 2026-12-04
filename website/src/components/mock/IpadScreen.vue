<script setup>
import UiIcon from '@/components/UiIcon.vue';

// An iPad in landscape running CTRL's Screen tab: the PC's desktop live in the middle, the tab bar on
// top and the display controls below. Sized in em, and the em follows the iPad's width (1.6% of it), so
// the whole picture scales like an image.
const tabs = ['Remote', 'Trackpad', 'Keyboard', 'Screen'];
const taskbar = ['start', 'search', 'folder', 'browser', 'music', 'mail'];
</script>

<template>
  <figure class="ipad" role="img" aria-label="CTRL on an iPad, showing the PC's desktop live in the Screen tab">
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
          <div class="win browser">
            <div class="win-bar">
              <span class="win-tab">Weekend plans</span>
              <span class="win-controls"><i /><i /><i /></span>
            </div>
            <div class="win-url" />
            <div class="browser-hero" />
            <div class="lines"><i /><i /><i style="width: 70%" /><i /><i style="width: 55%" /></div>
          </div>

          <div class="win player">
            <div class="win-bar dark"><span class="win-controls"><i /><i /><i /></span></div>
            <div class="player-body">
              <div class="cover" />
              <div class="track">
                <p class="title">Late Night Drive</p>
                <p class="artist">Synth Collective</p>
                <div class="progress"><span /></div>
                <div class="buttons">
                  <span class="small" />
                  <span class="play"><UiIcon name="pause" :size="11" /></span>
                  <span class="small" />
                </div>
              </div>
            </div>
          </div>

          <svg class="pointer" viewBox="0 0 16 16">
            <path d="M2 1v12l3.2-3.1 2.3 5 2.1-.9-2.3-4.9H12z" fill="#fff" stroke="#111" stroke-width="1" />
          </svg>

          <div class="taskbar">
            <span v-for="icon in taskbar" :key="icon" class="app" :class="icon" />
            <span class="clock">9:41</span>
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

/* The PC's desktop (16:10) */
.desktop {
  position: absolute;
  top: 6em;
  left: 50%;
  width: 47.5em;
  aspect-ratio: 16 / 10;
  overflow: hidden;
  border-radius: 0.9em;
  background:
    radial-gradient(55% 75% at 72% 38%, #4a7dff 0%, transparent 62%),
    radial-gradient(45% 60% at 28% 75%, #2a4fd0 0%, transparent 65%),
    linear-gradient(135deg, #0b1d4d, #1a3a8f 50%, #0a1433);
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.14),
    0 1.5em 3em -1em rgb(0 0 0 / 0.6);
  transform: translateX(-50%);
}

.win {
  position: absolute;
  overflow: hidden;
  border-radius: 0.6em;
  box-shadow: 0 1em 2.5em -0.5em rgb(0 0 0 / 0.55);
}

.win-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 1.7em;
  padding-left: 0.6em;
  background: #e9ecf2;
}

.win-bar.dark {
  justify-content: flex-end;
  background: #1c1f27;
}

.win-tab {
  padding: 0.25em 0.8em;
  border-radius: 0.4em 0.4em 0 0;
  background: #fff;
  font-size: 0.6em;
  color: #333;
}

.win-controls {
  display: flex;
}

.win-controls i {
  width: 2.2em;
  height: 1.7em;
  background:
    linear-gradient(currentColor, currentColor) center / 0.7em 1px no-repeat;
  color: #888;
}

.browser {
  top: 2.2em;
  left: 2.8em;
  width: 25em;
  height: 17em;
  background: #fff;
}

.win-url {
  height: 1.1em;
  margin: 0.4em 0.6em;
  border-radius: 1em;
  background: #eef0f4;
}

.browser-hero {
  height: 5.2em;
  margin: 0.6em 0.9em 0;
  border-radius: 0.5em;
  background: linear-gradient(120deg, #7aa2ff, #3f5bd8);
}

.lines {
  display: grid;
  gap: 0.55em;
  margin: 0.9em;
}

.lines i {
  display: block;
  height: 0.5em;
  border-radius: 0.3em;
  background: #e1e5ec;
}

.player {
  top: 8.5em;
  left: 20.5em;
  width: 23em;
  height: 13em;
  background: #15171d;
}

.player-body {
  display: flex;
  gap: 1em;
  padding: 1em;
}

.cover {
  flex: none;
  width: 8.5em;
  height: 8.5em;
  border-radius: 0.5em;
  background:
    radial-gradient(60% 60% at 30% 30%, #8f7dff, transparent 70%),
    linear-gradient(135deg, #3b2fb0, #142a6b);
}

.track {
  flex: 1;
  min-width: 0;
  padding-top: 0.6em;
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
  margin-top: 1.6em;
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

.buttons {
  display: flex;
  align-items: center;
  gap: 1em;
  margin-top: 1.2em;
}

.buttons .small {
  width: 1.1em;
  height: 1.1em;
  border-radius: 0.2em;
  background: rgb(255 255 255 / 0.35);
}

.buttons .play {
  display: grid;
  place-items: center;
  width: 2.2em;
  height: 2.2em;
  border-radius: 50%;
  background: #fff;
  color: #15171d;
}

.buttons .play :deep(svg) {
  width: 1em;
  height: 1em;
}

.pointer {
  position: absolute;
  top: 19.6em;
  left: 32.2em;
  width: 1.4em;
  height: 1.4em;
}

.taskbar {
  position: absolute;
  right: 0;
  bottom: 0;
  left: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.55em;
  height: 2.3em;
  background: rgb(16 20 32 / 0.75);
}

.app {
  width: 1.3em;
  height: 1.3em;
  border-radius: 0.3em;
  background: rgb(255 255 255 / 0.85);
}

.app.start {
  background:
    linear-gradient(#5aa7ff, #5aa7ff) 0 0 / 46% 46% no-repeat,
    linear-gradient(#5aa7ff, #5aa7ff) 100% 0 / 46% 46% no-repeat,
    linear-gradient(#5aa7ff, #5aa7ff) 0 100% / 46% 46% no-repeat,
    linear-gradient(#5aa7ff, #5aa7ff) 100% 100% / 46% 46% no-repeat;
}

.app.search {
  border-radius: 50%;
  background: transparent;
  box-shadow: inset 0 0 0 0.18em rgb(255 255 255 / 0.85);
  transform: scale(0.8);
}

.app.folder {
  background: linear-gradient(180deg, #ffd56a, #f0b429);
}

.app.browser {
  border-radius: 50%;
  background: conic-gradient(from 200deg, #2fd0c0, #3b82f6, #2fd0c0);
}

.app.music {
  background: linear-gradient(135deg, #8f7dff, #4b3fd1);
}

.app.mail {
  background: linear-gradient(180deg, #5bb4ff, #2f6fdc);
}

.clock {
  position: absolute;
  right: 1em;
  font-size: 0.6em;
  color: rgb(255 255 255 / 0.85);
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
