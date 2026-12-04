<script setup>
import FaqItem from '@/components/FaqItem.vue';
import PageHero from '@/components/PageHero.vue';
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

const pairingPage = `http://localhost:${site.agentPort}/pair`;
</script>

<template>
  <div>
    <PageHero title="Support." lead="Answers to the questions that come up most. Still stuck? Ask on GitHub." />

    <div class="wrap max-w-[900px]">
      <div class="prose-links">
        <FaqItem q="My phone can’t find or connect to my PC" open>
          <ul class="list-disc space-y-2 pl-5">
            <li>Make sure CTRL is running on the PC: its icon is in the notification area next to the clock.</li>
            <li>
              Put the phone and the PC on the same network. Guest Wi-Fi often keeps devices apart, and some VPNs do
              too.
            </li>
            <li>
              Set the PC’s network to private: <strong>Settings › Network &amp; internet</strong>, choose the
              connection, then <strong>Private network</strong>.
            </li>
            <li>
              Allow CTRL through the firewall: open <strong>Windows Security › Firewall &amp; network protection ›
              Allow an app through firewall</strong>, choose <strong>Change settings</strong> and tick
              <strong>Private</strong> next to <strong>Node.js JavaScript Runtime</strong>.
            </li>
            <li>Still nothing? Pair again from the pairing page: the PC’s address may have changed.</li>
          </ul>
        </FaqItem>

        <FaqItem q="Where do I find the QR code again?">
          Click the CTRL icon in the notification area (it may be behind the <strong>^</strong> arrow), or right-click
          it and choose <strong>Pair a phone…</strong>. You can also open <code>{{ pairingPage }}</code> in a browser on
          the PC.
        </FaqItem>

        <FaqItem q="Windows says “Windows protected your PC”">
          SmartScreen shows this for new apps that aren’t code-signed yet. Choose <strong>More info</strong>, then
          <strong>Run anyway</strong>. To be sure the file is the one published here, compare its SHA-256 with the one on
          the <a :href="site.releasesUrl">release page</a> (see <RouterLink to="/setup">Setup</RouterLink>).
        </FaqItem>

        <FaqItem q="How do I stop CTRL from starting with Windows?">
          Right-click the CTRL icon and untick <strong>Start when I sign in</strong>. CTRL then only runs when you start
          it from the Start menu.
        </FaqItem>

        <FaqItem q="How do I unpair every phone?">
          Right-click the CTRL icon and choose <strong>Quit CTRL</strong>. Delete
          <code>%LOCALAPPDATA%\Programs\CTRL\agent\config.json</code>, then start CTRL again from the Start menu. It
          creates a new pairing code, and phones that were paired before have to scan it again.
        </FaqItem>

        <FaqItem q="What can a paired phone do, and is it safe?">
          <p>
            A paired phone can do what you could do at the keyboard: move the mouse, type, see the screen, change the
            volume, lock, sleep or shut down the PC. So keep the QR code to yourself, the way you would a password.
          </p>
          <p class="mt-3">
            Only phones that scanned the code (or typed its PIN) can connect, and they prove it on every connection
            without sending the code itself. Wrong PINs lock pairing for a minute. CTRL only listens on your local
            network; it never opens a connection to the internet.
          </p>
        </FaqItem>

        <FaqItem q="How do I uninstall CTRL?">
          Open <strong>Settings › Apps › Installed apps</strong>, find <strong>CTRL</strong> and choose
          <strong>Uninstall</strong>. On your phone, delete the app as usual.
        </FaqItem>
      </div>

      <section v-rise class="card mt-14 p-7 sm:p-9" aria-labelledby="contact-title">
        <h2 id="contact-title" class="font-display text-[1.6rem] font-[640] tracking-[-0.02em]">Still stuck?</h2>
        <p class="copy mt-3 max-w-xl">
          Open an issue on GitHub and describe what happens. If it’s about the PC, include the log: right-click the CTRL
          icon and choose <strong class="text-ink">Open log</strong>.
        </p>
        <div class="mt-6 flex flex-wrap gap-3">
          <a :href="site.issuesUrl" class="btn btn-white">
            <UiIcon name="github" :size="17" />
            Open an issue
          </a>
          <a v-if="site.credit.discordUrl" :href="site.credit.discordUrl" class="btn btn-outline" rel="noopener">
            <UiIcon name="discord" :size="17" />
            Ask on Discord
          </a>
        </div>
      </section>
    </div>
  </div>
</template>

<style scoped>
.prose-links :deep(strong) {
  color: var(--color-ink);
  font-weight: 600;
}

.prose-links :deep(a) {
  color: var(--color-ink);
  text-decoration: underline;
  text-decoration-color: rgb(237 237 239 / 0.3);
  text-underline-offset: 3px;
}

.prose-links :deep(code) {
  padding: 0.1rem 0.35rem;
  border-radius: 0.35rem;
  background: var(--color-surface-2);
  font-family: var(--font-mono);
  font-size: 0.86em;
  color: var(--color-ink);
}
</style>
