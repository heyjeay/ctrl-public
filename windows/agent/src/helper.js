// Owns the CtrlHelper.exe child process and speaks its stdin/stdout protocol
// (see the header of native/CtrlHelper.cs).

import { spawn } from 'node:child_process';

import { log } from './log.js';

const TYPE_RESPONSE = 0x52; // 'R'
const TYPE_FRAME = 0x46; // 'F'
const HEADER = 9;
const FRAME_HEADER = 32;
const MAX_MESSAGE = 64 * 1024 * 1024;

export class Helper {
  #exe;
  #args;
  #proc = null;
  #nextId = 1;
  #pending = new Map();
  #chunks = [];
  #buffered = 0;
  #stopping = false;
  #restartTimer = null;
  #restarts = 0;

  constructor(exe, { debug = false, dryRun = false } = {}) {
    this.#exe = exe;
    this.#args = [...(debug ? ['--debug'] : []), ...(dryRun ? ['--dry-run'] : [])];
  }

  get running() {
    return this.#proc !== null;
  }

  start() {
    this.#stopping = false;
    const proc = spawn(this.#exe, this.#args, { stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
    this.#proc = proc;

    proc.stdout.on('data', (chunk) => this.#onData(chunk));
    proc.stderr.setEncoding('utf8');
    proc.stderr.on('data', (text) => {
      for (const line of text.split(/\r?\n/)) if (line) log.debug(line);
    });
    // EPIPE when the helper dies mid-write; the 'exit' handler takes care of recovery.
    proc.stdin.on('error', (err) => log.debug('helper stdin:', err.message));
    proc.on('error', (err) => log.error('helper process error:', err.message));
    proc.on('exit', (code, signal) => this.#onExit(proc, code ?? signal));
  }

  stop() {
    this.#stopping = true;
    clearTimeout(this.#restartTimer);
    this.#restartTimer = null;
    const proc = this.#proc;
    if (!proc) return;
    // Closing stdin makes the helper exit on its own; kill it if it does not.
    proc.stdin.end();
    const killTimer = setTimeout(() => proc.kill(), 1500);
    killTimer.unref();
    proc.once('exit', () => clearTimeout(killTimer));
  }

  /** Sends a command and resolves with its result (or a decoded frame for `capture`). */
  request(cmd, args = [], timeoutMs = 5000) {
    return new Promise((resolve, reject) => {
      if (!this.#proc) {
        reject(new Error('helper is not running'));
        return;
      }
      const id = this.#nextId;
      this.#nextId = this.#nextId >= 0x7fffffff ? 1 : this.#nextId + 1;
      const timer = setTimeout(() => {
        this.#pending.delete(id);
        reject(new Error(`helper timed out on ${cmd}`));
      }, timeoutMs);
      this.#pending.set(id, { resolve, reject, timer });
      this.#write(id, cmd, args);
    });
  }

  /** Fire-and-forget (high-frequency input such as mouse movement). */
  send(cmd, args = []) {
    if (this.#proc) this.#write(0, cmd, args);
  }

  #write(id, cmd, args) {
    const encoded = args.map((a) => encodeURIComponent(String(a)));
    this.#proc.stdin.write(`${id} ${cmd}${encoded.length ? ' ' + encoded.join(' ') : ''}\n`);
  }

  #onExit(proc, reason) {
    if (this.#proc !== proc) return;
    this.#proc = null;
    this.#chunks = [];
    this.#buffered = 0;
    for (const pending of this.#pending.values()) {
      clearTimeout(pending.timer);
      pending.reject(new Error('helper exited'));
    }
    this.#pending.clear();
    if (this.#stopping) return;

    const delay = Math.min(10_000, 500 * 2 ** this.#restarts);
    this.#restarts += 1;
    log.warn(`Windows helper exited (${reason}); restarting in ${delay} ms`);
    this.#restartTimer = setTimeout(() => {
      this.#restartTimer = null;
      this.start();
    }, delay);
  }

  #onData(chunk) {
    this.#chunks.push(chunk);
    this.#buffered += chunk.length;

    while (this.#buffered >= HEADER) {
      const head = this.#peek(HEADER);
      const length = head.readInt32LE(5);
      if (length < 0 || length > MAX_MESSAGE) {
        log.error('helper protocol error; restarting helper');
        this.#proc?.kill();
        return;
      }
      if (this.#buffered < HEADER + length) return;
      const message = this.#take(HEADER + length);
      this.#dispatch(message[0], message.readInt32LE(1), message.subarray(HEADER));
    }
  }

  #peek(n) {
    if (this.#chunks[0].length >= n) return this.#chunks[0];
    return Buffer.concat(this.#chunks, Math.min(this.#buffered, Math.max(n, 64)));
  }

  #take(n) {
    let out;
    const first = this.#chunks[0];
    if (first.length >= n) {
      out = first.subarray(0, n);
      if (first.length === n) this.#chunks.shift();
      else this.#chunks[0] = first.subarray(n);
    } else {
      const all = Buffer.concat(this.#chunks, this.#buffered);
      out = all.subarray(0, n);
      this.#chunks = all.length > n ? [all.subarray(n)] : [];
    }
    this.#buffered -= n;
    return out;
  }

  #dispatch(type, id, payload) {
    const pending = this.#pending.get(id);
    if (!pending) return; // late reply after a timeout
    this.#pending.delete(id);
    clearTimeout(pending.timer);
    this.#restarts = 0; // the helper is healthy again

    if (type === TYPE_FRAME) {
      pending.resolve({
        frame: {
          width: payload.readInt32LE(0),
          height: payload.readInt32LE(4),
          regionX: payload.readInt32LE(8),
          regionY: payload.readInt32LE(12),
          regionWidth: payload.readInt32LE(16),
          regionHeight: payload.readInt32LE(20),
          monitorWidth: payload.readInt32LE(24),
          monitorHeight: payload.readInt32LE(28),
          jpeg: payload.subarray(FRAME_HEADER),
        },
      });
      return;
    }

    if (type !== TYPE_RESPONSE) {
      pending.reject(new Error(`unexpected helper message type ${type}`));
      return;
    }
    let message;
    try {
      message = JSON.parse(payload.toString('utf8'));
    } catch {
      pending.reject(new Error('helper sent invalid JSON'));
      return;
    }
    if (message.ok) pending.resolve(message.data);
    else pending.reject(new Error(message.error ?? 'helper error'));
  }
}
