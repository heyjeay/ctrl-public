<script setup>
import QrPattern from './QrPattern.vue';

// CTRL's pairing page in a browser window on Windows 11. Everything is sized in em, and the em follows
// the window's width (1.6% of it), so the whole picture scales like an image.
</script>

<template>
  <figure class="pc" role="img" aria-label="The pairing page CTRL opens on the PC, with the QR code to scan">
    <div class="pc-inner" aria-hidden="true">
      <div class="pc-titlebar">
        <span class="pc-tab"><span class="pc-favicon" />Pair your phone · CTRL</span>
        <span class="pc-controls">
          <svg viewBox="0 0 10 10"><path d="M1 5h8" /></svg>
          <svg viewBox="0 0 10 10"><rect x="1.5" y="1.5" width="7" height="7" rx="1" /></svg>
          <svg viewBox="0 0 10 10"><path d="M2 2l6 6M8 2l-6 6" /></svg>
        </span>
      </div>
      <div class="pc-toolbar">
        <span class="pc-address">localhost:47800/pair</span>
      </div>
      <div class="pc-page">
        <div>
          <p class="pc-small"><span class="pc-logo">CTRL</span>CTRL for Windows on DESKTOP</p>
          <p class="pc-h1">Pair your phone</p>
          <p class="pc-p">Your phone and this PC need to be on the same Wi-Fi or network.</p>
          <ol class="pc-steps">
            <li><span>1</span>Open CTRL on your phone.</li>
            <li><span>2</span>Tap Scan QR Code and point the camera at the code.</li>
            <li><span>3</span>If Windows asks, allow CTRL on private networks.</li>
          </ol>
          <p class="pc-status"><span class="pc-dot" />Your phone is connected</p>
        </div>
        <div class="pc-card">
          <div class="pc-qr"><QrPattern /></div>
          <dl>
            <dt>Address</dt>
            <dd>192.168.1.20</dd>
            <dt>Port</dt>
            <dd>47800</dd>
            <dt>PIN</dt>
            <dd class="pin">482 913</dd>
          </dl>
        </div>
      </div>
    </div>
  </figure>
</template>

<style scoped>
.pc {
  container-type: inline-size;
}

.pc-inner {
  overflow: hidden;
  border-radius: 0.8em;
  background: #202020;
  box-shadow:
    0 0 0 1px rgb(255 255 255 / 0.12),
    0 3em 7em -2em rgb(0 0 0 / 0.85);
  font-family: 'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif;
  font-size: 1.6cqw;
  color: #f3f6fa;
}

.pc-titlebar {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  height: 2.5em;
  padding-left: 0.6em;
}

.pc-tab {
  display: flex;
  align-items: center;
  gap: 0.5em;
  height: 2em;
  padding: 0 1.2em 0 0.8em;
  border-radius: 0.5em 0.5em 0 0;
  background: #2c2c2c;
  font-size: 0.78em;
}

.pc-favicon {
  width: 1em;
  height: 1em;
  border-radius: 0.25em;
  background: linear-gradient(135deg, #5a6b82, #1d2632);
}

.pc-controls {
  display: flex;
  align-self: stretch;
}

.pc-controls svg {
  width: 3em;
  height: 100%;
  padding: 0.85em 1.1em;
  fill: none;
  stroke: #d0d0d0;
  stroke-width: 0.8;
}

.pc-toolbar {
  display: flex;
  align-items: center;
  height: 2.6em;
  padding: 0 1em;
  background: #2c2c2c;
  border-bottom: 1px solid rgb(255 255 255 / 0.06);
}

.pc-address {
  flex: 1;
  max-width: 34em;
  height: 1.9em;
  padding: 0 1em;
  border-radius: 1em;
  background: #1c1c1c;
  font-size: 0.78em;
  line-height: 1.9em;
  color: #c8c8c8;
}

.pc-page {
  display: grid;
  grid-template-columns: 1fr 19em;
  align-items: center;
  gap: 3em;
  height: 31em;
  padding: 2.5em 4em;
  background:
    radial-gradient(60em 36em at 12% -12%, #26364a 0%, transparent 60%),
    radial-gradient(46em 30em at 110% 110%, #1d2a3a 0%, transparent 55%),
    #0b1017;
}

.pc-small {
  display: flex;
  align-items: center;
  gap: 0.7em;
  font-size: 0.85em;
  color: rgb(225 232 242 / 0.66);
}

.pc-logo {
  display: grid;
  place-items: center;
  width: 2.6em;
  height: 2.6em;
  border-radius: 0.6em;
  background: linear-gradient(160deg, #3a4556, #121821);
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.14);
  font-size: 0.7em;
  font-weight: 600;
  color: #e9eef5;
}

.pc-h1 {
  margin-top: 1em;
  font-size: 2.2em;
  font-weight: 700;
  letter-spacing: -0.02em;
}

.pc-p {
  margin-top: 0.6em;
  font-size: 0.95em;
  color: rgb(225 232 242 / 0.66);
}

.pc-steps {
  display: grid;
  gap: 0.75em;
  margin-top: 1.4em;
  font-size: 0.95em;
}

.pc-steps li {
  display: flex;
  align-items: center;
  gap: 0.75em;
}

.pc-steps span {
  display: grid;
  flex: none;
  place-items: center;
  width: 1.7em;
  height: 1.7em;
  border-radius: 50%;
  background: rgb(255 255 255 / 0.06);
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.12);
  font-size: 0.85em;
  font-weight: 600;
}

.pc-status {
  display: inline-flex;
  align-items: center;
  gap: 0.6em;
  margin-top: 1.6em;
  padding: 0.7em 1em;
  border-radius: 2em;
  background: rgb(255 255 255 / 0.06);
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.12);
  font-size: 0.9em;
}

.pc-dot {
  width: 0.55em;
  height: 0.55em;
  border-radius: 50%;
  background: #7ee0a1;
}

.pc-card {
  padding: 1.3em;
  border-radius: 1.6em;
  background: rgb(255 255 255 / 0.06);
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.12);
}

.pc-qr {
  overflow: hidden;
  border-radius: 1em;
}

.pc-qr svg {
  display: block;
  width: 100%;
  height: auto;
}

.pc-card dl {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.35em 1em;
  margin: 1.1em 0.25em 0;
  font-size: 0.9em;
}

.pc-card dt {
  color: rgb(225 232 242 / 0.66);
}

.pc-card dd {
  margin: 0;
  font-weight: 600;
  text-align: right;
  font-variant-numeric: tabular-nums;
}

.pc-card .pin {
  letter-spacing: 0.15em;
}
</style>
