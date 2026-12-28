Windows benchmark reproduction

Use a fresh, writable, extracted copy. Requires Node with built-in WebSocket, .NET Framework 4.8, WebView2, and Microsoft Edge. Use a disposable test folder. From this perf directory run Build.cmd. It builds a separate Bench.exe with the BENCH symbol. The release executable has no driver.

Before running, create template\TestProfile\Security and copy the validated tif.txt from %LOCALAPPDATA%\1le33et7Desktop\Security into it. Otherwise results omit the threat feed. Run node run.cjs leet-stress-4 edge-stress-4 edge-load-4 leet-load-4. Use new numeric suffixes for repeats. Only stress and load are included in this package. The stress run uses the loopback gallery. The load run visits the public URLs in run.cjs. Tests create disposable browser data folders inside perf. Close only the test windows if interrupted. Do not distribute profiles.

Results from the original PC are in ../docs/results.json. See ../docs/TESTS.md for details.
