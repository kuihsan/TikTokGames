@echo off

:loop
echo ================================
echo Starting TikTok -> Unity Bridge
echo ================================

REM Run the Python script
python tiktok_to_unity.py

REM If Python crashed (non-zero exit code)
if errorlevel 1 (
    echo ERROR DETECTED! Restarting immediately...
    timeout /t 3 >nul
    goto loop
)

REM If script ended normally (no error)
echo Script finished normally. Restarting in 30 minutes...
timeout /t 1800 >nul

goto loop
