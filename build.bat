@echo off
setlocal

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo .NET Framework C# compiler was not found.
    exit /b 1
)

set "POWERSHELL=%WINDIR%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%POWERSHELL%" (
    echo Windows PowerShell was not found.
    exit /b 1
)

"%POWERSHELL%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0CreateIcon.ps1" -OutputPath "%~dp0AutoClicker.ico"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:winexe /win32icon:"%~dp0AutoClicker.ico" /out:"%~dp0AutoClicker.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "%~dp0AutoClicker.cs"
if errorlevel 1 exit /b 1

echo Built: "%~dp0AutoClicker.exe"
