<script setup>
import DownloadButton from '@/components/DownloadButton.vue';
import PageHero from '@/components/PageHero.vue';
import PhoneAppButtons from '@/components/PhoneAppButtons.vue';
import ReleaseMeta from '@/components/ReleaseMeta.vue';
import { useLatestRelease } from '@/composables/useLatestRelease';
import { site } from '@/config/site';

const { release } = useLatestRelease();
const pairingPage = `http://localhost:${site.agentPort}/pair`;
const trayMenu = [
  { item: 'Pair a phone…', text: 'shows the pairing page again (clicking the icon does the same).' },
  { item: 'Start when I sign in', text: 'starts CTRL with Windows. Turn it off and CTRL only runs when you start it.' },
  { item: 'Open log', text: 'shows what CTRL has been doing, handy when something doesn’t work.' },
  { item: 'Quit CTRL', text: 'stops CTRL until you start it again from the Start menu.' },
];
</script>

<template>
  <div>
    <PageHero
      title="Set up CTRL."
      lead="You need a Windows 10 or 11 PC and a phone on the same network: an iPhone or iPad for now, with Android on the way. It takes about a minute."
    />

    <div class="wrap max-w-[900px]">
      <ol class="space-y-3">
        <li v-rise class="card step">
          <span class="num">01</span>
          <div>
            <h2 class="h2">Download CTRL for Windows</h2>
            <p class="copy mt-2">A small app that lets your phone control the PC. It’s free.</p>
            <div class="mt-5">
              <DownloadButton tone="blue" />
              <ReleaseMeta class="mt-3 text-ink-3" />
            </div>
          </div>
        </li>

        <li v-rise class="card step">
          <span class="num">02</span>
          <div class="prose-ctrl">
            <h2 class="h2">Run CTRL-Setup</h2>
            <p>
              Open the file you downloaded. CTRL is new and isn’t code-signed yet, so Windows may show
              <strong>Windows protected your PC</strong>. Choose <strong>More info</strong>, then
              <strong>Run anyway</strong>.
            </p>
            <p>
              Click <strong>Install</strong>. CTRL installs for your Windows account only, so it doesn’t ask for admin
              rights. Leave <strong>Start CTRL when I sign in to Windows</strong> on, so your phone can reach the PC
              whenever it’s on.
            </p>
          </div>
        </li>

        <li v-rise class="card step">
          <span class="num">03</span>
          <div class="prose-ctrl">
            <h2 class="h2">Let it on your network</h2>
            <p>
              The first time CTRL starts, Windows Firewall asks whether <strong>Node.js JavaScript Runtime</strong> may
              use the network. That’s the engine CTRL runs on. Allow it on <strong>private networks</strong>.
            </p>
            <p>
              Your home network should be set to private: open <strong>Settings › Network &amp; internet</strong>,
              choose your Wi-Fi or Ethernet connection and pick <strong>Private network</strong>.
            </p>
          </div>
        </li>

        <li v-rise class="card step">
          <span class="num">04</span>
          <div class="prose-ctrl">
            <h2 class="h2">Pair your phone</h2>
            <p>
              Your browser opens the pairing page with a QR code. Open CTRL on your phone, tap
              <strong>Scan QR Code</strong> and point the camera at the code. That’s it: your phone remembers the PC.
            </p>
            <p>No camera handy? Tap <strong>Enter Address and PIN</strong> and type in what the pairing page shows.</p>
            <div class="not-prose pt-2"><PhoneAppButtons tone="outline" /></div>
          </div>
        </li>
      </ol>

      <section class="prose-ctrl mt-16" aria-labelledby="after-title">
        <h2 id="after-title">After setup</h2>
        <p>
          CTRL lives in the notification area next to the clock (you may need to click the <strong>^</strong> arrow to
          see its icon). Right-click the icon for these options:
        </p>
        <ul>
          <li v-for="entry in trayMenu" :key="entry.item">
            <strong>{{ entry.item }}</strong> {{ entry.text }}
          </li>
        </ul>
        <p>
          The pairing page is also at <code>{{ pairingPage }}</code>, on the PC itself. It only works there, so nobody
          else on your network can see your code.
        </p>

        <h3>Updating</h3>
        <p>Download the latest CTRL-Setup and run it. Your phones stay paired.</p>

        <h3>Uninstalling</h3>
        <p>
          Open <strong>Settings › Apps › Installed apps</strong>, find <strong>CTRL</strong> and choose
          <strong>Uninstall</strong>. That removes everything CTRL added.
        </p>

        <h3>Checking the download</h3>
        <p>
          To be sure your copy is the one published here, run this in PowerShell in your Downloads folder and compare
          the result with the SHA-256 on the <a :href="site.releasesUrl">release page</a>.
        </p>
        <pre class="code-block"><code>Get-FileHash .\CTRL-Setup.exe</code></pre>
        <p v-if="release.sha256" class="fine break-all">v{{ release.version }}: {{ release.sha256 }}</p>

        <h3>Running from source</h3>
        <p>
          Developers can run the Windows part straight from the code instead. See the
          <a :href="site.repoUrl">README on GitHub</a>.
        </p>

        <p class="pt-6">Something not working? <RouterLink to="/support">Get help</RouterLink>.</p>
      </section>
    </div>
  </div>
</template>

<style scoped>
.step {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 1.25rem;
  padding: 1.75rem;
}

@media (min-width: 640px) {
  .step {
    gap: 2rem;
    padding: 2.25rem 2.5rem;
  }
}

.num {
  font-family: var(--font-mono);
  font-size: 14px;
  line-height: 1.9;
  color: var(--color-sky);
}

.h2 {
  font-family: var(--font-display);
  font-size: 1.6rem;
  font-weight: 640;
  line-height: 1.15;
  letter-spacing: -0.02em;
  color: var(--color-ink);
}

.prose-ctrl > .h2 {
  margin-top: 0;
}
</style>
