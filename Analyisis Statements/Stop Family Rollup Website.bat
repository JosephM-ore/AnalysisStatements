@echo off
setlocal

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ports = @(8080,8091); foreach ($port in $ports) { $pids = @(Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess -Unique); foreach ($pid in $pids) { Stop-Process -Id $pid -Force -ErrorAction SilentlyContinue } }" >nul 2>nul

for /f "tokens=5" %%p in ('netstat -ano ^| findstr /R /C:":8080 .*LISTENING"') do (
  taskkill /PID %%p /F >nul 2>nul
)

for /f "tokens=5" %%p in ('netstat -ano ^| findstr /R /C:":8091 .*LISTENING"') do (
  taskkill /PID %%p /F >nul 2>nul
)

endlocal
