@echo off
setlocal
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0Warehouse.ps1" %*
set "result=%errorlevel%"
if /i not "%~1"=="-Check" if not "%result%"=="0" pause
exit /b %result%
