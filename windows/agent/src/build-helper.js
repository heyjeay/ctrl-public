// Compiles native/CtrlHelper.cs with the C# compiler bundled in .NET Framework 4.x
// (present on every Windows 10/11 install), so no SDK or Visual Studio is required.
// CTRL-Setup.exe ships the helper already compiled; this only runs when working from source.

import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, statSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

import { AGENT_ROOT } from './config.js';
import { log } from './log.js';

export const HELPER_SOURCE = path.join(AGENT_ROOT, 'native', 'CtrlHelper.cs');
export const HELPER_EXE = path.join(AGENT_ROOT, 'native', 'bin', 'CtrlHelper.exe');
/** The CTRL logo, shown for the helper in Task Manager. Made by ../build.ps1. */
export const HELPER_ICON = path.join(AGENT_ROOT, 'assets', 'ctrl.ico');

function findCsc() {
  const windir = process.env.WINDIR ?? 'C:\\Windows';
  const candidates = [
    path.join(windir, 'Microsoft.NET', 'Framework64', 'v4.0.30319', 'csc.exe'),
    path.join(windir, 'Microsoft.NET', 'Framework', 'v4.0.30319', 'csc.exe'),
  ];
  const found = candidates.find((p) => existsSync(p));
  if (!found) {
    throw new Error('csc.exe not found. Enable ".NET Framework 4.8" in Windows Features and try again.');
  }
  return found;
}

export function helperIsStale() {
  if (!existsSync(HELPER_EXE)) return true;
  // An installed copy has the compiled helper but no source: nothing to rebuild.
  if (!existsSync(HELPER_SOURCE)) return false;
  const built = statSync(HELPER_EXE).mtimeMs;
  if (statSync(HELPER_SOURCE).mtimeMs > built) return true;
  return existsSync(HELPER_ICON) && statSync(HELPER_ICON).mtimeMs > built;
}

export function buildHelper() {
  const csc = findCsc();
  mkdirSync(path.dirname(HELPER_EXE), { recursive: true });
  log.info('Compiling Windows helper (one-time)...');
  try {
    execFileSync(
      csc,
      [
        '/nologo',
        '/optimize+',
        '/target:exe',
        '/platform:anycpu',
        '/r:System.Drawing.dll',
        ...(existsSync(HELPER_ICON) ? [`/win32icon:${HELPER_ICON}`] : []),
        `/out:${HELPER_EXE}`,
        HELPER_SOURCE,
      ],
      { stdio: ['ignore', 'pipe', 'pipe'], windowsHide: true },
    );
  } catch (err) {
    const output = `${err.stdout ?? ''}${err.stderr ?? ''}`.trim();
    throw new Error(`helper compilation failed:\n${output || err.message}`);
  }
  log.debug('helper built at', HELPER_EXE);
  return HELPER_EXE;
}

export function ensureHelper() {
  if (helperIsStale()) buildHelper();
  return HELPER_EXE;
}

// `node src/build-helper.js [--force]`
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    if (process.argv.includes('--force') || helperIsStale()) buildHelper();
    log.info('Helper ready:', HELPER_EXE);
  } catch (err) {
    log.error(err.message);
    process.exitCode = 1;
  }
}
