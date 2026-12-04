// Development switch: true logs route changes and the release lookup to the browser console.
export const debug = false;

const repo = 'heyjeay/ctrl-public';

export const site = {
  repo,
  repoUrl: `https://github.com/${repo}`,
  issuesUrl: `https://github.com/${repo}/issues`,
  releasesUrl: `https://github.com/${repo}/releases`,
  setupFile: 'CTRL-Setup.exe',
  // Always the newest release: GitHub redirects this to the file attached to the latest one.
  downloadUrl: `https://github.com/${repo}/releases/latest/download/CTRL-Setup.exe`,

  // The phone apps. Each one gets a button once its `url` is set; with none set, the site says
  // "coming soon". Paste the App Store (or public TestFlight) link, and the Google Play link later.
  phoneApps: [
    { platform: 'iphone', label: 'Get it for iPhone', url: '' },
    { platform: 'android', label: 'Get it for Android', url: '' },
  ],

  // App screenshots for the home page, from website/public/screenshots/. The section stays hidden
  // while this list is empty. Example: { src: 'screenshots/remote.jpg', caption: 'Remote', alt: '…' }
  screenshots: [],

  // The footer credit. The Discord link appears once `discordUrl` is set.
  credit: { name: 'Jeay', discordUrl: '' },

  // Shown until the GitHub API answers (or if it can't be reached).
  fallbackRelease: { version: '1.0.0', sizeMb: 36 },
  agentPort: 47800,
};
