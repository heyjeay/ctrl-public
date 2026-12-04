<script setup>
import DownloadButton from '@/components/DownloadButton.vue';

// The floating bar at the top of every page.
const links = [
  { to: { path: '/', hash: '#trackpad' }, label: 'Features', wideOnly: true, plain: true },
  { to: '/setup', label: 'Setup' },
  { to: '/support', label: 'Support' },
  { to: '/privacy', label: 'Privacy', wideOnly: true },
];
</script>

<template>
  <header class="nav-wrap">
    <div class="bar">
      <RouterLink to="/" class="brand">CTRL</RouterLink>
      <nav aria-label="Main" class="links">
        <RouterLink
          v-for="link in links"
          :key="link.label"
          :to="link.to"
          :class="{ wide: link.wideOnly }"
          :exact-active-class="link.plain ? '' : 'current'"
          active-class=""
        >
          {{ link.label }}
        </RouterLink>
      </nav>
      <DownloadButton tone="white" size="sm" label="Download" class="ml-1.5" />
    </div>
  </header>
</template>

<style scoped>
.nav-wrap {
  position: fixed;
  top: 12px;
  right: 0;
  left: 0;
  z-index: 50;
  display: flex;
  justify-content: center;
  padding-inline: 12px;
  pointer-events: none;
}

.bar {
  display: flex;
  align-items: center;
  gap: 4px;
  width: 100%;
  max-width: 860px;
  height: 52px;
  padding: 0 8px 0 18px;
  border-radius: 26px;
  background: rgb(18 18 20 / 0.82);
  box-shadow:
    0 0 0 0.5px rgb(237 237 239 / 0.09),
    0 8px 24px -8px rgb(0 0 0 / 0.6);
  -webkit-backdrop-filter: blur(16px) saturate(150%);
  backdrop-filter: blur(16px) saturate(150%);
  pointer-events: auto;
}

.brand {
  margin-right: auto;
  font-family: var(--font-display);
  font-size: 20px;
  font-weight: 800;
  letter-spacing: -0.01em;
}

.links {
  display: flex;
  gap: 2px;
}

.links a {
  display: inline-flex;
  align-items: center;
  height: 32px;
  padding: 0 11px;
  border-radius: 999px;
  font-size: 14px;
  font-weight: 500;
  color: var(--color-ink-2);
  transition: color 150ms ease;
}

.links a:hover,
.links a.current {
  color: var(--color-ink);
}

.links a.current {
  background: rgb(255 255 255 / 0.08);
}

.links a.wide {
  display: none;
}

@media (min-width: 720px) {
  .links a.wide {
    display: inline-flex;
  }
}
</style>
