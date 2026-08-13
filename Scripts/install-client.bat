@echo off
REM EduAgent 客户端安装脚本
REM 需要管理员权限运行

echo ========================================
echo EduAgent 终端管控系统 - 客户端安装
echo ========================================

REM 检查管理员权限
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [错误] 请以管理员权限运行此脚本！
    pause
    exit /b 1
)

REM 设置安装路径
set INSTALL_PATH=C:\Program Files\EduAgent

echo [1/5] 创建安装目录...
if not exist "%INSTALL_PATH%" mkdir "%INSTALL_PATH%"

echo [2/5] 复制文件...
xcopy /E /I /Y "..\Client\ModuleA\bin\Release\net8.0\publish\*" "%INSTALL_PATH%\ModuleA\"
xcopy /E /I /Y "..\Client\ModuleB\bin\Release\net8.0\publish\*" "%INSTALL_PATH%\ModuleB\"

echo [3/5] 注册服务...
sc create EduAgentService binPath="%INSTALL_PATH%\ModuleA\ModuleA.exe" start=auto DisplayName="EduAgent Terminal Management Service"
sc description EduAgentService "EduAgent终端管控系统客户端服务"

echo [4/5] 配置服务恢复策略...
sc failure EduAgentService reset=0 actions=restart/1000/restart/1000/restart/1000

echo [5/5] 启动服务...
sc start EduAgentService

echo.
echo ========================================
echo 安装完成！
echo ========================================
echo.
echo 服务名称: EduAgentService
echo 安装路径: %INSTALL_PATH%
echo.
echo 提示: 如果是还原卡环境，请在此基础上执行网络克隆
echo.
pause
