@echo off
rem Double-clic : compile "HWID Checker.exe" avec le compilateur C# fourni par Windows (rien a installer).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" %*
if errorlevel 1 (echo. & echo [ERREUR] La compilation a echoue : copie le message ci-dessus.) else (echo. & echo OK : HWID Checker.exe)
pause
