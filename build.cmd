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

call :build ProxifierSwitch.exe
if errorlevel 1 goto failed
call :build ProxifierSwitch-RU.exe /define:RUSSIAN
if errorlevel 1 goto failed

"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -Command ^
    "$ErrorActionPreference='Stop'; $lines = foreach ($name in 'ProxifierSwitch.exe','ProxifierSwitch-RU.exe') { $sha = [Security.Cryptography.SHA256]::Create(); try { $hash = $sha.ComputeHash([IO.File]::ReadAllBytes([IO.Path]::Combine('dist',$name))) } finally { $sha.Dispose() }; [BitConverter]::ToString($hash).Replace('-','').ToLowerInvariant() + '  ' + $name }; [IO.File]::WriteAllLines('dist\SHA256SUMS.txt',[string[]]$lines,[Text.Encoding]::ASCII)"
if errorlevel 1 goto failed
echo Wrote "%CD%\dist\SHA256SUMS.txt".
set "RESULT=0"
goto finish

:build
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 %~2 ^
    /win32manifest:src\app.manifest /win32icon:assets\ProxifierSwitch.ico ^
    /reference:System.ServiceProcess.dll /out:dist\%~1 src\*.cs
if errorlevel 1 exit /b 1
echo Built "%CD%\dist\%~1".
exit /b 0

:failed
echo Operation failed. See the messages above.
set "RESULT=1"

:finish
popd
if not defined CI if /i not "%~1"=="--no-pause" pause
exit /b %RESULT%
