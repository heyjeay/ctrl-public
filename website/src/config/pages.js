// The site's pages. The router builds its routes from this list, and scripts/route-pages.js gives each
// page its own index.html for GitHub Pages. Plain data on purpose: the build script imports it too.

export const pages = [
  { path: '/', name: 'home', title: 'CTRL · Control your Windows PC from your iPhone' },
  { path: '/setup', name: 'setup', title: 'Set up CTRL' },
  { path: '/support', name: 'support', title: 'CTRL Support' },
  { path: '/privacy', name: 'privacy', title: 'CTRL Privacy Policy' },
];
