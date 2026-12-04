<script setup>
import PageIntro from '@/components/PageIntro.vue';
import UiIcon from '@/components/UiIcon.vue';
import { site } from '@/config/site';

const pairingPage = `http://localhost:${site.agentPort}/pair`;
</script>

<template>
  <div class="container-site max-w-3xl">
    <PageIntro title="Support" lead="Answers to the questions that come up most. Still stuck? Ask on GitHub." />

    <div class="mt-12 space-y-3">
      <details class="faq glass rounded-3xl" open>
        <summary>My iPhone can't find or connect to my PC</summary>
        <div class="prose-ctrl">
          <ul>
            <li>Make sure CTRL is running on the PC: its icon is in the notification area next to the clock.</li>
            <li>
              Put the iPhone and the PC on the same network. Guest Wi-Fi often keeps devices apart, and some VPNs do too.
            </li>
            <li>
              Set the PC's network to private: <strong>Settings › Network &amp; internet</strong>, choose the connection,
              then <strong>Private network</strong>.
            </li>
            <li>
              Allow CTRL through the firewall: open <strong>Windows Security › Firewall &amp; network protection › Allow
              an app through firewall</strong>, choose <strong>Change settings</strong> and tick
              <strong>Private</strong> next to <strong>Node.js JavaScript Runtime</strong>.
            </li>
            <li>Still nothing? Pair again from the pairing page: the PC's address may have changed.</li>
          </ul>
        </div>
      </details>

      <details class="faq glass rounded-3xl">
        <summary>Where do I find the QR code again?</summary>
        <div class="prose-ctrl">
          <p>
            Click the CTRL icon in the notification area (it may be behind the <strong>^</strong> arrow), or right-click
            it and choose <strong>Pair a phone…</strong>. You can also open <code>{{ pairingPage }}</code> in a browser on
            the PC.
          </p>
        </div>
      </details>

      <details class="faq glass rounded-3xl">
        <summary>Windows says “Windows protected your PC”</summary>
        <div class="prose-ctrl">
          <p>
            SmartScreen shows this for new apps that aren't code-signed yet. Choose <strong>More info</strong>, then
            <strong>Run anyway</strong>. If you want to be sure the file is the one published here, compare its SHA-256
            with the one on the <a :href="site.releasesUrl">release page</a> (see
            <RouterLink to="/setup">Setup</RouterLink>).
          </p>
        </div>
      </details>

      <details class="faq glass rounded-3xl">
        <summary>How do I stop CTRL from starting with Windows?</summary>
        <div class="prose-ctrl">
          <p>
            Right-click the CTRL icon and untick <strong>Start when I sign in</strong>. CTRL then only runs when you start
            it from the Start menu.
          </p>
        </div>
      </details>

      <details class="faq glass rounded-3xl">
        <summary>How do I unpair every phone?</summary>
        <div class="prose-ctrl">
          <p>
            Right-click the CTRL icon and choose <strong>Quit CTRL</strong>. Delete
            <code>%LOCALAPPDATA%\Programs\CTRL\agent\config.json</code>, then start CTRL again from the Start menu. It
            creates a new pairing code, and phones that were paired before have to scan it again.
          </p>
        </div>
      </details>

      <details class="faq glass rounded-3xl">
        <summary>What can a paired phone do, and is it safe?</summary>
        <div class="prose-ctrl">
          <p>
            A paired phone can do what you could do at the keyboard: move the mouse, type, see the screen, change the
            volume, lock, sleep or shut down the PC. So keep the QR code to yourself, the way you would a password.
          </p>
          <p>
            Only phones that scanned the code (or typed its PIN) can connect, and they prove it on every connection
            without sending the code itself. Wrong PINs lock pairing for a minute. CTRL only listens on your local
            network; it never opens a connection to the internet.
          </p>
        </div>
      </details>

      <details class="faq glass rounded-3xl">
        <summary>How do I uninstall CTRL?</summary>
        <div class="prose-ctrl">
          <p>
            Open <strong>Settings › Apps › Installed apps</strong>, find <strong>CTRL</strong> and choose
            <strong>Uninstall</strong>. On the iPhone, delete the app as usual.
          </p>
        </div>
      </details>
    </div>

    <section class="glass mt-12 rounded-3xl p-6 sm:p-7" aria-labelledby="contact-title">
      <h2 id="contact-title" class="text-xl font-semibold">Still stuck?</h2>
      <p class="mt-3 text-fg-muted">
        Open an issue on GitHub and describe what happens. If it's about the PC, include the log: right-click the CTRL
        icon and choose <strong class="text-fg">Open log</strong>.
      </p>
      <a :href="site.issuesUrl" class="btn btn-glass glass mt-5">
        <UiIcon name="github" :size="17" />
        Open an issue
      </a>
    </section>
  </div>
</template>

<style scoped>
.faq > summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.25rem 1.5rem;
  cursor: pointer;
  list-style: none;
  font-size: 1.05rem;
  font-weight: 600;
}

.faq > summary::-webkit-details-marker {
  display: none;
}

.faq > summary::after {
  content: '';
  flex: none;
  width: 0.55rem;
  height: 0.55rem;
  margin-right: 0.25rem;
  border-right: 2px solid var(--color-fg-subtle);
  border-bottom: 2px solid var(--color-fg-subtle);
  transform: translateY(-25%) rotate(45deg);
  transition: transform 160ms ease;
}

.faq[open] > summary::after {
  transform: translateY(15%) rotate(-135deg);
}

.faq > .prose-ctrl {
  padding: 0 1.5rem 1.4rem;
}

@media (prefers-reduced-motion: reduce) {
  .faq > summary::after {
    transition: none;
  }
}
</style>
