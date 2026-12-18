@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo .NET Framework C# compiler not found.
    exit /b 1
)
if not exist bin mkdir bin
"%CSC%" /nologo /codepage:65001 /optimize+ /out:bin\ThemeTests.exe src\Appearance.cs tests\ThemeTests.cs
if errorlevel 1 exit /b 1
bin\ThemeTests.exe
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /optimize+ /out:bin\BatteryTests.exe src\Battery.cs tests\BatteryTests.cs
if errorlevel 1 exit /b 1
bin\BatteryTests.exe
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:src\pad.ico /out:bin\DualSenseBattery.exe src\Appearance.cs src\Art.cs src\Battery.cs src\App.cs src\Placement.cs src\Overflow.cs
if errorlevel 1 exit /b 1
echo Built bin\DualSenseBattery.exe
