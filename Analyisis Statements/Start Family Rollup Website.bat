@echo off
setlocal
cd /d "%~dp0"

call "Stop Family Rollup Website.bat" >nul 2>nul

python -c "import flask, pypdf" >nul 2>nul
if errorlevel 1 (
  python -m pip install --user -r requirements.txt
)

start "" cmd /c "timeout /t 2 /nobreak >nul & start \"\" http://127.0.0.1:8091"
python app.py

endlocal
