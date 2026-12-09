// Every command the phone may send after authenticating. Inputs are validated here; the helper
// validates again on its side.

import { log } from './log.js';
import { getPins, MAX_PIN_ID, setPinned } from './pins.js';

const MODIFIERS = new Set(['ctrl', 'alt', 'shift', 'win']);
const BUTTONS = new Set(['left', 'right', 'middle']);
const BUTTON_ACTIONS = new Set(['down', 'up', 'click', 'double']);
const MEDIA_KEYS = new Set([
  'media_play_pause',
  'media_next',
  'media_prev',
  'media_stop',
  'volume_mute',
  'volume_up',
  'volume_down',
]);
const KEY_NAME = /^[a-z][a-z0-9_]{1,23}$/;
const MAX_TEXT = 2000;
/** The Start menu list is read again after this long (or when the phone pulls to refresh). */
const APPS_TTL_MS = 60_000;
const APPS_TIMEOUT_MS = 20_000;
/** Icons per apps.icons request: about 24 × 6 KB of PNG. */
const MAX_ICONS = 24;

/** The last Start menu list, and the icons fetched for its apps (bounded by the list itself). */
let apps = null; // { at, list, ids: Set<string> }
const appIcons = new Map();

async function loadApps(ctx, refresh = false) {
  if (!refresh && apps && Date.now() - apps.at < APPS_TTL_MS) return apps;
  const list = await ctx.helper.request('apps.list', [], APPS_TIMEOUT_MS);
  const ids = new Set(list.map((a) => a.id));
  for (const id of appIcons.keys()) if (!ids.has(id)) appIcons.delete(id);
  apps = { at: Date.now(), list, ids };
  return apps;
}

function appId(value, known) {
  if (typeof value !== 'string' || !known.ids.has(value)) fail('unknown app');
  return value;
}

class CommandError extends Error {}

const fail = (message) => {
  throw new CommandError(message);
};

function number(value, min, max, name) {
  const n = Number(value);
  if (!Number.isFinite(n)) fail(`${name} must be a number`);
  return Math.min(max, Math.max(min, n));
}

function keyName(value) {
  if (typeof value !== 'string') fail('key must be a string');
  // A single printable character, or a named key such as "enter" or "f5".
  if ([...value].length === 1 && value.charCodeAt(0) >= 0x20) return value;
  const lower = value.toLowerCase();
  if (!KEY_NAME.test(lower)) fail(`unknown key "${value}"`);
  return lower;
}

export const normalizeVolume = (v) => ({ level: Math.round(Number(v.level) * 100), muted: Boolean(v.muted) });

/**
 * Handlers receive (args, ctx, meta) where meta.reply tells whether the phone expects an answer.
 * Fire-and-forget input (mouse movement) skips the round trip to the helper entirely.
 */
