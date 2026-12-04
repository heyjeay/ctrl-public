<script setup>
import DitherArt from '@/components/DitherArt.vue';
import DitherSky from '@/components/DitherSky.vue';
import DownloadButton from '@/components/DownloadButton.vue';
import FaqItem from '@/components/FaqItem.vue';
import FeatureSection from '@/components/FeatureSection.vue';
import FirewallPrompt from '@/components/mock/FirewallPrompt.vue';
import PairScreen from '@/components/mock/PairScreen.vue';
import PhoneFrame from '@/components/mock/PhoneFrame.vue';
import QrPattern from '@/components/mock/QrPattern.vue';
import SetupWindow from '@/components/mock/SetupWindow.vue';
import SmartScreen from '@/components/mock/SmartScreen.vue';
import PhoneAppButtons from '@/components/PhoneAppButtons.vue';
import ReleaseMeta from '@/components/ReleaseMeta.vue';
import VersionPill from '@/components/VersionPill.vue';
import { useLatestRelease } from '@/composables/useLatestRelease';
import { site } from '@/config/site';

const { release } = useLatestRelease();
const pairingPage = `http://localhost:${site.agentPort}/pair`;

// The headline rises word by word, like the home page's
const headline = 'Install. Scan. Done.'.split(' ').map((word, i) => ({ word, delay: `${120 + i * 90}ms` }));

const afterSetup = [
  {
    title: 'The tray icon',
    text: 'Click it for the pairing page. Right-click for Pair a phone, Start when I sign in, Open log and Quit.',
  },
  {
    title: 'The pairing page',
    text: `Also at ${pairingPage}, on the PC itself. It only works there, so nobody else on your network sees your code.`,
  },
  { title: 'Updating', text: 'Download the latest CTRL-Setup and run it. Your phones stay paired.' },
  {
    title: 'Uninstalling',
    text: 'Settings › Apps › Installed apps › CTRL › Uninstall. Everything CTRL added goes with it.',
  },
];
</script>

