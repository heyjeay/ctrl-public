// Fonts are served from this site, not Google: body Mona Sans, titles Bricolage Grotesque, details JetBrains Mono.
import '@fontsource-variable/bricolage-grotesque/opsz.css';
import '@fontsource-variable/jetbrains-mono';
import '@fontsource-variable/mona-sans';
import { createApp } from 'vue';

import App from './App.vue';
import { rise } from './lib/rise';
import { applyTheme, pickTheme } from './lib/theme';
import { router } from './router';
import './style.css';

applyTheme(pickTheme()); // a different accent colour on every visit, set before anything is drawn

createApp(App).directive('rise', rise).use(router).mount('#app');
