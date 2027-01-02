@echo off
setlocal EnableExtensions
chcp 65001 >nul

set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe"
set "OUT_DIR=%ROOT%\Builds\VectorLab-Windows-x64"
set "LOG_DIR=%ROOT%\Logs\Verification"
set "LOG_FILE=%LOG_DIR%\build-latest.log"

if not exist "%UNITY%" (
    echo [ERROR] Unity Editor not found:
    echo   %UNITY%
    pause
    exit /b 1
)

if exist "%ROOT%\Temp\UnityLockfile" (
    echo [ERROR] Unity Editor appears to be open.
    echo Please close Unity Editor first, then run Build.bat again.
    pause
    exit /b 1
)

if not exist "%LOG_DIR%" mkdir "%LOG_DIR%"

echo ============================================================
echo  VECTOR-LAB Windows x64 Build (BuildSpatialDrivingWindows)
echo ============================================================
echo  Project : %ROOT%
echo  Output  : %OUT_DIR%\VectorLab.exe
echo  Log     : %LOG_FILE%
echo ============================================================
echo.
echo Building... Please wait.

set "VECTOR_LAB_DRIVING_BUILD_DIR=%OUT_DIR%"
"%UNITY%" -batchmode -nographics -quit -buildTarget Win64 -projectPath "%ROOT%" -executeMethod VectorLab.CreateRefinedResearchScene.BuildSpatialDrivingWindows -logFile "%LOG_FILE%"
set "EXIT_CODE=%ERRORLEVEL%"

echo.
if not "%EXIT_CODE%"=="0" (
    echo [FAILED] Build exited with code %EXIT_CODE%.
    echo Check log: %LOG_FILE%
    pause
    exit /b %EXIT_CODE%
)

if not exist "%OUT_DIR%\VectorLab.exe" (
    echo [FAILED] VectorLab.exe was not generated.
    echo Check log: %LOG_FILE%
    pause
    exit /b 1
)

echo [SUCCESS] Build complete!
echo Executable: %OUT_DIR%\VectorLab.exe
echo.
pause
exit /b 0
