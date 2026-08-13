@echo off
REM EduAgent 客户端卸载脚本
REM 需要管理员权限运行

echo ========================================
echo EduAgent 终端管控系统 - 客户端卸载
echo ========================================

REM 检查管理员权限
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [错误] 请以管理员权限运行此脚本！
    pause
    exit /b 1
)

echo [1/3] 停止服务...
sc stop EduAgentService
timeout /t 3 /nobreak >nul

echo [2/3] 删除服务...
sc delete EduAgentService

echo [3/3] 删除文件...
set INSTALL_PATH=C:\Program Files\EduAgent
if exist "%INSTALL_PATH%" rmdir /S /Q "%INSTALL_PATH%"

echo.
echo ========================================
echo 卸载完成！
echo ========================================
echo.
pause
