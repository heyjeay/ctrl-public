import { randomBytes } from 'node:crypto';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const AGENT_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const CONFIG_PATH = path.join(AGENT_ROOT, 'config.json');

const DEFAULTS = {
  name: os.hostname(),
  host: '0.0.0.0',
  port: 47800,
  debug: false,
  dryRun: false,
};

const newToken = () => randomBytes(32).toString('base64url');

/**
 * Loads agent/config.json, creating it (with a fresh pairing token) on first run.
 * Command-line flags and CTRL_* environment variables override the file for this run only.
 */
export function loadConfig(flags = {}) {
  let file = {};
  let dirty = false;

  if (existsSync(CONFIG_PATH)) {
    try {
      file = JSON.parse(readFileSync(CONFIG_PATH, 'utf8'));
    } catch (err) {
      throw new Error(`config.json is not valid JSON (${err.message}). Fix it or delete it to start over.`);
    }
  } else {
    dirty = true;
  }

  if (typeof file.token !== 'string' || file.token.length < 32 || flags['reset-token']) {
    file.token = newToken();
    dirty = true;
  }

  const persisted = { ...DEFAULTS, ...file };
  if (dirty) {
    writeFileSync(CONFIG_PATH, JSON.stringify(persisted, null, 2) + '\n', { mode: 0o600 });
  }

  const env = process.env;
  const config = { ...persisted };
  if (flags.host ?? env.CTRL_HOST) config.host = flags.host ?? env.CTRL_HOST;
  if (flags.port ?? env.CTRL_PORT) config.port = Number(flags.port ?? env.CTRL_PORT);
  if (flags.debug || env.CTRL_DEBUG === '1') config.debug = true;
  if (flags['dry-run'] || env.CTRL_DRY_RUN === '1') config.dryRun = true;

  if (!Number.isInteger(config.port) || config.port < 1 || config.port > 65535) {
    throw new Error(`invalid port: ${config.port}`);
  }
  return config;
}
