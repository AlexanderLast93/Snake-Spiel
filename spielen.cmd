@echo off
rem ---------------------------------------------------------------------
rem  Schnelle Testrunde: baut das Spiel und startet es sofort.
rem
rem  Gedacht fuer das Ausprobieren zwischendurch - kein Visual Studio,
rem  kein Debugger, kein Warten. Der Unterschied zu veroeffentlichen.cmd:
rem  Dort entsteht eine eigenstaendige EXE mit eingebauter .NET-Laufzeit
rem  (gross, dauert). Hier wird nur gebaut, was sich geaendert hat.
rem
rem Ein laufendes Spiel bleibt offen. Bei gesperrter EXE die Runde zuerst
rem beenden und noch einmal bauen.
rem ---------------------------------------------------------------------
setlocal
cd /d "%~dp0"
chcp 65001 >nul

set "EXE=bin\Release\net10.0-windows\Snake.exe"

echo === Bauen (Release) ===
dotnet build "Snake Spiel.csproj" -c Release -nologo
if errorlevel 1 (
    echo.
    echo [FEHLER] Das Bauen ist fehlgeschlagen. Falls diese EXE noch laeuft, zuerst schliessen.
    pause
    exit /b 1
)

if not exist "%EXE%" (
    echo.
    echo [FEHLER] "%EXE%" wurde nicht gefunden.
    echo Baut das Projekt in einen anderen Ordner? Dann hier den Pfad anpassen.
    pause
    exit /b 1
)

echo.
echo === Start ===
start "" "%EXE%"
exit /b 0
