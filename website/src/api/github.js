import axios from 'axios';

// Public, unauthenticated GitHub API calls from the visitor's browser. No cookies are sent.
export const github = axios.create({
  baseURL: 'https://api.github.com',
  timeout: 6000,
  withCredentials: false,
  headers: { Accept: 'application/vnd.github+json' },
});
