@echo off
call "%~dp0Start-Warehouse.cmd" -Mirror
set "result=%errorlevel%"
exit /b %result%