<template>
  <div>
    <!-- Hero, like the home page's -->
    <section class="hero">
      <div class="sky" aria-hidden="true"><DitherSky :start="0.55" :end="0.97" /></div>
      <div class="wrap hero-copy">
        <div class="enter" style="--d: 60ms"><VersionPill /></div>
        <h1 class="display hero-title mx-auto mt-6" aria-label="Set up CTRL: install, scan, done">
          <template v-for="(item, i) in headline" :key="i">
            <span class="mask" aria-hidden="true"><span class="word" :style="{ '--d': item.delay }">{{ item.word }}</span></span>{{ i < headline.length - 1 ? ' ' : '' }}
          </template>
        </h1>
        <p class="lead enter mx-auto mt-6 max-w-[560px] text-white/95" style="--d: 420ms">
          Four steps, about a minute, and your phone is running your PC.
        </p>
        <div class="enter mt-9 flex flex-wrap justify-center gap-3" style="--d: 520ms">
          <DownloadButton tone="white" />
          <PhoneAppButtons tone="sky" />
        </div>
        <ReleaseMeta class="enter mt-5 text-white/90" style="--d: 520ms" />
      </div>
    </section>

    <FeatureSection
      id="download"
      eyebrow="Step 1"
      :title="'Download\nCTRL for Windows.'"
      text="A small app for your PC that your phone talks to. It's free, and there's no account to make."
      :points="[
        { title: 'Windows 10 and 11', text: 'Any PC on your home network will do, desktop or laptop.' },
        { title: 'No admin rights', text: 'It installs for your Windows account only.' },
        { title: 'Check the file', text: 'Compare its SHA-256 with the release page, if you like (see below).' },
      ]"
    >
      <template #demo>
        <div class="download-card">
          <p class="label">CTRL for Windows</p>
          <p class="mt-3 font-display text-[44px] leading-none font-semibold tracking-[-0.03em]">CTRL-Setup.exe</p>
          <ReleaseMeta class="mt-3 text-ink-3" />
          <DownloadButton tone="blue" class="mt-7" />
        </div>
      </template>
      <template #art><DitherArt shape="download" /></template>
    </FeatureSection>

    <FeatureSection
      id="install"
      eyebrow="Step 2"
      flip
      :title="'Run it.\nClick Install.'"
      text="CTRL is new and isn't code-signed yet, so Windows may warn you first. Choose More info, then Run anyway, and the setup opens."
      :points="[
        { title: 'Run anyway', text: 'SmartScreen shows this for new apps without a signature. It’s expected.' },
        { title: 'Starts with Windows', text: 'Leave the box ticked so your phone can always reach the PC.' },
        { title: 'Lives in the tray', text: 'After install, CTRL waits next to the clock and opens the pairing page.' },
      ]"
    >
      <template #demo>
        <div class="stack">
          <div class="stack-back"><SmartScreen /></div>
          <div class="stack-front"><SetupWindow /></div>
        </div>
      </template>
      <template #art><DitherArt shape="monitor" /></template>
    </FeatureSection>

    <FeatureSection
      id="network"
      eyebrow="Step 3"
      :title="'Let it on\nyour network.'"
      text="The first time CTRL starts, Windows Firewall asks about Node.js JavaScript Runtime. That's the engine CTRL runs on. Tick Private networks and allow it."
      :points="[
        { title: 'Private, not public', text: 'Your home network should be Private: Settings › Network & internet.' },
        { title: 'Closed it by mistake?', text: 'Windows Security › Firewall › Allow an app, then tick Private for Node.js.' },
        { title: 'Stays at home', text: 'CTRL only talks to your phone. It never connects to the internet.' },
      ]"
    >
      <template #demo><FirewallPrompt /></template>
      <template #art><DitherArt shape="shield" /></template>
    </FeatureSection>

    <FeatureSection
      id="pair"
      eyebrow="Step 4"
      flip
      :title="'Scan the code.\nYou’re in.'"
      text="Your browser opens the pairing page with a QR code. Open CTRL on your phone, tap Scan QR Code and point the camera at it."
      :points="[
        { title: 'No camera?', text: 'Tap Enter Address and PIN and type in what the pairing page shows.' },
        { title: 'Same network', text: 'Your phone and PC need to be on the same Wi-Fi or network.' },
        { title: 'Only once', text: 'Your phone remembers the PC, so next time it just connects.' },
      ]"
    >
      <template #demo>
        <div class="pair-scene">
          <div class="pair-qr"><QrPattern /></div>
          <PhoneFrame :status="''" :tabs="false" label="The CTRL app's pairing screen, with Scan QR Code and Enter Address and PIN">
            <PairScreen />
          </PhoneFrame>
        </div>
      </template>
      <template #art><DitherArt shape="phone" /></template>
    </FeatureSection>

    <!-- After setup -->
    <section class="wrap pt-[clamp(6rem,12vw,10rem)]" aria-labelledby="after-title">
      <h2 id="after-title" v-rise class="headline">After setup.</h2>
      <div class="mt-12 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        <div v-for="item in afterSetup" :key="item.title" v-rise class="card p-6">
          <h3 class="h3">{{ item.title }}</h3>
          <p class="copy mt-2 break-words">{{ item.text }}</p>
        </div>
        <div v-rise class="card p-6 sm:col-span-2 lg:col-span-2">
          <h3 class="h3">Check the download</h3>
          <p class="copy mt-2">
            Run this in PowerShell in your Downloads folder and compare the result with the SHA-256 on the
            <a :href="site.releasesUrl" class="text-ink underline decoration-white/30 underline-offset-4 hover:decoration-white">release page</a>.
          </p>
          <pre class="code-block mt-4"><code>Get-FileHash .\CTRL-Setup.exe</code></pre>
          <p v-if="release.sha256" class="fine mt-3 break-all text-ink-3">v{{ release.version }}: {{ release.sha256 }}</p>
        </div>
        <div v-rise class="card p-6">
          <h3 class="h3">Run from source</h3>
          <p class="copy mt-2">
            Developers can run the Windows part straight from the code. See the
            <a :href="site.repoUrl" class="text-ink underline decoration-white/30 underline-offset-4 hover:decoration-white">README on GitHub</a>.
          </p>
        </div>
      </div>
    </section>

    <!-- Help, like the home page's FAQ -->
    <section class="wrap grid gap-10 pt-[clamp(6rem,12vw,10rem)] lg:grid-cols-[1fr_1.6fr]" aria-labelledby="stuck-title">
      <div>
        <h2 id="stuck-title" v-rise class="headline">Stuck?</h2>
        <p class="copy mt-5">
          <RouterLink to="/support" class="text-ink underline decoration-white/30 underline-offset-4 hover:decoration-white">Support</RouterLink>
          has more answers<template v-if="site.credit.discordUrl">, or ask on
            <a :href="site.credit.discordUrl" class="text-ink underline decoration-white/30 underline-offset-4 hover:decoration-white" rel="noopener">Discord</a></template>.
        </p>
      </div>
      <div>
        <FaqItem q="My phone can't find my PC">
          Check that CTRL is running (its icon is next to the clock), that both are on the same network, and that the
          network is set to Private. Guest Wi-Fi and some VPNs keep devices apart.
        </FaqItem>
        <FaqItem q="I closed the firewall prompt">
          Open Windows Security › Firewall &amp; network protection › Allow an app through firewall, choose Change
          settings and tick Private next to Node.js JavaScript Runtime.
        </FaqItem>
        <FaqItem q="Where's the QR code again?">
          Click the CTRL icon next to the clock (it may be behind the ^ arrow), or open {{ pairingPage }} on the PC.
        </FaqItem>
      </div>
    </section>
  </div>
</template>

<style scoped>
.hero {
  position: relative;
  isolation: isolate;
  padding: 136px 0 clamp(150px, 18vw, 240px);
}

.sky {
  position: absolute;
  inset: 0;
  z-index: -1;
  background: var(--color-sky);
}

.hero-copy {
  color: #fff;
  text-align: center;
}

.hero-title {
  font-size: clamp(3.2rem, 9.5vw, 7rem);
  line-height: 0.95;
  letter-spacing: -0.04em;
}

.download-card {
  width: min(100%, 460px);
  padding: 2rem;
  border-radius: 18px;
  background: var(--color-surface-2);
  box-shadow: 0 0 0 1px var(--color-hair);
}

/* SmartScreen first, then the setup window: staggered so both stay readable */
.stack {
  display: grid;
  gap: 1rem;
  width: min(100%, 560px);
}

.stack-back {
  justify-self: start;
  width: 84%;
}

.stack-front {
  justify-self: end;
  width: 90%;
}

/* The pairing page's code next to the phone scanning it */
.pair-scene {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: clamp(1rem, 4vw, 2.5rem);
}

.pair-qr {
  flex: none;
  width: clamp(110px, 22vw, 190px);
  overflow: hidden;
  border-radius: 14px;
  box-shadow: 0 20px 50px -20px rgb(0 0 0 / 0.8);
}

.pair-qr :deep(svg) {
  display: block;
  width: 100%;
  height: auto;
}

@media (max-width: 520px) {
  .pair-scene :deep(figure.ph) {
    zoom: 0.62;
  }
}
</style>
