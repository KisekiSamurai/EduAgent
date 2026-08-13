@echo off
REM EduAgent 客户端 UI 构建脚本
REM 作者: Kiseki

echo ========================================
echo EduAgent - 客户端 UI 构建
echo 作者: Kiseki
echo ========================================

cd ..\Client\ClientUI

echo.
echo [1/3] 还原 NuGet 包...
dotnet restore

echo.
echo [2/3] 构建 Release 版本...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ..\..\Release\ClientUI

if %errorlevel% neq 0 (
    echo [错误] 构建失败！
    pause
    exit /b 1
)

echo.
echo [3/3] 构建完成！
echo.
echo ========================================
echo 输出目录: ..\..\Release\ClientUI
echo ========================================
echo.
pause
