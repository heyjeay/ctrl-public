#!/usr/bin/env node
// CTRL agent entry point: `npm start` (see README for flags).

import { readFileSync } from 'node:fs';
import path from 'node:path';
import { parseArgs } from 'node:util';

import { ensureHelper } from './build-helper.js';
import { AGENT_ROOT, CONFIG_PATH, loadConfig } from './config.js';
import { Helper } from './helper.js';
import { log, setDebug } from './log.js';
import { Pairing } from './pairing.js';
import { startServer } from './server.js';

const { values: flags } = parseArgs({
  options: {
    debug: { type: 'boolean' },
    'dry-run': { type: 'boolean' },
    host: { type: 'string' },
    port: { type: 'string' },
    'reset-token': { type: 'boolean' },
  },
  strict: true,
});

async function main() {
  if (process.platform !== 'win32') {
    log.error('The CTRL agent only runs on Windows.');
    process.exit(1);
  }

  const { version } = JSON.parse(readFileSync(path.join(AGENT_ROOT, 'package.json'), 'utf8'));
  const config = loadConfig(flags);
  setDebug(config.debug);
  if (flags['reset-token']) log.info('Pairing token reset: phones paired before must pair again.');

  const helper = new Helper(ensureHelper(), { debug: config.debug, dryRun: config.dryRun });
  helper.start();
  const pairing = new Pairing(config);

  let server;
  try {
    server = await startServer({ config, helper, pairing, version });
  } catch (err) {
    helper.stop();
    if (err.code === 'EADDRINUSE') {
      log.error(`Port ${config.port} is already in use. Is another CTRL agent running? (change "port" in ${CONFIG_PATH})`);
    } else {
      log.error(err.message);
    }
    process.exit(1);
  }

  log.info(`CTRL agent ${version} on "${config.name}" listening on ${config.host}:${config.port}`);
  if (config.dryRun) log.warn('DRY RUN: commands are logged, nothing is typed, clicked or powered off.');
  log.debug(`config: ${CONFIG_PATH}`);
  await pairing.print();

  let stopping = false;
  const shutdown = async () => {
    if (stopping) return;
    stopping = true;
    log.info('Stopping...');
    await server.close();
    helper.stop();
    setTimeout(() => process.exit(0), 300).unref();
  };
  process.on('SIGINT', shutdown);
  process.on('SIGTERM', shutdown);
}

main().catch((err) => {
  log.error(err.message);
  process.exit(1);
});
