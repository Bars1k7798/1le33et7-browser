# 1le33et7 Browser

**Public Beta 1.1** · Windows 11 x64 · C# and Rust · Microsoft Edge WebView2

A desktop browser with two layouts, a floating video player and controls for how much work background tabs do. Switch between Original and Classic without reopening your tabs.

![Original layout with a black canvas, rose wallpaper and a centered search field](docs/original.jpg)

## Install

1. Open **Releases** on the repository page and select **Public Beta 1.1**. GitHub labels this build as a pre-release.
2. Download `1le33et7-Beta-1.1-x64.exe` and `SHA256SUMS.txt` into the same folder.
3. In PowerShell, check the downloaded installer before running it.

```powershell
Get-FileHash .\1le33et7-Beta-1.1-x64.exe -Algorithm SHA256
Get-Content .\SHA256SUMS.txt
```

Compare all 64 hexadecimal characters. Stop if they differ. The installer **has no Windows publisher signature**. A matching checksum confirms the file matches the release manifest. It does not establish publisher identity. Respect Windows security warnings.

The browser needs .NET Framework 4.8 and the [Evergreen WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). Installation is per user and leaves your preferred browser unchanged. If an earlier installed version exists, exit it, back up your data and uninstall it through Windows Settings before running setup. Uninstall leaves the profile on disk.

## Try it

| Action | Where to find it |
| --- | --- |
| Change the layout | Menu → Switch to Classic or Original |
| Find an open tab | Ctrl+Shift+A |
| Watch a video while browsing | Hover over a supported video and select picture-in-picture |
| See which sites use memory | Menu → Per-site performance |
| Adjust automatic tab sleeping | Settings → Performance |
| Change text size, contrast or motion | Menu → Accessibility |
| Recover your session | Menu → Backups and recovery |
| Start without extensions or saved settings | Hold Shift while launching |

![Classic layout with a light toolbar, .leet wordmark and site shortcuts](docs/classic.jpg)

## What to expect from the beta

This project uses the Chromium engine provided by WebView2. It includes local threat-list checks, a small set of ad and tracker filters using Brave's adblock-rust, and optional ClamAV scanning. The app has no account requirement or built-in password vault.

**Keep a second browser available.** Protected streaming, some extensions, banking transactions and authenticated workflows have limited test coverage. Read the [known issues and data handling notes](SECURITY.md) before relying on the beta.

- [Build from source](BUILDING.md)
- [Feature guide](README.txt)
- [Test results and benchmark methodology](docs/TESTS.md)
- [Third-party notices](THIRD_PARTY.md)

## Contributing

Open an issue with the Windows build, WebView2 version, layout, expected behavior and minimal steps to reproduce the problem. Remove private URLs, account names, tokens and personal files. Report sensitive problems privately using the process in [SECURITY.md](SECURITY.md).

## License

Original browser code is available under the [MIT License](LICENSE). Third-party code, fonts and other assets retain their own terms. The project name and logo do not grant permission to represent a fork as an official release.
