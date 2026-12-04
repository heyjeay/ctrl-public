<script setup>
import IpadScreen from '@/components/mock/IpadScreen.vue';
import PhoneFrame from '@/components/mock/PhoneFrame.vue';
import RemoteScreen from '@/components/mock/RemoteScreen.vue';
</script>

<template>
  <div class="scene">
    <IpadScreen />
    <div class="scene-phone">
      <PhoneFrame tab="remote" title="Remote" label="The CTRL app on an iPhone, connected to the PC, with media, volume and power controls">
        <RemoteScreen />
      </PhoneFrame>
    </div>
  </div>
</template>

<style scoped>
.scene {
  position: relative;
  max-width: 1060px;
  margin-inline: auto;
  padding-right: 28%;
  padding-bottom: 112px; /* room for the phone, which hangs below the iPad on small screens */
}

@media (min-width: 600px) {
  .scene {
    padding-right: clamp(60px, 22%, 236px);
    padding-bottom: clamp(36px, 7vw, 90px);
  }
}

.scene-phone {
  position: absolute;
  right: 0;
  bottom: 0;
  zoom: 0.82;
  filter: drop-shadow(0 30px 50px rgb(0 0 0 / 0.55));
}

@media (max-width: 960px) {
  .scene-phone {
    zoom: 0.62;
  }
}

@media (max-width: 599px) {
  .scene-phone {
    top: 40px; /* × zoom: about 15 px below the iPad's top */
    bottom: auto;
    zoom: 0.38;
  }
}
</style>
