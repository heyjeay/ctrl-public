<script setup>
import DownloadButton from '@/components/DownloadButton.vue';
import PhoneAppButtons from '@/components/PhoneAppButtons.vue';
import PhoneMockup from '@/components/PhoneMockup.vue';
import ReleaseMeta from '@/components/ReleaseMeta.vue';
import ScreenshotStrip from '@/components/ScreenshotStrip.vue';
import UiIcon from '@/components/UiIcon.vue';

const logo = `${import.meta.env.BASE_URL}logo.png`;

const features = [
  {
    icon: 'trackpad',
    title: 'Trackpad',
    text: 'Move, click, drag and scroll with the gestures you already know, at the pointer speed you like.',
  },
  {
    icon: 'keyboard',
    title: 'Keyboard',
    text: 'Type into any app, with Esc, Tab, the arrow keys, function keys and shortcuts a tap away.',
  },
  {
    icon: 'play',
    title: 'Media and volume',
    text: 'Play, pause and skip tracks, and set the volume. Change it on the PC and your phone follows.',
  },
  {
    icon: 'monitor',
    title: 'Screen',
    text: "Watch your PC's screen live, pick a monitor, zoom in, and move the pointer right on the picture.",
  },
  {
    icon: 'power',
    title: 'Power',
    text: 'Lock, sleep, restart or shut down the PC, or switch the display off and wake it again.',
  },
  {
    icon: 'smartphone',
    title: 'Made for your phone',
    text: 'At home on iPhone and iPad, with the Liquid Glass look and layouts for both. Android is on the way.',
  },
];

const steps = [
  {
    title: 'Install CTRL for Windows',
    text: 'Download and run CTRL-Setup. It installs for your account in seconds, without admin rights.',
  },
  {
    title: 'Scan the code',
    text: 'Your browser shows a QR code. Open CTRL on your phone and scan it.',
  },
  {
    title: 'You’re in control',
    text: 'CTRL starts with Windows and waits in the tray, so your phone can reach your PC whenever it’s on.',
  },
];

const privacy = [
  {
    icon: 'wifi',
    title: 'Stays on your network',
    text: 'Your phone talks straight to your PC over your own network. No cloud, no account, no sign-up.',
  },
  {
    icon: 'key',
    title: 'Only your phones',
    text: 'Only a phone that scanned your PC’s code can connect, and it has to prove it every time.',
  },
  {
    icon: 'shield',
    title: 'Nothing collected',
    text: 'No analytics, no tracking, no ads. What happens between your phone and your PC stays there.',
  },
];
</script>

<template>
  <div>
    <section class="container-site grid items-center gap-14 pt-14 pb-8 sm:pt-20 lg:grid-cols-[1.1fr_1fr] lg:gap-10 lg:pt-24">
      <div>
        <h1 class="max-w-xl text-[2.6rem] leading-[1.05] font-bold tracking-tight sm:text-6xl">
          Control your Windows PC from your phone.
        </h1>
        <p class="mt-6 max-w-xl text-lg leading-relaxed text-fg-muted">
          CTRL turns your phone into a trackpad, a keyboard and a remote for your PC, with media keys, volume, power
          controls and a live view of the screen. All over your own Wi-Fi.
        </p>
        <div class="mt-9 flex flex-wrap items-center gap-3">
          <DownloadButton />
          <PhoneAppButtons />
        </div>
        <ReleaseMeta class="mt-4" />
      </div>
      <div class="flex justify-center lg:justify-end lg:pr-8">
        <PhoneMockup />
      </div>
    </section>

    <section class="container-site mt-24 sm:mt-32" aria-labelledby="features-title">
      <h2 id="features-title" class="text-3xl font-semibold tracking-tight sm:text-4xl">What CTRL does</h2>
      <p class="mt-3 max-w-2xl text-fg-muted">Everything you’d get up from the couch for, on the phone in your hand.</p>
      <div class="mt-10 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <article v-for="feature in features" :key="feature.title" class="glass rounded-3xl p-6">
          <span class="grid size-10 place-items-center rounded-xl bg-white/8 text-steel-200">
            <UiIcon :name="feature.icon" :size="20" />
          </span>
          <h3 class="mt-5 text-lg font-semibold">{{ feature.title }}</h3>
          <p class="mt-2 text-[15px] leading-relaxed text-fg-muted">{{ feature.text }}</p>
        </article>
      </div>
    </section>

    <ScreenshotStrip />

    <section class="container-site mt-24 sm:mt-32" aria-labelledby="steps-title">
      <div class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 id="steps-title" class="text-3xl font-semibold tracking-tight sm:text-4xl">Set up in a minute</h2>
          <p class="mt-3 max-w-2xl text-fg-muted">Your PC and phone just need to be on the same network.</p>
        </div>
        <RouterLink to="/setup" class="inline-flex items-center gap-1.5 text-[15px] font-medium text-steel-200 hover:text-fg">
          Full setup guide
          <UiIcon name="arrow-right" :size="16" />
        </RouterLink>
      </div>
      <ol class="mt-10 grid gap-4 md:grid-cols-3">
        <li v-for="(step, index) in steps" :key="step.title" class="glass rounded-3xl p-6">
          <span
            class="grid size-9 place-items-center rounded-full border border-white/15 text-[15px] font-semibold text-steel-100 tabular-nums"
          >
            {{ index + 1 }}
          </span>
          <h3 class="mt-5 text-lg font-semibold">{{ step.title }}</h3>
          <p class="mt-2 text-[15px] leading-relaxed text-fg-muted">{{ step.text }}</p>
        </li>
      </ol>
    </section>

    <section class="container-site mt-24 sm:mt-32" aria-labelledby="privacy-title">
      <div class="glass rounded-[2rem] p-7 sm:p-10">
        <div class="flex flex-wrap items-end justify-between gap-4">
          <h2 id="privacy-title" class="text-3xl font-semibold tracking-tight sm:text-4xl">Private by design</h2>
          <RouterLink to="/privacy" class="inline-flex items-center gap-1.5 text-[15px] font-medium text-steel-200 hover:text-fg">
            Privacy policy
            <UiIcon name="arrow-right" :size="16" />
          </RouterLink>
        </div>
        <div class="mt-9 grid gap-8 md:grid-cols-3">
          <div v-for="point in privacy" :key="point.title">
            <UiIcon :name="point.icon" :size="22" class="text-steel-200" />
            <h3 class="mt-4 text-lg font-semibold">{{ point.title }}</h3>
            <p class="mt-2 text-[15px] leading-relaxed text-fg-muted">{{ point.text }}</p>
          </div>
        </div>
      </div>
    </section>

    <section class="container-site mt-24 text-center sm:mt-32" aria-labelledby="get-title">
      <img :src="logo" alt="" width="96" height="96" class="mx-auto size-24 rounded-[22px] shadow-2xl shadow-black/60" />
      <h2 id="get-title" class="mt-8 text-3xl font-semibold tracking-tight sm:text-4xl">Get CTRL</h2>
      <p class="mx-auto mt-3 max-w-md text-fg-muted">Install it on your PC, get the app on your phone, scan once.</p>
      <div class="mt-8 flex flex-wrap justify-center gap-3">
        <DownloadButton />
        <PhoneAppButtons />
      </div>
      <ReleaseMeta class="mt-4" />
    </section>
  </div>
</template>
