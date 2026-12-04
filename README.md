<p align="center">
  <img src="website/public/logo.png" alt="CTRL" width="112" height="112">
</p>

<h1 align="center">CTRL</h1>

<p align="center">
  Control your Windows PC from your phone: trackpad, keyboard, media and volume, power, and a live view of the screen, over your own Wi-Fi.
</p>

<p align="center">
  <a href="https://github.com/heyjeay/ctrl-public/releases/latest/download/CTRL-Setup.exe"><b>Download CTRL for Windows</b></a>
  ·
  <a href="https://heyjeay.github.io/ctrl-public/setup">Setup guide</a>
  ·
  <a href="https://heyjeay.github.io/ctrl-public/support">Support</a>
  ·
  <a href="https://heyjeay.github.io/ctrl-public/privacy">Privacy</a>
</p>

---

This repository holds **CTRL for Windows**, the part that runs on the PC, and the
[CTRL website](https://heyjeay.github.io/ctrl-public/). The phone app (iPhone and iPad today, Android on the way) talks to it directly over your
local network: no account, no cloud.

## Install

1. Download [CTRL-Setup.exe](https://github.com/heyjeay/ctrl-public/releases/latest/download/CTRL-Setup.exe) (Windows 10 and 11).
2. Run it. CTRL isn't code-signed yet, so if SmartScreen says *Windows protected your PC*, choose **More info › Run anyway**.
3. Click **Install**. It installs for your Windows account only (no admin rights) into `%LOCALAPPDATA%\Programs\CTRL`,
   adds CTRL to the Start menu and, unless you untick it, starts CTRL when you sign in.
4. When Windows Firewall asks about **Node.js JavaScript Runtime**, allow it on private networks.
5. Your browser opens the pairing page. Scan the QR code with the CTRL app on your phone.

CTRL then sits in the notification area. Click its icon for the pairing page; right-click it to turn
*Start when I sign in* on or off, open the log, or quit. Uninstall it from **Settings › Apps › Installed apps**.

## What's inside

| Path | What it is |
| --- | --- |
| [`windows/agent`](windows/agent) | The agent (Node.js): the WebSocket server the phone connects to, pairing, and the local-only pairing page at `http://localhost:47800/pair` |
| [`windows/agent/native/CtrlHelper.cs`](windows/agent/native/CtrlHelper.cs) | A small C# helper the agent drives for input, volume, power and screen capture |
| [`windows/app/CTRL.cs`](windows/app/CTRL.cs) | The tray app that keeps the agent running, and the installer (same file, built twice) |
| [`windows/build.ps1`](windows/build.ps1) | Builds `CTRL-Setup.exe` with Node.js and the agent inside |
| [`website`](website) | The website (Vue 3, Vite, Tailwind CSS), published to GitHub Pages |

## Security

- The phone and PC talk over your local network only; CTRL never connects to the internet.
- Pairing uses a random 256-bit key, carried in the QR code. On every connection the phone proves it holds the key
  by signing a fresh challenge (HMAC-SHA256), so the key itself never crosses the network after pairing.
- Pairing by PIN is limited to five tries, then locks for a minute and picks a new PIN.
- The pairing page, which shows the QR code, only answers requests from the PC itself.
- The key lives in `agent\config.json` in the install folder. Delete that file and restart CTRL to unpair every phone.

Found a security problem? Please open an issue without the details and ask for a private channel.

## Run from source

You need Windows 10 or 11 and [Node.js](https://nodejs.org) 18.17 or newer.

```powershell
git clone https://github.com/heyjeay/ctrl-public
cd ctrl-public\windows\agent
npm ci
npm start
```

The agent compiles its helper on first start with the C# compiler that ships with Windows, then prints the pairing QR
code in the terminal. `npm run dev` starts it in dry-run mode on `127.0.0.1`: it logs commands instead of carrying
them out.

## Build the installer

```powershell
powershell -ExecutionPolicy Bypass -File windows\build.ps1
```

This writes `windows\dist\CTRL-Setup.exe`. It bundles the `node.exe` on your PATH together with Node's `LICENSE`
file, so use Node.js from the official zip (the MSI installer doesn't include `LICENSE`; `-SkipNodeLicense` makes a
local test build anyway).

Releases are built by GitHub Actions: push a tag such as `v1.0.1` and
[`release.yml`](.github/workflows/release.yml) builds the setup and publishes it. The website's download button always
points at the latest release.

## Website

```powershell
cd website
npm ci
npm run dev
```

Pushing changes under `website/` to `main` publishes the site through [`pages.yml`](.github/workflows/pages.yml). Set
the App Store and Google Play links in [`website/src/config/site.js`](website/src/config/site.js) once the phone apps are live.
