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

  // The iPhone app. Until `url` is set, the site shows "coming soon" instead of a link.
  // Paste the App Store (or public TestFlight) link here, and adjust the label to match.
  iphoneApp: {
    url: '',
    label: 'Get the iPhone app',
  },

  // Shown until the GitHub API answers (or if it can't be reached).
  fallbackRelease: { version: '1.0.0', sizeMb: 36 },
  agentPort: 47800,
};
