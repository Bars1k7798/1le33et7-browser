@echo off
setlocal
cd /d "%~dp0"
set "app=%~dp0.."
if not exist "%app%\LeetCore.dll" set "app=%~dp0runtime"
node -e "if(!globalThis.WebSocket)process.exit(1)" || exit /b 1
set "cc=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist template mkdir template
copy /Y "%app%\*.dll" template\ >nul || exit /b 1
xcopy "%app%\ui" template\ui\ /E /I /Q /Y || exit /b 1
"%cc%" /nologo /target:exe /platform:x64 /optimize+ /out:Sample.exe Sample.cs ..\Footprint.cs || exit /b 1
"%cc%" /nologo /define:BENCH /target:winexe /platform:x64 /optimize+ /out:template\Bench.exe /r:template\Microsoft.Web.WebView2.Core.dll,template\Microsoft.Web.WebView2.WinForms.dll,System.Security.dll,System.Web.Extensions.dll,System.Windows.Forms.dll,System.Drawing.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll ..\*.cs Driver.cs
