// Pinned apps, kept on the PC so every phone and tablet paired with it shows the same ones.
// Stored in agent/pins.json next to config.json; the installer keeps both across updates.

import { readFileSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import path from 'node:path';

import { AGENT_ROOT } from './config.js';
import { log } from './log.js';

const PINS_PATH = path.join(AGENT_ROOT, 'pins.json');
/** The oldest pin is dropped past this many (the app uses the same limit). */
export const MAX_PINS = 48;
/** Start menu ids are paths or AppUserModelIDs: well under this. */
export const MAX_PIN_ID = 1024;

/** The pins, oldest first, once read from disk. */
let pins = null;

const isPinId = (id) => typeof id === 'string' && id.length > 0 && id.length <= MAX_PIN_ID;

function read() {
  if (pins) return pins;
  try {
    const saved = JSON.parse(readFileSync(PINS_PATH, 'utf8'));
    const ids = Array.isArray(saved?.ids) ? saved.ids.filter(isPinId) : [];
    pins = [...new Set(ids)].slice(-MAX_PINS);
  } catch (err) {
    if (err.code !== 'ENOENT') log.warn('pins.json is unreadable; starting with no pinned apps:', err.message);
    pins = [];
  }
  return pins;
}

/** Writes the whole list to a temporary file first, so a crash never leaves half a file. */
function write(ids) {
  const text = JSON.stringify({ ids }, null, 2) + '\n';
  const temp = `${PINS_PATH}.tmp`;
  try {
    writeFileSync(temp, text);
    renameSync(temp, PINS_PATH);
  } catch (err) {
    // Windows refuses the rename while something (a virus scan) has pins.json open: write in place.
    log.debug('pins.json rename failed, writing in place:', err.message);
    writeFileSync(PINS_PATH, text);
    rmSync(temp, { force: true });
  }
}

/** The pinned app ids, in the order they were pinned. */
export function getPins() {
  return [...read()];
}

/** Pins or unpins an app. Returns the new list, or null when it was already that way. */
export function setPinned(id, pinned) {
  if (!isPinId(id)) throw new Error('unknown app');
  const current = read();
  if (current.includes(id) === pinned) return null;
  const next = pinned ? [...current, id].slice(-MAX_PINS) : current.filter((p) => p !== id);
  write(next);
  pins = next;
  return [...next];
}
