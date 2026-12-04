<script setup>
import UiIcon from '@/components/UiIcon.vue';

const power = [
  { icon: 'lock', label: 'Lock' },
  { icon: 'moon', label: 'Sleep' },
  { icon: 'rotate', label: 'Restart' },
  { icon: 'power', label: 'Shut Down' },
];

const tabs = [
  { icon: 'grid', label: 'Remote', active: true },
  { icon: 'trackpad', label: 'Trackpad' },
  { icon: 'keyboard', label: 'Keyboard' },
  { icon: 'monitor', label: 'Screen' },
];
</script>

<template>
  <figure class="phone" role="img" aria-label="The CTRL app on a phone, showing media, volume and power controls">
    <div class="screen" aria-hidden="true">
      <div class="status">
        <span>9:41</span>
        <span class="battery"><span /></span>
      </div>

      <div class="head">
        <p class="connected"><span class="dot" />Desktop · Connected</p>
        <p class="title">Remote</p>
      </div>

      <div class="cells">
        <div class="cell">
          <p class="label">Media</p>
          <div class="media">
            <span class="round"><UiIcon name="skip-back" :size="17" /></span>
            <span class="round big"><UiIcon name="pause" :size="20" /></span>
            <span class="round"><UiIcon name="skip-forward" :size="17" /></span>
          </div>
        </div>

        <div class="cell">
          <p class="label">Volume</p>
          <div class="volume">
            <UiIcon name="volume" :size="17" />
            <span class="track"><span class="fill" /><span class="knob" /></span>
            <span class="value">64</span>
          </div>
        </div>

        <div class="cell">
          <p class="label">Power</p>
          <div class="power">
            <span v-for="item in power" :key="item.label" class="tile">
              <UiIcon :name="item.icon" :size="16" />
              {{ item.label }}
            </span>
          </div>
        </div>
      </div>

      <div class="tabbar">
        <span v-for="tab in tabs" :key="tab.label" class="tab" :class="{ active: tab.active }">
          <UiIcon :name="tab.icon" :size="19" />
          <span>{{ tab.label }}</span>
        </span>
      </div>
    </div>
  </figure>
</template>

<style scoped>
.phone {
  position: relative;
  width: 300px;
  aspect-ratio: 300 / 620;
  padding: 10px;
  border-radius: 54px;
  background: linear-gradient(160deg, #3a4556, #151a22 38%, #0d1117 70%, #2a3341);
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.08),
    0 50px 120px -40px rgb(0 0 0 / 0.9),
    0 30px 90px -50px rgb(103 129 159 / 0.55);
}

.screen {
  position: relative;
  height: 100%;
  overflow: hidden;
  border-radius: 44px;
  background:
    radial-gradient(120% 70% at 15% 0%, #4d6684 0%, transparent 60%),
    radial-gradient(90% 60% at 100% 65%, #2c3d55 0%, transparent 65%),
    linear-gradient(180deg, #1a2331, #0b0f15);
  color: #fff;
}

.status {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 28px 0;
  font-size: 14px;
  font-weight: 600;
}

.battery {
  width: 24px;
  height: 11px;
  padding: 1px;
  border: 1px solid rgb(255 255 255 / 0.6);
  border-radius: 3.5px;
}

.battery > span {
  display: block;
  width: 72%;
  height: 100%;
  border-radius: 1.5px;
  background: #fff;
}

.head {
  padding: 22px 22px 0;
}

.connected {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  color: rgb(255 255 255 / 0.65);
}

.dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--color-ok);
}

.title {
  margin-top: 2px;
  font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', system-ui, sans-serif; /* iOS large title */
  font-size: 30px;
  font-weight: 700;
  letter-spacing: -0.02em;
}

.cells {
  display: grid;
  gap: 10px;
  padding: 14px 14px 0;
}

.cell {
  padding: 11px 14px 14px;
  border: 1px solid rgb(255 255 255 / 0.12);
  border-radius: 22px;
  background: rgb(255 255 255 / 0.09);
  box-shadow: inset 0 1px 0 rgb(255 255 255 / 0.12);
}

.label {
  margin-bottom: 9px;
  font-size: 12px;
  font-weight: 600;
  color: rgb(255 255 255 / 0.55);
}

.media {
  display: flex;
  align-items: center;
  justify-content: space-around;
}

.round {
  display: grid;
  place-items: center;
  width: 40px;
  height: 40px;
  border-radius: 50%;
  background: rgb(255 255 255 / 0.1);
}

.round.big {
  width: 50px;
  height: 50px;
  background: rgb(255 255 255 / 0.92);
  color: #0b1017;
}

.volume {
  display: flex;
  align-items: center;
  gap: 10px;
  color: rgb(255 255 255 / 0.75);
}

.track {
  position: relative;
  flex: 1;
  height: 6px;
  border-radius: 3px;
  background: rgb(255 255 255 / 0.16);
}

.fill {
  position: absolute;
  inset: 0 36% 0 0;
  border-radius: 3px;
  background: rgb(255 255 255 / 0.9);
}

.knob {
  position: absolute;
  top: 50%;
  left: 64%;
  width: 20px;
  height: 20px;
  border-radius: 50%;
  background: #fff;
  box-shadow: 0 2px 6px rgb(0 0 0 / 0.35);
  transform: translate(-50%, -50%);
}

.value {
  width: 22px;
  text-align: right;
  font-size: 13px;
  font-variant-numeric: tabular-nums;
}

.power {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}

.tile {
  display: flex;
  align-items: center;
  gap: 7px;
  padding: 10px;
  border-radius: 14px;
  background: rgb(255 255 255 / 0.08);
  font-size: 12.5px;
  font-weight: 500;
  white-space: nowrap;
}

.tabbar {
  position: absolute;
  right: 14px;
  bottom: 16px;
  left: 14px;
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  padding: 6px;
  border: 1px solid rgb(255 255 255 / 0.14);
  border-radius: 30px;
  background: rgb(30 38 50 / 0.55);
  box-shadow:
    inset 0 1px 0 rgb(255 255 255 / 0.15),
    0 10px 30px rgb(0 0 0 / 0.35);
  -webkit-backdrop-filter: blur(20px) saturate(150%);
  backdrop-filter: blur(20px) saturate(150%);
}

.tab {
  display: grid;
  justify-items: center;
  gap: 2px;
  padding: 6px 0;
  border-radius: 24px;
  font-size: 10px;
  font-weight: 600;
  color: rgb(255 255 255 / 0.6);
}

.tab.active {
  background: rgb(255 255 255 / 0.14);
  color: #fff;
}

/* The inner layout is sized for 300 px; on very narrow screens shrink the whole phone instead. */
@media (max-width: 340px) {
  .phone {
    zoom: 0.9;
  }
}
</style>
