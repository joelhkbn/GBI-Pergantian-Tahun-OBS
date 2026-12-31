@echo off
setlocal
start "" /wait "%~dp0Pasang.exe" %*
exit /b %errorlevel%