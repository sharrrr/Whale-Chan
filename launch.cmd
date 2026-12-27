@echo off
setlocal
cd /d "%~dp0"
if not exist "runtime\WhaleChan.exe" (
  echo Extract the entire release archive before running.
  pause
  exit /b 1
)
start "" "runtime\WhaleChan.exe" --visit
