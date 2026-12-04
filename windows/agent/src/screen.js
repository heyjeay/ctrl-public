// Streams JPEG frames of one monitor (or a zoomed-in region of it) to the phones that are watching.
//
// Pacing is ack-based: a viewer gets the next frame only after it reports the previous one was
// displayed, so a slow phone or Wi-Fi never builds up a backlog. Unchanged screens are detected in
// the helper and skipped, and polling slows down while nothing moves.

import { log } from './log.js';

export const PRESETS = {
  low: { maxWidth: 1024, quality: 45, fps: 8 },
  medium: { maxWidth: 1600, quality: 60, fps: 12 },
  high: { maxWidth: 2560, quality: 72, fps: 15 },
};

const ACK_TIMEOUT_MS = 1500; // a lost ack must not freeze the stream
const IDLE_AFTER_UNCHANGED = 8; // consecutive identical captures before slowing down
const IDLE_INTERVAL_MS = 250;
const MAX_BUFFERED_BYTES = 2 * 1024 * 1024;

const clamp01 = (v) => Math.min(1, Math.max(0, v));

function normalizeRegion(region) {
  if (!region || typeof region !== 'object') return null;
  const x = clamp01(Number(region.x));
  const y = clamp01(Number(region.y));
  const w = clamp01(Number(region.w));
  const h = clamp01(Number(region.h));
  if (![x, y, w, h].every(Number.isFinite) || w <= 0 || h <= 0) return null;
  if (w >= 0.999 && h >= 0.999) return null; // whole monitor
  return { x, y, w: Math.min(w, 1 - x), h: Math.min(h, 1 - y) };
}

export class ScreenStreamer {
  #helper;
  #viewers = new Map(); // session -> { ready, sentAt }
  #settings = { monitor: 0, preset: 'medium', region: null };
  #force = true;
  #running = false;
  #seq = 0;
  #wake = null;
  #locked = false;

  constructor(helper) {
    this.#helper = helper;
  }

  get settings() {
    return { ...this.#settings };
  }

  /** Adds (or updates) a viewer. The most recent request decides what is streamed. */
  start(session, options = {}) {
    this.#viewers.set(session, { ready: true, sentAt: 0 });
    this.update(options);
    if (!this.#running) this.#loop();
    return this.settings;
  }

  update({ monitor, preset, region } = {}) {
    if (Number.isInteger(monitor) && monitor >= 0 && monitor < 16) this.#settings.monitor = monitor;
    if (typeof preset === 'string' && PRESETS[preset]) this.#settings.preset = preset;
    if (region !== undefined) this.#settings.region = normalizeRegion(region);
    this.#force = true;
    for (const viewer of this.#viewers.values()) viewer.ready = true;
    this.#kick();
    return this.settings;
  }

  stop(session) {
    if (this.#viewers.delete(session)) this.#kick();
  }

  ack(session) {
    const viewer = this.#viewers.get(session);
    if (viewer) {
      viewer.ready = true;
      this.#kick();
    }
  }

  async #loop() {
    this.#running = true;
    let unchangedStreak = 0;
    log.debug('screen stream started');
    try {
      while (this.#viewers.size > 0) {
        const now = Date.now();
        let anyReady = false;
        for (const viewer of this.#viewers.values()) {
          if (!viewer.ready && now - viewer.sentAt > ACK_TIMEOUT_MS) viewer.ready = true;
          if (viewer.ready) anyReady = true;
        }
        if (!anyReady) {
          await this.#wait(ACK_TIMEOUT_MS / 3);
          continue;
        }

        const { monitor, preset, region } = this.#settings;
        const { maxWidth, quality, fps } = PRESETS[preset];
        const force = this.#force;
        this.#force = false;
        const started = Date.now();
        const args = [monitor, maxWidth, quality, force ? 1 : 0];
        if (region) args.push(region.x.toFixed(5), region.y.toFixed(5), region.w.toFixed(5), region.h.toFixed(5));

        let result;
        try {
          result = await this.#helper.request('capture', args, 5000);
        } catch (err) {
          this.#force = true;
          if (err.message === 'superseded') continue;
          if (err.message === 'locked') {
            this.#setLocked(true);
          } else {
            log.debug('capture failed:', err.message);
          }
          await this.#wait(1000);
          continue;
        }
        this.#setLocked(false);

        if (result.unchanged) {
          unchangedStreak += 1;
        } else {
          unchangedStreak = 0;
          this.#broadcastFrame(result.frame, monitor);
        }

        const interval = unchangedStreak >= IDLE_AFTER_UNCHANGED ? IDLE_INTERVAL_MS : 1000 / fps;
        const remaining = interval - (Date.now() - started);
        if (remaining > 0) await this.#wait(remaining, { interruptible: false });
      }
    } finally {
      this.#running = false;
      this.#locked = false;
      log.debug('screen stream stopped');
    }
  }

  #broadcastFrame(frame, monitor) {
    this.#seq = (this.#seq + 1) % 1_000_000;
    // Built by hand: base64 never needs JSON escaping, and this avoids re-scanning ~200 KB per frame.
    const message =
      `{"event":"frame","data":{"seq":${this.#seq},"monitor":${monitor},` +
      `"width":${frame.width},"height":${frame.height},` +
      `"region":{"x":${frame.regionX},"y":${frame.regionY},"w":${frame.regionWidth},"h":${frame.regionHeight}},` +
      `"monitorWidth":${frame.monitorWidth},"monitorHeight":${frame.monitorHeight},` +
      `"jpeg":"${frame.jpeg.toString('base64')}"}}`;

    const now = Date.now();
    for (const [session, viewer] of this.#viewers) {
      if (!viewer.ready) continue;
      if (session.bufferedAmount > MAX_BUFFERED_BYTES) continue; // the socket is congested; skip
      session.sendRaw(message);
      viewer.ready = false;
      viewer.sentAt = now;
    }
  }

  #setLocked(locked) {
    if (locked === this.#locked) return;
    this.#locked = locked;
    for (const session of this.#viewers.keys()) session.sendEvent('screen.status', { locked });
  }

  // Sleeps for `ms`; acks and setting changes cut the wait short unless `interruptible` is false.
  #wait(ms, { interruptible = true } = {}) {
    return new Promise((resolve) => {
      let timer = null;
      const done = () => {
        clearTimeout(timer);
        if (this.#wake === done) this.#wake = null;
        resolve();
      };
      timer = setTimeout(done, ms);
      if (interruptible) this.#wake = done;
    });
  }

  #kick() {
    const wake = this.#wake;
    this.#wake = null;
    wake?.();
  }
}
