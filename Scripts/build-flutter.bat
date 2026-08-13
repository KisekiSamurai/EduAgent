@echo off
REM EduAgent Flutter GUI 构建脚本
REM 作者: Kiseki

echo ========================================
echo EduAgent - Flutter GUI 构建
echo 作者: Kiseki
echo ========================================

cd ..\Flutter

echo.
echo [1/3] 获取依赖...
call flutter pub get

echo.
echo [2/3] 构建 Windows 桌面应用...
call flutter build windows --release

echo.
echo [3/3] 复制到发布目录...
set OUTPUT_DIR=..\Release\Flutter
if not exist "%OUTPUT_DIR%" mkdir "%OUTPUT_DIR%"

xcopy /E /I /Y "build\windows\x64\runner\Release\*" "%OUTPUT_DIR%\"

echo.
echo ========================================
echo 构建完成！
echo ========================================
echo.
echo 输出目录: %OUTPUT_DIR%
echo.
pause
