@echo off
setlocal
if not defined LEET_SIGN_CERT exit /b 0
if not defined LEET_TIMESTAMP (echo Set LEET_TIMESTAMP to your timestamp service. & exit /b 1)
signtool sign /sha1 "%LEET_SIGN_CERT%" /fd SHA256 /tr "%LEET_TIMESTAMP%" /td SHA256 "%~1" || exit /b 1
signtool verify /pa /tw "%~1" || exit /b 1
