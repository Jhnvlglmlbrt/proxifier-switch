@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo The 64-bit .NET Framework compiler is missing. Install .NET Framework 4.8.
    goto failed
)
if not exist "assets\ProxifierSwitch.ico" (
    echo Missing assets\ProxifierSwitch.ico. Extract the entire project before building.
    goto failed
)
if not exist "dist\" mkdir "dist"
if not exist "dist\" goto failed

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
    /win32manifest:src\app.manifest /win32icon:assets\ProxifierSwitch.ico ^
    /reference:System.ServiceProcess.dll /out:dist\ProxifierSwitch.exe ^
    src\Switch.cs src\ProxifierApp.cs src\ProxifierExit.cs
if errorlevel 1 goto failed
echo Built "%CD%\dist\ProxifierSwitch.exe".
set "RESULT=0"
goto finish

:failed
echo Operation failed. See the messages above.
set "RESULT=1"

:finish
popd
if not defined CI if /i not "%~1"=="--no-pause" pause
exit /b %RESULT%
