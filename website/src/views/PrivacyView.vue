<script setup>
import PageHero from '@/components/PageHero.vue';
import { site } from '@/config/site';
</script>

<template>
  <div>
    <PageHero
      title="Privacy policy."
      lead="CTRL doesn’t collect, sell or share your data. There are no accounts, analytics, ads or trackers, and there’s no CTRL server for your data to go to."
    >
      <p class="fine mt-5 text-white/80">Last updated December 5, 2026</p>
    </PageHero>

    <div class="wrap max-w-[800px]">
      <div class="prose-ctrl">
        <h2 class="!mt-0">How CTRL works</h2>
        <p>
          CTRL has two parts: the phone app (for iPhone and iPad today) and CTRL for Windows, which runs on your PC. The
          app connects directly to your PC over your local network. Your commands (pointer movements, typing, media,
          volume and power actions) go from the app to the PC, and when you use the Screen tab, pictures of your screen
          go from the PC to the app. None of it passes through anyone else’s servers.
        </p>

        <h2>The phone app</h2>
        <ul>
          <li>
            <strong>Pairing details.</strong> The name, address and port of the PCs you pair, and the key that proves
            your device is paired, are stored on your device in its secure storage (the Keychain on iPhone and iPad).
          </li>
          <li>
            <strong>Settings.</strong> Your preferences, such as pointer speed and scrolling direction, are stored on
            your device.
          </li>
          <li>
            <strong>Camera.</strong> Used only to scan the pairing QR code shown on your PC. Nothing is recorded or
            saved.
          </li>
          <li>
            <strong>Photos.</strong> If you choose a photo as the app’s wallpaper, the app reads only that photo, and it
            stays on your device.
          </li>
          <li><strong>Local network.</strong> Used only to reach the PCs you’ve paired.</li>
        </ul>

        <h2>CTRL for Windows</h2>
        <p>
          CTRL for Windows keeps its settings and the pairing key in its own folder on your PC. It writes a log of its
          activity, such as when a phone connects, to that same folder, and nowhere else. It doesn’t connect to the
          internet, and it only accepts connections from devices that hold the pairing key, or that enter the PIN shown
          on the PC.
        </p>

        <h2>This website</h2>
        <p>
          This site is hosted on GitHub Pages, and the download comes from GitHub. To show the latest version, the site
          asks GitHub’s public API about it from your browser. GitHub may log these requests as described in the
          <a href="https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement">GitHub
            Privacy Statement</a>. The site’s fonts are served from the site itself, and it sets no cookies and uses no
          analytics.
        </p>

        <h2>Children</h2>
        <p>CTRL doesn’t collect personal information from anyone, including children.</p>

        <h2>Changes</h2>
        <p>If this policy changes, the new version will be published on this page with a new date.</p>

        <h2>Contact</h2>
        <p>Questions about privacy? <a :href="site.issuesUrl">Open an issue on GitHub</a>.</p>
      </div>
    </div>
  </div>
</template>
