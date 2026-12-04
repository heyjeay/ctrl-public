<script setup>
import DitherWordmark from '@/components/DitherWordmark.vue';
import UiIcon from '@/components/UiIcon.vue';
import { useLatestRelease } from '@/composables/useLatestRelease';
import { site } from '@/config/site';

const { release } = useLatestRelease();
const { credit } = site;

const columns = [
  {
    label: 'Product',
    links: [
      { label: 'Features', to: { path: '/', hash: '#trackpad' } },
      { label: 'Download', href: site.downloadUrl },
      { label: 'Setup', to: '/setup' },
    ],
  },
  {
    label: 'Help',
    links: [
      { label: 'Support', to: '/support' },
      { label: 'Privacy', to: '/privacy' },
      { label: 'Report a problem', href: site.issuesUrl },
    ],
  },
  {
    label: 'More',
    links: [
      { label: 'GitHub', href: site.repoUrl },
      { label: 'Releases', href: site.releasesUrl },
      ...(credit.discordUrl ? [{ label: 'Discord', href: credit.discordUrl }] : []),
    ],
  },
];
</script>

<template>
  <footer class="footer">
    <div class="wrap grid gap-12 md:grid-cols-[1.2fr_2fr]">
      <div>
        <p class="font-display text-[26px] font-extrabold tracking-[-0.01em]">CTRL</p>
        <p class="mt-3 max-w-xs text-[17px] font-semibold leading-snug tracking-[-0.01em]">
          Control your Windows PC from your phone.
        </p>
        <p class="fine mt-3 text-ink-3">Free for Windows 10 and 11. No account.</p>
        <p class="mt-6 flex flex-wrap items-center gap-x-2 gap-y-1 text-[14px] text-ink-2">
          <span>Made with love by <span class="text-ink">{{ credit.name }}</span></span>
          <template v-if="credit.discordUrl">
            <span aria-hidden="true">·</span>
            <a :href="credit.discordUrl" class="inline-flex items-center gap-1.5 hover:text-ink" rel="noopener">
              <UiIcon name="discord" :size="15" />
              Discord
            </a>
          </template>
        </p>
      </div>
      <nav aria-label="Footer" class="grid grid-cols-2 gap-8 sm:grid-cols-3">
        <div v-for="column in columns" :key="column.label">
          <p class="label">{{ column.label }}</p>
          <ul class="mt-4 space-y-2.5 text-[14px]">
            <li v-for="link in column.links" :key="link.label">
              <RouterLink v-if="link.to" :to="link.to" class="text-ink-2 hover:text-ink">{{ link.label }}</RouterLink>
              <a v-else :href="link.href" class="text-ink-2 hover:text-ink">{{ link.label }}</a>
            </li>
          </ul>
        </div>
      </nav>
    </div>

    <div class="wrap mt-14 flex flex-col gap-2 text-[12.5px] text-ink-3 sm:flex-row sm:items-center sm:justify-between">
      <p class="fine">Version {{ release.version }}</p>
      <p>
        Windows is a trademark of Microsoft, iPhone and iPad of Apple, and Android of Google. CTRL isn’t affiliated with
        any of them.
      </p>
    </div>

    <div class="wrap mt-10">
      <DitherWordmark />
    </div>
  </footer>
</template>

<style scoped>
.footer {
  margin-top: clamp(6rem, 12vw, 10rem);
  padding-top: 4rem;
  border-top: 1px solid var(--color-hair);
  overflow: hidden;
}
</style>
