@echo off
setlocal
cd /d "%~dp0.."
if not defined LEET_SIGN_CERT (echo Release blocked. Configure a trusted Windows signing certificate. & exit /b 2)
if not defined LEET_TIMESTAMP (echo Release blocked. Configure the timestamp server. & exit /b 2)
where signtool.exe >nul || exit /b 2
call compile.cmd || exit /b 1
call setup\Sign.cmd LeetCore.dll || exit /b 1
call setup\Sign.cmd LeetGuard.dll || exit /b 1
call setup\Package.cmd || exit /b 1
for %%F in (1le33et7.exe Update.exe setup\Remove.exe LeetCore.dll LeetGuard.dll 1le33et7-Beta-1.0-x64.exe) do (
 signtool verify /pa /all /tw "%%F" || exit /b 1
)
echo Windows signing checks passed. No files have been published.
