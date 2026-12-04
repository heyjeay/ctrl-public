<script setup>
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

// A wordmark rather than the app icon: the icon has "CTRL" written inside it, which blurs at this size.
const links = [
  { to: '/setup', label: 'Setup' },
  { to: '/support', label: 'Support' },
  { to: '/privacy', label: 'Privacy', wideOnly: true },
];
</script>

<template>
  <header class="sticky top-0 z-40 border-b border-line bg-ink/70 backdrop-blur-xl">
    <div class="container-site flex h-16 items-center justify-between gap-4">
      <RouterLink to="/" class="font-display text-[23px] leading-none font-extrabold tracking-[-0.01em]">CTRL</RouterLink>
      <nav aria-label="Main" class="flex items-center gap-1 text-[14px]">
        <RouterLink
          v-for="link in links"
          :key="link.to"
          :to="link.to"
          class="rounded-full px-3 py-1.5 text-fg-muted transition-colors hover:text-fg aria-[current=page]:bg-white/8 aria-[current=page]:text-fg"
          :class="{ 'hidden sm:block': link.wideOnly }"
        >
          {{ link.label }}
        </RouterLink>
        <a
          :href="site.repoUrl"
          class="ml-1 rounded-full p-2 text-fg-muted transition-colors hover:text-fg"
          aria-label="CTRL on GitHub"
        >
          <UiIcon name="github" :size="18" />
        </a>
      </nav>
    </div>
  </header>
</template>
