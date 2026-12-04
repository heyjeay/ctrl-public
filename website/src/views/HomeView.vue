<script setup>
import DitherArt from '@/components/DitherArt.vue';
import DitherSky from '@/components/DitherSky.vue';
import DownloadButton from '@/components/DownloadButton.vue';
import FaqItem from '@/components/FaqItem.vue';
import FeatureSection from '@/components/FeatureSection.vue';
import HeroScene from '@/components/HeroScene.vue';
import KeyboardScreen from '@/components/mock/KeyboardScreen.vue';
import PhoneFrame from '@/components/mock/PhoneFrame.vue';
import QrPattern from '@/components/mock/QrPattern.vue';
import RemoteScreen from '@/components/mock/RemoteScreen.vue';
import ScreenScreen from '@/components/mock/ScreenScreen.vue';
import TrackpadScreen from '@/components/mock/TrackpadScreen.vue';
import PhoneAppButtons from '@/components/PhoneAppButtons.vue';
import ReleaseMeta from '@/components/ReleaseMeta.vue';
import ScreenshotStrip from '@/components/ScreenshotStrip.vue';
import UiIcon from '@/components/UiIcon.vue';
import VersionPill from '@/components/VersionPill.vue';
import { site } from '@/config/site';

const smallThings = [
  {
    title: 'Starts with Windows',
    text: 'CTRL waits in the tray, so your phone can reach your PC whenever it’s on. One click turns that off.',
  },
  { title: 'Pair by PIN', text: 'No camera handy? Type the PC’s address and the six-digit PIN instead.' },
  { title: 'Your wallpaper', text: 'Pick a built-in wallpaper or one of your photos, or keep the app plain.' },
  { title: 'Haptics', text: 'Feel each click and key press. Turn it off in Settings if you’d rather not.' },
  {
    title: 'Remote Desktop, too',
    text: 'When Remote Desktop is on, one tap opens the PC in Microsoft’s Windows App for the full desktop.',
  },
  { title: 'Gone in one click', text: 'Uninstall from Settings › Apps and everything CTRL added goes with it.' },
];

// The headline rises word by word: 120 ms, then 90 ms per word.
const headline = 'Take CTRL.'.split(' ').map((word, i) => ({ word, delay: `${120 + i * 90}ms` }));

const included = [
  'Windows 10 and 11',
  'Installs without admin rights',
  'Starts with Windows, if you like',
  'No account, nothing in the cloud',
  'Uninstalls cleanly from Settings',
];
</script>

