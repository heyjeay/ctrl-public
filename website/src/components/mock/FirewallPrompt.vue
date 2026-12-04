<template>
  <figure class="dlg" role="img" aria-label="The Windows Security Alert for Node.js JavaScript Runtime, with Private networks ticked and the Allow access button">
    <div class="dlg-in" aria-hidden="true">
      <div class="bar">
        <span>Windows Security Alert</span>
        <span class="close">✕</span>
      </div>
      <div class="head">
        <svg class="shield" viewBox="0 0 36 40">
          <defs>
            <clipPath id="fw-shield">
              <path d="M18 1 C 24 5.5 30 6.5 35 6.5 L 35 19 C 35 30 27 36.5 18 39.5 C 9 36.5 1 30 1 19 L 1 6.5 C 6 6.5 12 5.5 18 1 Z" />
            </clipPath>
          </defs>
          <g clip-path="url(#fw-shield)">
            <rect x="0" y="0" width="18" height="20" fill="#2f6fde" />
            <rect x="18" y="0" width="18" height="20" fill="#f4c542" />
            <rect x="0" y="20" width="18" height="20" fill="#f4c542" />
            <rect x="18" y="20" width="18" height="20" fill="#2f6fde" />
          </g>
        </svg>
        <p>Windows Defender Firewall has blocked some features of this app</p>
      </div>
      <div class="body">
        <dl>
          <dt>Name:</dt>
          <dd>Node.js JavaScript Runtime</dd>
          <dt>Publisher:</dt>
          <dd>OpenJS Foundation</dd>
          <dt>Path:</dt>
          <dd>…\Programs\CTRL\node\node.exe</dd>
        </dl>
        <p class="ask">Allow Node.js JavaScript Runtime to communicate on these networks:</p>
        <p class="check"><span class="box on">✓</span>Private networks, such as my home or work network</p>
        <p class="check"><span class="box" />Public networks, such as those in airports and cafés</p>
      </div>
      <div class="foot">
        <span class="button default">Allow access</span>
        <span class="button">Cancel</span>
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

.close {
  color: #555;
}

.head {
  display: flex;
  align-items: center;
  gap: 0.9em;
  padding: 1.1em 1.6em;
  border-bottom: 1px solid #e8e8e8;
}

.shield {
  flex: none;
  width: 2.2em;
  height: 2.45em;
}

.head p {
  font-size: 0.95em;
  font-weight: 600;
  color: #0b4fa2;
}

.body {
  padding: 1.1em 1.6em 1.2em;
  font-size: 0.78em;
}

dl {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.35em 1em;
}

dd {
  margin: 0;
  color: #333;
}

.ask {
  margin-top: 1em;
}

.check {
  display: flex;
  align-items: center;
  gap: 0.6em;
  margin-top: 0.6em;
}

.box {
  display: grid;
  flex: none;
  place-items: center;
  width: 1.2em;
  height: 1.2em;
  border-radius: 0.2em;
  box-shadow: inset 0 0 0 1px #8a8a8a;
  font-size: 0.85em;
}

.box.on {
  background: #0067c0;
  box-shadow: none;
  color: #fff;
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
  min-width: 6em;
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
