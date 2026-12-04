import { createRouter, createWebHistory } from 'vue-router';

import { pages } from '@/config/pages';
import { debug } from '@/config/site';
import HomeView from '@/views/HomeView.vue';
import NotFoundView from '@/views/NotFoundView.vue';
import PrivacyView from '@/views/PrivacyView.vue';
import SetupView from '@/views/SetupView.vue';
import SupportView from '@/views/SupportView.vue';

const views = { home: HomeView, setup: SetupView, support: SupportView, privacy: PrivacyView };

export const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    ...pages.map(({ path, name, title }) => ({ path, name, component: views[name], meta: { title } })),
    { path: '/:pathMatch(.*)*', name: 'not-found', component: NotFoundView, meta: { title: 'Page not found · CTRL' } },
  ],
  scrollBehavior(to, _from, saved) {
    if (saved) return saved;
    if (to.hash) return { el: to.hash, top: 88 };
    return { top: 0 };
  },
});

router.afterEach((to) => {
  document.title = to.meta.title ?? 'CTRL';
  if (debug) console.debug('[ctrl] route', to.fullPath);
});
