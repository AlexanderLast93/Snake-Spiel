@echo off
rem ---------------------------------------------------------------
rem  Prueft den Stand: baut das WPF-Projekt und laesst den Teststand
rem  (Tests\) laufen. Alles landet in "Claude outputs\pruefung.log".
rem ---------------------------------------------------------------
setlocal
cd /d "%~dp0"
chcp 65001 >nul

set "LOG=Claude outputs\pruefung.log"
if not exist "Claude outputs" mkdir "Claude outputs"

echo === Build WPF-Projekt === > "%LOG%"
dotnet build "Snake Spiel.csproj" -c Debug -nologo >> "%LOG%" 2>&1
set "BUILD=%errorlevel%"
echo EXIT_BUILD=%BUILD% >> "%LOG%"

echo. >> "%LOG%"
echo === Teststand === >> "%LOG%"
dotnet run -c Release --project Tests >> "%LOG%" 2>&1
set "LOGIC=%errorlevel%"
echo EXIT_TESTS=%LOGIC% >> "%LOG%"

echo. >> "%LOG%"
echo === WPF mit eigenem Testprofil === >> "%LOG%"
dotnet run -c Release --project Tests\Desktop >> "%LOG%" 2>&1
set "WPF=%errorlevel%"
echo EXIT_WPF=%WPF% >> "%LOG%"

echo. >> "%LOG%"
echo FERTIG >> "%LOG%"
type "%LOG%"
if not "%BUILD%-%LOGIC%-%WPF%"=="0-0-0" exit /b 1
exit /b 0
