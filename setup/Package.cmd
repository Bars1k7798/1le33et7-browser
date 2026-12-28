@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0.."
set "cc=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "common=/nologo /target:winexe /win32icon:leet.ico /optimize+ /platform:x64 /r:Microsoft.CSharp.dll,System.Drawing.dll,System.Windows.Forms.dll"
"%cc%" %common% /out:setup\Remove.exe setup\Installer.cs || exit /b 1
"%cc%" %common% /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll /out:Update.exe ReleaseKey.cs Release.cs setup\ReleaseTool.cs || exit /b 1
call setup\Sign.cmd 1le33et7.exe || exit /b 1
call setup\Sign.cmd Update.exe || exit /b 1
call setup\Sign.cmd setup\Remove.exe || exit /b 1
set "args="
for %%i in (1le33et7.exe Update.exe LeetCore.dll LeetGuard.dll WebView2Loader.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.WinForms.dll LICENSE Brave-LICENSE.txt WebView2-LICENSE.txt ThirdParty-LICENSE.txt *OFL.txt README.txt ui\*.ttf ui\rose.png ui\leet.png ui\shell.html ui\shell.js setup\Remove.exe) do set "args=!args! /resource:%%i,package.%%~nxi"
"%cc%" %common% !args! /out:1le33et7-Beta-1.0-x64.exe setup\Installer.cs || exit /b 1
call setup\Sign.cmd 1le33et7-Beta-1.0-x64.exe || exit /b 1
