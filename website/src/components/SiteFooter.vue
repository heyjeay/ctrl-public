<script setup>
import { site } from '@/config/site';

const logo = `${import.meta.env.BASE_URL}favicon.png`;
</script>

<template>
  <footer class="mt-28 border-t border-line">
    <div
      class="container-site flex flex-col gap-6 py-10 text-[14px] text-fg-subtle sm:flex-row sm:items-center sm:justify-between"
    >
      <p class="flex items-center gap-2.5">
        <img :src="logo" alt="" width="24" height="24" class="size-6 rounded-md" />
        <span><span class="text-fg">CTRL</span> · Control your Windows PC from your iPhone</span>
      </p>
      <nav aria-label="Footer" class="flex flex-wrap gap-x-5 gap-y-2">
        <RouterLink to="/setup" class="hover:text-fg">Setup</RouterLink>
        <RouterLink to="/support" class="hover:text-fg">Support</RouterLink>
        <RouterLink to="/privacy" class="hover:text-fg">Privacy</RouterLink>
        <a :href="site.repoUrl" class="hover:text-fg">GitHub</a>
      </nav>
    </div>
    <p class="container-site pb-10 text-[13px] text-fg-subtle">
      Windows is a trademark of Microsoft. iPhone and iPad are trademarks of Apple. CTRL is not affiliated with either.
    </p>
  </footer>
</template>