<template>
  <div>
    <!-- Hero -->
    <section class="hero">
      <div class="sky" aria-hidden="true"><DitherSky /></div>
      <div class="wrap hero-copy">
        <div class="enter" style="--d: 60ms"><VersionPill /></div>
        <h1 class="display hero-title mx-auto mt-6" aria-label="Take CTRL: control your PC from your phone">
          <template v-for="(item, i) in headline" :key="i">
            <span class="mask" aria-hidden="true"><span class="word" :style="{ '--d': item.delay }">{{ item.word }}</span></span>{{ i < headline.length - 1 ? ' ' : '' }}
          </template>
        </h1>
        <p class="lead enter mx-auto mt-6 max-w-[560px] text-white/95" style="--d: 520ms">
          Pause the movie, crank the volume, put your PC to sleep. All from your phone, without leaving the couch.
        </p>
        <div class="enter mt-9 flex flex-wrap justify-center gap-3" style="--d: 520ms">
          <DownloadButton tone="white" />
          <PhoneAppButtons tone="sky" />
        </div>
        <p class="fine enter mt-5 text-white/90" style="--d: 520ms">
          Free for Windows 10 and 11. No account.<br />
          For iPhone and iPad, with Android on the way.
        </p>
      </div>
      <div class="wrap mt-14 sm:mt-16">
        <div class="scene-rise">
          <div class="enter enter-slow" style="--d: 640ms"><HeroScene /></div>
        </div>
      </div>
    </section>

    <!-- Features -->
    <FeatureSection
      id="trackpad"
      :title="'Your phone is\nthe trackpad.'"
      text="Move, click, drag and scroll with the gestures you already know. The pointer follows your thumb, smoothly, from across the room."
      :points="[
        { title: 'Natural scrolling', text: 'Two fingers scroll the way your phone does, or the classic way round.' },
        { title: 'Drag lock', text: 'Pick something up, let go of the glass, and keep dragging.' },
        { title: 'Your speed', text: 'Set the pointer speed once and CTRL remembers it.' },
      ]"
    >
      <template #demo>
        <PhoneFrame tab="trackpad" title="Trackpad" label="The Trackpad tab: a large touch area with Left and Right buttons">
          <TrackpadScreen />
        </PhoneFrame>
      </template>
      <template #art><DitherArt shape="trackpad" /></template>
    </FeatureSection>

    <FeatureSection
      id="keyboard"
      flip
      :title="'Type on your PC\nfrom the couch.'"
      text="Your phone’s keyboard types straight into whatever is open on the PC, with the keys a phone doesn’t have one tap away."
      :points="[
        { title: 'Every key', text: 'Esc, Tab, Delete, the arrow keys and the function keys.' },
        { title: 'Shortcuts', text: 'Tap Ctrl, Alt, Shift or Win, then a key: Ctrl, then C sends Ctrl+C.' },
        { title: 'Straight in', text: 'Text goes to the window in front, the same as typing at the desk.' },
      ]"
    >
      <template #demo>
        <PhoneFrame tab="keyboard" title="Keyboard" label="The Keyboard tab: a text field, shortcut keys and the phone’s keyboard">
          <KeyboardScreen />
        </PhoneFrame>
      </template>
      <template #art><DitherArt shape="key" label="Ctrl" /></template>
    </FeatureSection>

    <FeatureSection
      id="screen"
      :title="'See the screen.\nSteer it.'"
      text="Watch your PC live on your phone, zoom into the part you need, and move the pointer right on the picture."
      :points="[
        { title: 'Live view', text: 'Pick the quality: sharper, or lighter on your Wi-Fi.' },
        { title: 'Trackpad mode', text: 'Slide around the screen as if it were a trackpad.' },
        { title: 'Every monitor', text: 'Switch between the PC’s screens when it has more than one.' },
      ]"
    >
      <template #demo>
        <PhoneFrame tab="screen" title="Screen" label="The Screen tab: a live picture of the PC’s desktop with display options">
          <ScreenScreen />
        </PhoneFrame>
      </template>
      <template #art><DitherArt shape="monitor" /></template>
    </FeatureSection>

    <FeatureSection
      id="remote"
      flip
      :title="'Media, volume\nand power.'"
      text="Pause the film, turn it down, and put the PC to sleep when you’re done, without getting up."
      :points="[
        { title: 'Now playing', text: 'Play, pause and skip in whatever app is playing.' },
        { title: 'Volume follows', text: 'Change it on the PC and your phone shows it straight away.' },
        { title: 'Power', text: 'Lock, sleep, restart or shut down, or switch the display off and on.' },
      ]"
    >
      <template #demo>
        <PhoneFrame tab="remote" title="Remote" label="The Remote tab: media buttons, a volume slider and power options">
          <RemoteScreen />
        </PhoneFrame>
      </template>
      <template #art><DitherArt shape="power" /></template>
    </FeatureSection>

    <FeatureSection
      id="private"
      :title="'Pairs once.\nStays on your network.'"
      text="Your phone talks straight to your PC. No account, no cloud, and nothing in between that could read along."
      :points="[
        { title: 'Only your phones', text: 'Only a phone that scanned your PC’s code, or typed its PIN, can connect.' },
        { title: 'Proven every time', text: 'Each connection is signed with the key from pairing, which never crosses the network again.' },
        { title: 'Nothing collected', text: 'No analytics, no tracking, no ads. Read the privacy policy for the details.' },
      ]"
    >
      <template #demo>
        <div class="w-full max-w-[560px]">
          <div class="pair-card">
            <p class="label">On your PC</p>
            <p class="mt-3 text-[22px] font-semibold tracking-[-0.01em]">Pair your phone</p>
            <p class="copy mt-2">Scan the code with CTRL. Only this PC shows it.</p>
            <div class="mt-6 flex items-center gap-6">
              <div class="pair-qr"><QrPattern /></div>
              <dl class="fine grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-ink-2">
                <dt>Port</dt>
                <dd class="text-ink">47800</dd>
                <dt>PIN</dt>
                <dd class="tracking-[0.15em] text-ink">482 913</dd>
                <dt>Status</dt>
                <dd class="flex items-center gap-2 text-ink"><span class="size-1.5 rounded-full bg-ok" />Connected</dd>
              </dl>
            </div>
          </div>
        </div>
      </template>
      <template #art><DitherArt shape="shield" /></template>
    </FeatureSection>

    <!-- The small things -->
    <section class="wrap pt-[clamp(6rem,12vw,10rem)]" aria-labelledby="small-title">
      <h2 id="small-title" v-rise class="headline">The small things.</h2>
      <div class="mt-12 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <div v-rise class="card flex flex-col justify-between overflow-hidden p-6 sm:row-span-2">
          <div class="grid place-items-center py-6"><DitherArt shape="phone" /></div>
          <div>
            <h3 class="h3">iPhone and iPad</h3>
            <p class="copy mt-2">Liquid Glass design, with layouts for both screens. Android is on the way.</p>
          </div>
        </div>
        <div v-for="thing in smallThings" :key="thing.title" v-rise class="card p-6">
          <h3 class="h3">{{ thing.title }}</h3>
          <p class="copy mt-2">{{ thing.text }}</p>
        </div>
      </div>
    </section>

    <ScreenshotStrip />

    <!-- Get CTRL -->
    <section id="download" class="wrap pt-[clamp(6rem,12vw,10rem)]" aria-labelledby="get-title">
      <h2 id="get-title" v-rise class="headline">Free on Windows.<br />No strings.</h2>
      <div v-rise class="card mt-12 grid overflow-hidden md:grid-cols-2">
        <div class="grid min-h-[320px] place-items-center bg-[#0e0e10] p-8">
          <DitherArt shape="download" />
        </div>
        <div class="p-7 sm:p-10">
          <p class="label">CTRL for Windows</p>
          <p class="mt-4 font-display text-[64px] leading-none font-semibold tracking-[-0.03em]">Free</p>
          <ul class="mt-7 space-y-3">
            <li v-for="item in included" :key="item" class="flex items-center gap-3 text-[15px]">
              <UiIcon name="check" :size="16" class="text-sky" />
              {{ item }}
            </li>
          </ul>
          <div class="mt-8 flex flex-wrap gap-3">
            <DownloadButton tone="blue" />
            <RouterLink to="/setup" class="btn btn-outline">Setup guide</RouterLink>
          </div>
          <ReleaseMeta class="mt-5 text-ink-3" />
          <p class="fine mt-1 text-ink-3">Not code-signed yet, so Windows may ask you to confirm.</p>
        </div>
      </div>
    </section>

    <!-- FAQ -->
    <section class="wrap grid gap-10 pt-[clamp(6rem,12vw,10rem)] lg:grid-cols-[1fr_1.6fr]" aria-labelledby="faq-title">
      <div>
        <h2 id="faq-title" v-rise class="headline">Before you<br />start.</h2>
        <p class="copy mt-5">
          Something else?
          <RouterLink to="/support" class="text-ink underline decoration-white/30 underline-offset-4 hover:decoration-white">Support</RouterLink>
          has more, or ask on
          <a :href="site.issuesUrl" class="text-ink underline decoration-white/30 underline-offset-4 hover:decoration-white">GitHub</a>.
        </p>
      </div>
      <div>
        <FaqItem q="Which phones does CTRL work with?">
          iPhone and iPad today. An Android app is on the way.
        </FaqItem>
        <FaqItem q="Does it need the internet?">
          No. Your phone talks straight to your PC over your local network, so both need to be on the same Wi-Fi or
          network.
        </FaqItem>
        <FaqItem q="Windows says “Windows protected your PC”.">
          CTRL is new and isn’t code-signed yet, so SmartScreen asks before running it. Choose More info, then Run
          anyway.
        </FaqItem>
        <FaqItem q="Is it safe to let a phone control my PC?">
          Only phones that scanned your PC’s code, or typed its PIN, can connect, and they prove it on every
          connection. Keep the code to yourself, like a password. Nothing leaves your network.
        </FaqItem>
        <FaqItem q="How do I remove it?">
          Open Settings › Apps › Installed apps, find CTRL and choose Uninstall. On your phone, delete the app as usual.
        </FaqItem>
      </div>
    </section>
  </div>
