# 1le33et7 v17 · Unsigned Windows release candidate

28 December 2026 · Windows 11 x64 · Edge 159.0.4402.78

These measurements used the v17 release candidate. Public Beta 1.0 is a repackaged build with updated version labels, license notices and remapped compiler paths. The benchmark was not repeated for packaging changes. The beta passed the targeted Windows security and stability checks. The installer has no Windows publisher signature.

Public Beta 1.1 changes interface focus styling and version labels. The following benchmarks are unchanged and have not been repeated for this update.

## Final benchmark

The 50-tab test used about 54% less private resident RAM than Edge but just 3% less private commit. The difference matters because committed memory includes pages outside physical RAM. At the start of that measurement, 19 tabs were asleep in v17. Edge had no reported sleeping tabs. After closing 49 tabs, Edge used less resident memory.

| Stage | v17 RAM MiB | Edge RAM MiB | v17 commit MiB | Edge commit MiB | v17 CPU % | Edge CPU % |
|---|---:|---:|---:|---:|---:|---:|
| Blank | 115.39 | 188.85 | 257.44 | 384.27 | 3.88 | 0.31 |
| 6 tabs | 184.24 | 364.73 | 581.38 | 698.12 | 0.16 | 0.25 |
| 20 tabs | 298.53 | 685.21 | 1213.80 | 1231.37 | 0.31 | 1.66 |
| 50 tabs | 686.78 | 1494.84 | 2553.51 | 2637.95 | 1.44 | 1.93 |
| 50 after switches | 761.67 | 1448.68 | 2519.68 | 2607.65 | 0.52 | 0.00 |
| Back to 1 | 229.98 | 178.80 | 405.39 | 381.49 | 0.00 | 0.00 |

The median v17 switch took 30.5 ms across 30 switches, measured to two animation frames after the page became visible. Edge returned no reliable switch timings, so there is no comparison for this metric.

The local gallery fixture used 600 tiles, a canvas and a 4 MiB array per tab. Two v17 runs and one Edge run used clean profiles and separate automation drivers. Samples cover browser process trees, taken every 300 ms with incomplete readings discarded. RAM is private resident memory. CPU is the share of total system capacity during short sampling windows. Recovery was measured 7–10 seconds after closing tabs. Edge automation can affect visibility and sleeping behavior. These are short synthetic results, not estimates of 50 real streaming tabs.

## Public website load times in milliseconds

| Site | v17 run 1 | v17 run 2 | Edge run 1 | Edge run 2 |
|---|---:|---:|---:|---:|
| Wikipedia | 522 | 559 | 481 | 514 |
| Hacker News | 1035 | 1076 | 1110 | 1003 |
| MDN | 1662 | 490 | 448 | 405 |
| GitHub | 1177 | 1152 | 1205 | 1132 |
| Spotify | 1959 | 2095 | 2325 (hidden) | 2149 |

Timing uses the navigation load event. Page content, network conditions and foreground visibility varied. Both runs loaded all five pages. There was no consistent loading-speed winner. The archive contains the raw measurements in docs/results.json.

## Functional checks

- **Backup and recovery** · Verified five-copy rotation, recovery from simultaneous damage to the profile and newest snapshot, preservation of the corrupted profile, and exclusion of history from snapshots. Backups depend on the same Windows account and PC.
- **Accessibility** · Checked selected-tab semantics, status announcements at the markup level, keyboard selection, larger text, high contrast and switches in both layouts. Manual Narrator and NVDA testing, high-DPI visual review and a full accessibility audit remain outstanding.
- **Compatibility** · Public Barclays, Google, Google Accounts, YouTube and Spotify pages loaded with visible text and interactive elements. The local fixture played muted WebM, submitted a synthetic multipart file and preserved an HTTP-only session cookie through a redirect. No real sign-in, banking transaction, file picker, protected playback or payment flow was tested.
- **Regression checks** · Security, rapid tab open and close, overlapping navigation, draft preservation, simulated failure recovery, safe-mode isolation, synthetic inter-window drag and drop, read-only DNS status and PDF controls passed. No actual process crash or long browsing test was performed.
- **Distribution** · Verify publisher signing before promising a verified Windows publisher. This candidate has no independent security audit. Use the checksum manifest attached to the beta release.

