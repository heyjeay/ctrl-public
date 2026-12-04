// Tiny logger. Verbose output only appears when `debug` is on (config.json, --debug or CTRL_DEBUG=1).

let debug = false;

export function setDebug(on) {
  debug = Boolean(on);
}

const stamp = () => new Date().toTimeString().slice(0, 8);

export const log = {
  info: (...args) => console.log(`[${stamp()}]`, ...args),
  warn: (...args) => console.warn(`[${stamp()}] warn:`, ...args),
  error: (...args) => console.error(`[${stamp()}] error:`, ...args),
  debug: (...args) => {
    if (debug) console.log(`[${stamp()}] debug:`, ...args);
  },
  get debugEnabled() {
    return debug;
  },
};
