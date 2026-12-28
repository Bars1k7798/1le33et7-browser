@echo off
setlocal
cd /d "%~dp0"
rem Run from an x64 Developer Command Prompt with Rust stable and MSVC tools.
node setup\dependencies.cjs restore || exit /b 1
set "RUSTFLAGS=--remap-path-prefix=%USERPROFILE%=home --remap-path-prefix=%CD%=source"
cargo build --manifest-path guard\Cargo.toml --release --locked || exit /b 1
node setup\dependencies.cjs notices || exit /b 1
copy /y guard\target\release\leetguard.dll LeetGuard.dll || exit /b 1
rustc --target x86_64-pc-windows-msvc --crate-type cdylib --emit=obj -C panic=abort -O core.rs -o core.obj || exit /b 1
link /dll /noentry /nodefaultlib /out:LeetCore.dll core.obj /export:destination /export:next_tab /export:blocked /export:cpu_percent /export:should_sleep || exit /b 1
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:leet.ico /optimize+ /platform:x64 /out:1le33et7.exe /r:Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.WinForms.dll,System.Security.dll,System.Web.Extensions.dll,System.Windows.Forms.dll,System.Drawing.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll *.cs
