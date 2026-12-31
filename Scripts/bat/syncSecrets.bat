@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0syncSecrets.ps1" %*
if "%~1"=="" pause
