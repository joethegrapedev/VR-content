@echo off
call "%~dp0Start-Warehouse.cmd" -Check
set "result=%errorlevel%"
pause
exit /b %result%
