<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

const { credit } = site;
</script>

<template>
  <footer class="mt-28 border-t border-line">
    <div
      class="container-site flex flex-col gap-6 py-10 text-[14px] text-fg-subtle sm:flex-row sm:items-center sm:justify-between"
    >
      <p class="flex items-baseline gap-3">
        <span class="font-display text-[19px] font-extrabold tracking-[-0.01em] text-fg">CTRL</span>
        <span>Control your Windows PC from your phone</span>
      </p>
      <nav aria-label="Footer" class="flex flex-wrap gap-x-5 gap-y-2">
        <RouterLink to="/setup" class="hover:text-fg">Setup</RouterLink>
        <RouterLink to="/support" class="hover:text-fg">Support</RouterLink>
        <RouterLink to="/privacy" class="hover:text-fg">Privacy</RouterLink>
        <a :href="site.repoUrl" class="hover:text-fg">GitHub</a>
      </nav>
    </div>
    <div
      class="container-site flex flex-col gap-3 pb-10 text-[13px] text-fg-subtle sm:flex-row sm:items-center sm:justify-between"
    >
      <p class="flex flex-wrap items-center gap-x-2 gap-y-1">
        <span>Made with love by <span class="text-fg">{{ credit.name }}</span></span>
        <template v-if="credit.discordUrl">
          <span aria-hidden="true">·</span>
          <a :href="credit.discordUrl" class="inline-flex items-center gap-1.5 hover:text-fg" rel="noopener">
            <UiIcon name="discord" :size="15" />
            Discord
          </a>
        </template>
      </p>
      <p>
        Windows is a trademark of Microsoft, iPhone and iPad of Apple, and Android of Google. CTRL isn't affiliated with
        any of them.
      </p>
    </div>
  </footer>
</template>
