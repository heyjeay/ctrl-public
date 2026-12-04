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

  // The "A look at the app" row on the home page. For now these are placeholders drawn in HTML (`mock`:
  // pair, settings, remote, trackpad, keyboard or screen). For a real screenshot, put the image in
  // website/public/screenshots/ and use { src: 'screenshots/remote.jpg', caption: 'Remote', alt: '…' }.
  screenshots: [
    {
      mock: 'pair',
      caption: 'Pair once',
      alt: 'The pairing screen, with buttons to scan the QR code or enter the address and PIN',
    },
    {
      mock: 'remote',
      wallpaper: 'indigo',
      caption: 'Remote, with a wallpaper',
      alt: 'The Remote tab over a blue wallpaper: media, volume and power controls',
    },
    { mock: 'screen', caption: 'Screen', alt: 'The Screen tab: a live view of the PC with display options' },
    {
      mock: 'settings',
      caption: 'Settings',
      alt: 'Settings: the paired PC, pointer speed, natural scrolling, haptics and wallpaper',
    },
  ],

  // The footer credit, with the same Discord server as Tabscape.
  credit: { name: 'Jeay', discordUrl: 'https://discord.gg/T5bF56tvyj' },

  // Shown until the GitHub API answers (or if it can't be reached).
  fallbackRelease: { version: '1.0.0', sizeMb: 36 },
  agentPort: 47800,
};
