<script setup>
// CTRL's setup window (windows/app/CTRL.cs, SetupForm), drawn in HTML. Sized in em; the em follows the
// window's width, so it scales like a picture.
const logo = `${import.meta.env.BASE_URL}favicon.png`;
</script>

<template>
  <figure class="dlg" role="img" aria-label="The CTRL Setup window: Install CTRL, with Start CTRL when I sign in to Windows ticked">
    <div class="dlg-in" aria-hidden="true">
      <div class="bar">
        <span class="app"><img :src="logo" alt="" />CTRL Setup</span>
        <span class="close">✕</span>
      </div>
      <div class="body">
        <img :src="logo" alt="" class="logo" />
        <div>
          <p class="heading">Install CTRL</p>
          <p class="text">
            CTRL lets the CTRL app on your phone control this PC over your local network. It installs for your Windows
            account only, so it doesn't need admin rights.
          </p>
          <p class="check"><span class="box">✓</span>Start CTRL when I sign in to Windows</p>
        </div>
      </div>
      <div class="foot">
        <span class="button">Cancel</span>
        <span class="button default">Install</span>
      </div>
    </div>
  </figure>
</template>

<style scoped>
.dlg {
  container-type: inline-size;
  width: min(100%, 520px);
}

.dlg-in {
  overflow: hidden;
  border-radius: 0.5em;
  background: #fff;
  box-shadow:
    0 0 0 1px rgb(0 0 0 / 0.25),
    0 1.6em 3.5em -0.8em rgb(0 0 0 / 0.7);
  color: #1a1a1a;
  font-family: 'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif;
  font-size: 3.08cqw; /* 16 px at 520 px wide */
}

.bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 2em;
  padding: 0 0.9em;
  background: #f3f3f3;
  font-size: 0.8em;
}

.app {
  display: flex;
  align-items: center;
  gap: 0.6em;
}

.app img {
  width: 1.2em;
  height: 1.2em;
  border-radius: 0.25em;
}

.close {
  color: #555;
}

.body {
  display: flex;
  gap: 1.2em;
  padding: 1.6em 1.6em 1.3em;
}

.logo {
  flex: none;
  width: 4em;
  height: 4em;
  border-radius: 0.9em;
}

.heading {
  font-size: 1.25em;
  font-weight: 600;
}

.text {
  margin-top: 0.45em;
  font-size: 0.78em;
  line-height: 1.45;
  color: #333;
}

.check {
  display: flex;
  align-items: center;
  gap: 0.55em;
  margin-top: 0.9em;
  font-size: 0.78em;
}

.box {
  display: grid;
  place-items: center;
  width: 1.15em;
  height: 1.15em;
  border-radius: 0.2em;
  background: #0067c0;
  color: #fff;
  font-size: 0.85em;
}

.foot {
  display: flex;
  justify-content: flex-end;
  gap: 0.6em;
  padding: 0.9em 1.6em;
  border-top: 1px solid #e5e5e5;
  background: #f3f3f3;
}

.button {
  display: grid;
  place-items: center;
  min-width: 5.6em;
  height: 1.9em;
  border-radius: 0.3em;
  background: #fdfdfd;
  box-shadow: inset 0 0 0 1px #d0d0d0;
  font-size: 0.82em;
}

.button.default {
  background: #0067c0;
  box-shadow: none;
  color: #fff;
}
</style>
