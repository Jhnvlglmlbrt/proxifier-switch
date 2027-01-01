@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo The 64-bit .NET Framework compiler is missing. Install .NET Framework 4.8.
    goto failed
)
rem Proxifier Standard 4.14 is needed only to read its File / Exit menu resource.
rem Tests launch a local fixture and use a simulated driver.
if not exist "dist\tests\" mkdir "dist\tests"
if not exist "dist\tests\" goto failed

"%CSC%" /nologo /target:winexe /platform:x64 /codepage:65001 ^
    /out:dist\tests\PxsTrayFixture12.exe tests\TrayFixture.cs
if errorlevel 1 goto failed

call :suite English Tests.exe
if errorlevel 1 goto failed
call :suite Russian Tests-RU.exe /define:RUSSIAN
if errorlevel 1 goto failed
echo All tests passed in both languages.
set "RESULT=0"
goto finish

:suite
echo Running %~1 tests...
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 %~3 ^
    /main:Tests /reference:System.ServiceProcess.dll /out:dist\tests\%~2 ^
    src\*.cs tests\*.cs
if errorlevel 1 exit /b 1
"dist\tests\%~2"
exit /b %errorlevel%

:failed
echo Operation failed. See the messages above.
set "RESULT=1"

:finish
popd
if not defined CI if /i not "%~1"=="--no-pause" pause
exit /b %RESULT%
