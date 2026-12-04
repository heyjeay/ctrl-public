<template>
  <div class="ph-body">
    <div class="ph-desktop">
      <span class="ph-win" style="left: 7%; top: 9%; width: 50%; height: 52%" />
      <span class="ph-win dark" style="left: 42%; top: 28%; width: 48%; height: 50%" />
      <span class="ph-taskbar" />
      <svg class="ph-pointer" style="left: 63%; top: 52%" viewBox="0 0 16 16">
        <path d="M2 1v12l3.2-3.1 2.3 5 2.1-.9-2.3-4.9H12z" fill="#fff" stroke="#111" stroke-width="1" />
      </svg>
    </div>
    <div class="ph-cell">
      <p class="ph-label">Display</p>
      <div class="ph-chips">
        <span class="ph-chip on">Monitor 1</span>
        <span class="ph-chip">Monitor 2</span>
        <span class="ph-chip">Fit</span>
      </div>
    </div>
    <div class="ph-cell row">
      <span>Trackpad Mode</span>
      <span class="ph-switch on" />
    </div>
    <div class="ph-cell">
      <p class="ph-label">Quality</p>
      <div class="ph-seg">
        <span>Low</span>
        <span>Medium</span>
        <span class="on">High</span>
      </div>
    </div>
  </div>
</template>
