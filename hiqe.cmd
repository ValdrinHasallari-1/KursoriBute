@echo off
rem Mbyll programin, kthen kursorin normal dhe s'e nis me me Windows-in. Pas kesaj dosja mund te fshihet.
setlocal
cd /d "%~dp0"
if not exist KursoriBute.exe goto fund
start "" /wait KursoriBute.exe --mbyll
start "" /wait KursoriBute.exe --hiqe
start "" /wait KursoriBute.exe --kthe
:fund
echo Kursori i bute u hoq. Tani mund ta fshini kete dosje.
pause
