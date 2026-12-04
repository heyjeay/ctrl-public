import { readonly, ref } from 'vue';

import { github } from '@/api/github';
import { debug, site } from '@/config/site';

// Shared by every component that asks, and fetched once per page load: no polling, nothing to clean up.
const release = ref({
  version: site.fallbackRelease.version,
  sizeMb: site.fallbackRelease.sizeMb,
  publishedAt: null,
  sha256: null,
});
let request = null;

async function load() {
  try {
    const { data } = await github.get(`/repos/${site.repo}/releases/latest`);
    const asset = (data.assets ?? []).find((a) => a.name === site.setupFile);
    if (!asset) return;
    release.value = {
      version: String(data.tag_name ?? '').replace(/^v/, '') || site.fallbackRelease.version,
      sizeMb: Math.max(1, Math.round(asset.size / (1024 * 1024))),
      publishedAt: data.published_at ?? null,
      // The release workflow writes the setup file's SHA-256 into the release notes.
      sha256: /\b[a-f0-9]{64}\b/.exec(data.body ?? '')?.[0] ?? null,
    };
    if (debug) console.debug('[ctrl] latest release', release.value);
  } catch (err) {
    if (debug) console.debug('[ctrl] release lookup failed; showing the fallback', err.message);
  }
}

export function useLatestRelease() {
  request ??= load();
  return { release: readonly(release) };
}
