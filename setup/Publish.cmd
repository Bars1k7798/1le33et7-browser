@echo off
cd /d "%~dp0.."
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /define:PUBLISH /platform:x64 /r:System.Windows.Forms.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll /out:setup\Publisher.exe ReleaseKey.cs Release.cs setup\ReleaseTool.cs || exit /b 1
setup\Publisher.exe "%~1" "%~2"
