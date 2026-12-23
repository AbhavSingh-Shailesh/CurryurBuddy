@echo off
cd /d "%~dp0"
title Waking up Curry
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Windows is missing its .NET tools, so Curry can't be built.
  pause
  exit /b 1
)
taskkill /im Curry.exe /f >nul 2>nul
timeout /t 1 /nobreak >nul
echo Building Curry...
for %%F in ("%CSC%") do set NET=%%~dpF
set BASE=/nologo /optimize+ /target:winexe /platform:anycpu /out:Curry.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Security.dll
rem First try with "Hey Curry" listening. If this laptop can't build that part, build him without it.
"%CSC%" %BASE% /define:EARS /r:"%NET%WPF\System.Speech.dll" src\*.cs > build-log.txt 2>&1
if not errorlevel 1 goto wake
copy /y build-log.txt build-log-ears.txt >nul
"%CSC%" %BASE% src\*.cs > build-log.txt 2>&1
if errorlevel 1 if exist Curry.exe (
  echo The new version could not be built, so the last working Curry is starting instead.
  timeout /t 4 /nobreak >nul
  goto wake
)
if errorlevel 1 (
  echo Something went wrong. Here is the message:
  type build-log.txt
  pause
  exit /b 1
)
:wake
start "" Curry.exe
exit /b 0