</template>

<style scoped>
.hero {
  position: relative;
  isolation: isolate;
  padding-top: 136px;
}

.sky {
  position: absolute;
  top: 0;
  right: 0;
  left: 0;
  bottom: clamp(150px, 24vw, 360px);
  z-index: -1;
  background: var(--color-sky);
}

.hero-copy {
  color: #fff;
  text-align: center;
}

/* Two words, so they can be really big */
.hero-title {
  font-size: clamp(4rem, 13vw, 9rem);
  line-height: 0.92;
  letter-spacing: -0.04em;
}

/* As the page scrolls, the scene grows to full size and lifts a little (scroll-driven, where supported). */
@keyframes scene-rise {
  from {
    transform: scale(0.92);
  }

  to {
    transform: translateY(-16px) scale(1);
  }
}

@supports (animation-timeline: scroll()) {
  @media (prefers-reduced-motion: no-preference) {
    .scene-rise {
      transform-origin: 50% 0;
      animation: scene-rise linear both;
      animation-timeline: scroll(root);
      animation-range: 0 600px;
    }
  }
}

.pair-card {
  padding: 1.75rem;
  border-radius: 18px;
  background: var(--color-surface-2);
  box-shadow: 0 0 0 1px var(--color-hair);
}

.pair-qr {
  flex: none;
  width: 112px;
  overflow: hidden;
  border-radius: 12px;
}

.pair-qr :deep(svg) {
  display: block;
  width: 100%;
  height: auto;
}
</style>
