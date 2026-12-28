# Building Public Beta 1.1

## Windows 11 x64

Use a fresh checkout in a short directory such as `C:\src\leet`. Install Visual Studio 2022 Build Tools with Desktop development with C++, the Windows SDK, .NET Framework 4.8, stable Rust for x86_64-pc-windows-msvc and Node.js 22.4 or newer. Install the WebView2 Evergreen Runtime to run the browser.

Open **x64 Native Tools Command Prompt for VS 2022** at the repository root.

```bat
rustup target add x86_64-pc-windows-msvc
Build.cmd
setup\Package.cmd
```

Check each command for errors. Build.cmd downloads a pinned Microsoft WebView2 SDK package, verifies SHA-256, builds the two Rust libraries, generates the dependency notices and compiles the browser. The package step builds the updater, uninstaller and per-user installer. Internet access is needed for NuGet and crates.io. The output files are `1le33et7.exe` and `1le33et7-Beta-1.1-x64.exe`. No signing keys are required for an unsigned build.

The distributed beta uses the Windows GNU toolchain for the filter library and an existing build of the small native core. The documented MSVC build targets the same APIs. Compiler versions, toolchain choice and timestamps can change binary hashes. Do not expect a byte-identical build.

## Tests

Use a disposable checkout. A regular launch can share the installed browser's profile. Test mode writes a separate TestProfile under the checkout.

```bat
rustc --test core.rs -o core-tests.exe
core-tests.exe
node perf\compat.cjs
```

The compatibility test uses a loopback server and public pages. Read test.log for individual outcomes. For security and regression checks, put the validated threat list in TestProfile\Security\tif.txt, provide the optional ClamAV installation and signatures, then run these commands.

```bat
type nul > guard.flag
start /wait "" 1le33et7.exe --self-test
type test.log
start /wait "" 1le33et7.exe --test-safe
type test.log
del guard.flag
```

See [benchmark instructions](perf/README.txt). Never commit test profiles, signing material, local browser data or raw debug logs.

## Distribution

The public key in ReleaseKey.cs verifies packages and cannot sign them. A fork should replace the verifier with its own public key before distributing updates. setup\Publish.cmd uses a separate Windows key held by the maintainer. It is not needed to build, test or package the source. It does not publish to GitHub. setup\PublicRelease.cmd is a separate signing gate for future certificate-backed builds.
