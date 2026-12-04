<script setup>
const logo = `${import.meta.env.BASE_URL}logo.png`;
</script>

<template>
  <div class="ph-pair">
    <img :src="logo" alt="" class="ph-applogo" width="78" height="78" />
    <p class="ph-pair-title">Pair with your PC</p>
    <ol class="ph-steps">
      <li><b>1</b>On your PC, install CTRL for Windows from heyjeay.github.io/ctrl-public.</li>
      <li><b>2</b>It opens a pairing page with a QR code. Scan it here, or enter the address and PIN shown under it.</li>
    </ol>
  </div>
  <div class="ph-actions">
    <span class="ph-primary">Scan QR Code</span>
    <span class="ph-secondary">Enter Address and PIN</span>
  </div>
</template>
