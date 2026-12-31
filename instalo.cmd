@echo off
rem Nderton programin, e nis dhe e regjistron te niset bashke me Windows-in. Perdoret edhe per perditesim.
setlocal
cd /d "%~dp0"
if exist KursoriBute.exe start "" /wait KursoriBute.exe --mbyll
echo Po ndertohet Kursori i bute...
powershell -NoProfile -ExecutionPolicy Bypass -File nderto.ps1
if errorlevel 1 goto gabim
start "" KursoriBute.exe --instalo
exit /b 0

:gabim
echo.
echo Ndertimi deshtoi, asgje nuk u ndryshua. Mesazhi me siper tregon arsyen.
pause
exit /b 1