export const commands = {
  ping: () => ({ time: Date.now() }),

  info: (_args, ctx) => ctx.getInfo(),

  // ----- volume
  'volume.get': async (_args, ctx) => normalizeVolume(await ctx.helper.request('volume.get')),

  'volume.set': async ({ level }, ctx) => {
    const v = normalizeVolume(await ctx.helper.request('volume.set', [number(level, 0, 100, 'level') / 100]));
    ctx.publishVolume(v);
    return v;
  },

  'volume.mute': async ({ muted }, ctx) => {
    const v = normalizeVolume(await ctx.helper.request('volume.mute', [muted ? 1 : 0]));
    ctx.publishVolume(v);
    return v;
  },

  'media.key': async ({ key }, ctx) => {
    if (!MEDIA_KEYS.has(key)) fail('unknown media key');
    await ctx.helper.request('key.combo', [key, '-']);
    return null;
  },

  // ----- power + display
  'power.lock': (_args, ctx, meta) => power('power.lock', ctx, meta),
  'power.sleep': (_args, ctx, meta) => power('power.sleep', ctx, meta),
  'power.shutdown': (_args, ctx, meta) => power('power.shutdown', ctx, meta),
  'power.restart': (_args, ctx, meta) => power('power.restart', ctx, meta),
  'display.off': (_args, ctx, meta) => power('display.off', ctx, meta),
  'display.wake': (_args, ctx, meta) => power('display.wake', ctx, meta),

  // ----- keyboard
  'input.text': async ({ text }, ctx) => {
    if (typeof text !== 'string' || text.length === 0) fail('text must be a non-empty string');
    if (text.length > MAX_TEXT) fail(`text is limited to ${MAX_TEXT} characters`);
    await ctx.helper.request('key.text', [text]);
    return null;
  },

  'input.key': async ({ key, mods, repeat = 1 }, ctx) => {
    const name = keyName(key);
    const modifiers = Array.isArray(mods) ? [...new Set(mods.filter((m) => MODIFIERS.has(m)))] : [];
    const count = Math.round(number(repeat, 1, 100, 'repeat'));
    await ctx.helper.request('key.combo', [name, modifiers.length ? modifiers.join(',') : '-', count]);
    return null;
  },

  // ----- mouse
  'mouse.move': ({ dx, dy }, ctx, meta) =>
    input(ctx, meta, 'mouse.move', [Math.round(number(dx, -2000, 2000, 'dx')), Math.round(number(dy, -2000, 2000, 'dy'))]),

  'mouse.moveTo': ({ monitor = 0, x, y }, ctx, meta) =>
    input(ctx, meta, 'mouse.to', [
      Math.round(number(monitor, 0, 15, 'monitor')),
      number(x, 0, 1, 'x').toFixed(5),
      number(y, 0, 1, 'y').toFixed(5),
    ]),

  'mouse.button': ({ button = 'left', action = 'click' }, ctx, meta) => {
    if (!BUTTONS.has(button)) fail('unknown button');
    if (!BUTTON_ACTIONS.has(action)) fail('unknown button action');
    return input(ctx, meta, 'mouse.button', [button, action]);
  },

  'mouse.scroll': ({ dx = 0, dy = 0 }, ctx, meta) =>
    input(ctx, meta, 'mouse.scroll', [Math.round(number(dy, -2400, 2400, 'dy')), Math.round(number(dx, -2400, 2400, 'dx'))]),

  // ----- apps (the Start menu)
  'apps.list': async ({ refresh = false } = {}, ctx) => (await loadApps(ctx, Boolean(refresh))).list,

  'apps.icons': async ({ ids } = {}, ctx) => {
    if (!Array.isArray(ids) || ids.length > MAX_ICONS) fail(`ids must be a list of up to ${MAX_ICONS} apps`);
    const known = await loadApps(ctx);
    const wanted = [...new Set(ids)].filter((id) => typeof id === 'string' && known.ids.has(id));
    const missing = wanted.filter((id) => !appIcons.has(id));
    if (missing.length) {
      const fetched = await ctx.helper.request('apps.icons', missing, APPS_TIMEOUT_MS);
      // An app without an icon is remembered as such, so it isn't asked for again.
      for (const id of missing) appIcons.set(id, fetched[id] ?? null);
    }
    const icons = {};
    for (const id of wanted) if (appIcons.get(id)) icons[id] = appIcons.get(id);
    return { icons };
  },

  'apps.launch': async ({ id } = {}, ctx, meta) => {
    const known = await loadApps(ctx);
    const app = appId(id, known);
    log.info(`${meta.session.address} -> apps.launch ${known.list.find((a) => a.id === app)?.name ?? app}${ctx.config.dryRun ? ' (dry run)' : ''}`);
    try {
      await ctx.helper.request('apps.launch', [app], APPS_TIMEOUT_MS);
    } catch (err) {
      if (err.message !== 'unknown app') throw err;
      // The helper restarted and forgot the list: read it again and retry once.
      await loadApps(ctx, true);
      await ctx.helper.request('apps.launch', [appId(app, apps)], APPS_TIMEOUT_MS);
    }
    return null;
  },

  // Pins live on the PC, so every phone and tablet shows the same ones.
  'apps.pins': () => ({ ids: getPins() }),

  'apps.pin': async ({ id, pinned } = {}, ctx) => {
    if (typeof id !== 'string' || id.length === 0 || id.length > MAX_PIN_ID) fail('unknown app');
    // Only an app on this PC can be pinned; unpinning works even after it was uninstalled.
    if (pinned) appId(id, await loadApps(ctx));
    const ids = setPinned(id, Boolean(pinned));
    if (!ids) return { ids: getPins() };
    // Every connected phone and tablet shows the change, the one that made it included.
    for (const session of ctx.sessions) session.sendEvent('apps.pins', { ids });
    return { ids };
  },

  // ----- screen
  'screen.start': ({ monitor, preset, region } = {}, ctx, meta) => ctx.screen.start(meta.session, { monitor, preset, region }),
  'screen.update': ({ monitor, preset, region } = {}, ctx) => ctx.screen.update({ monitor, preset, region }),
  'screen.stop': (_args, ctx, meta) => {
    ctx.screen.stop(meta.session);
    return null;
  },
  'screen.ack': (_args, ctx, meta) => {
    ctx.screen.ack(meta.session);
    return null;
  },
};

async function power(cmd, ctx, meta) {
  log.info(`${meta.session.address} -> ${cmd}${ctx.config.dryRun ? ' (dry run)' : ''}`);
  const result = await ctx.helper.request(cmd);
  return result ?? null;
}

async function input(ctx, meta, cmd, args) {
  if (!meta.reply) {
    ctx.helper.send(cmd, args);
    return null;
  }
  await ctx.helper.request(cmd, args);
  return null;
}

export { CommandError };
