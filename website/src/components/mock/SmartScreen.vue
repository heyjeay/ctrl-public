<template>
  <figure class="dlg" role="img" aria-label="Windows SmartScreen saying Windows protected your PC, with the Run anyway button">
    <div class="dlg-in" aria-hidden="true">
      <p class="title">Windows protected your PC</p>
      <p class="text">Microsoft Defender SmartScreen prevented an unrecognised app from starting.</p>
      <dl>
        <dt>App:</dt>
        <dd>CTRL-Setup.exe</dd>
        <dt>Publisher:</dt>
        <dd>Unknown publisher</dd>
      </dl>
      <div class="buttons">
        <span class="button run">Run anyway</span>
        <span class="button">Don't run</span>
      </div>
      <svg class="pointer" viewBox="0 0 16 16">
        <path d="M2 1v12l3.2-3.1 2.3 5 2.1-.9-2.3-4.9H12z" fill="#fff" stroke="#111" stroke-width="1" />
      </svg>
    </div>
  </figure>
</template>

<style scoped>
.dlg {
  container-type: inline-size;
  width: min(100%, 460px);
}

.dlg-in {
  position: relative;
  padding: 1.7em 1.7em 1.4em;
  border-radius: 0.4em;
  background: #0b59b4;
  box-shadow: 0 1.6em 3.5em -0.8em rgb(0 0 0 / 0.7);
  color: #fff;
  font-family: 'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif;
  font-size: 3.48cqw; /* 16 px at 460 px wide */
}

.title {
  font-size: 1.6em;
  font-weight: 300;
  line-height: 1.15;
}

.text {
  margin-top: 0.8em;
  font-size: 0.8em;
  line-height: 1.45;
  color: rgb(255 255 255 / 0.9);
}

dl {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.3em 0.8em;
  margin-top: 1em;
  font-size: 0.8em;
}

dd {
  margin: 0;
}

.buttons {
  display: flex;
  justify-content: flex-end;
  gap: 0.6em;
  margin-top: 1.5em;
}

.button {
  display: grid;
  place-items: center;
  min-width: 6.2em;
  height: 2em;
  background: rgb(255 255 255 / 0.18);
  box-shadow: inset 0 0 0 1px rgb(255 255 255 / 0.35);
  font-size: 0.82em;
}

.button.run {
  background: rgb(255 255 255 / 0.3);
  box-shadow:
    inset 0 0 0 2px #fff,
    0 0 0 0.25em rgb(255 255 255 / 0.25);
}

.pointer {
  position: absolute;
  right: 8.6em;
  bottom: 0.3em;
  width: 1.3em;
  height: 1.3em;
}
</style>
