import '@fontsource-variable/bricolage-grotesque/opsz.css'; // titles; served from this site, not Google
import { createApp } from 'vue';

import App from './App.vue';
import { router } from './router';
import './style.css';

createApp(App).use(router).mount('#app');
