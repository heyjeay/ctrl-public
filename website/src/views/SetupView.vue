<script setup>
import DownloadButton from '@/components/DownloadButton.vue';
import PageIntro from '@/components/PageIntro.vue';
import PhoneAppButtons from '@/components/PhoneAppButtons.vue';
import ReleaseMeta from '@/components/ReleaseMeta.vue';
import UiIcon from '@/components/UiIcon.vue';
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
  <div class="container-site max-w-3xl">
    <PageIntro
      title="Set up CTRL"
      lead="You need a Windows 10 or 11 PC and a phone on the same network: an iPhone or iPad for now, with Android on the way. It takes about a minute."
    />

    <ol class="mt-12 space-y-4">
      <li class="glass rounded-3xl p-6 sm:p-7">
        <h2 class="flex items-center gap-3 text-xl font-semibold">
          <span class="step">1</span>
          Download CTRL for Windows
        </h2>
        <div class="prose-ctrl mt-4">
          <p>CTRL for Windows is a small app that lets your phone control the PC. It's free.</p>
        </div>
        <div class="mt-5">
          <DownloadButton />
          <ReleaseMeta class="mt-3" />
        </div>
      </li>

      <li class="glass rounded-3xl p-6 sm:p-7">
        <h2 class="flex items-center gap-3 text-xl font-semibold">
          <span class="step">2</span>
          Run CTRL-Setup
        </h2>
        <div class="prose-ctrl mt-4">
          <p>
            Open the file you downloaded. CTRL is new and isn't code-signed yet, so Windows may show
            <strong>Windows protected your PC</strong>. Choose <strong>More info</strong>, then
            <strong>Run anyway</strong>.
          </p>
          <p>
            Click <strong>Install</strong>. CTRL installs for your Windows account only, so it doesn't ask for admin
            rights. Leave <strong>Start CTRL when I sign in to Windows</strong> on, so your phone can reach the PC
            whenever it's on.
          </p>
        </div>
      </li>

      <li class="glass rounded-3xl p-6 sm:p-7">
        <h2 class="flex items-center gap-3 text-xl font-semibold">
          <span class="step">3</span>
          Let it on your network
        </h2>
        <div class="prose-ctrl mt-4">
          <p>
            The first time CTRL starts, Windows Firewall asks whether <strong>Node.js JavaScript Runtime</strong> may use
            the network. That's the engine CTRL runs on. Allow it on <strong>private networks</strong>.
          </p>
          <p>
            Your home network should be set to private: in Windows, open <strong>Settings › Network &amp; internet</strong>,
            choose your Wi-Fi or Ethernet connection and pick <strong>Private network</strong>.
          </p>
        </div>
      </li>

      <li class="glass rounded-3xl p-6 sm:p-7">
        <h2 class="flex items-center gap-3 text-xl font-semibold">
          <span class="step">4</span>
          Pair your phone
        </h2>
        <div class="prose-ctrl mt-4">
          <p>
            Your browser opens the pairing page with a QR code. Open CTRL on your phone, tap
            <strong>Scan QR Code</strong> and point the camera at the code. That's it: your phone remembers the PC.
          </p>
          <p>
            No camera handy? Tap <strong>Enter Address and PIN</strong> and type in what the pairing page shows.
          </p>
        </div>
        <div class="mt-5">
          <PhoneAppButtons />
        </div>
      </li>
    </ol>

    <section class="prose-ctrl mt-14" aria-labelledby="after-title">
      <h2 id="after-title">After setup</h2>
      <p>
        CTRL lives in the notification area next to the clock (you may need to click the
        <strong>^</strong> arrow to see its icon). Right-click the icon for these options:
      </p>
      <ul>
        <li v-for="entry in trayMenu" :key="entry.item">
          <strong>{{ entry.item }}</strong> {{ entry.text }}
        </li>
      </ul>
      <p>
        The pairing page is also at <code>{{ pairingPage }}</code>, on the PC itself. It works only there, so nobody else
        on your network can see your code.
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
        To be sure your copy is the one published here, run this in PowerShell in your Downloads folder and compare the
        result with the SHA-256 on the
        <a :href="site.releasesUrl">release page</a>.
      </p>
      <pre class="code-block"><code>Get-FileHash .\CTRL-Setup.exe</code></pre>
      <p v-if="release.sha256" class="flex flex-wrap items-baseline gap-x-2 text-[14px]">
        <span>Latest (v{{ release.version }}):</span>
        <code class="break-all">{{ release.sha256 }}</code>
      </p>

      <h3>Running from source</h3>
      <p>
        Developers can run the Windows part straight from the code instead. See the
        <a :href="site.repoUrl">README on GitHub</a>.
      </p>
    </section>

    <p class="mt-12 flex items-center gap-2 text-[15px] text-fg-muted">
      <UiIcon name="arrow-right" :size="16" class="text-steel-300" />
      Something not working?
      <RouterLink to="/support" class="font-medium text-steel-200 underline-offset-4 hover:underline">Get help</RouterLink>
    </p>
  </div>
</template>

<style scoped>
.step {
  display: grid;
  flex: none;
  place-items: center;
  width: 2rem;
  height: 2rem;
  border: 1px solid rgb(255 255 255 / 0.15);
  border-radius: 999px;
  font-size: 0.95rem;
  font-variant-numeric: tabular-nums;
  color: var(--color-steel-100);
}
</style>
