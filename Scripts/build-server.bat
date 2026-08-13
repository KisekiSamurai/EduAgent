@echo off
REM EduAgent Server 打包脚本
REM 作者: Kiseki
REM 打包为单文件自包含可执行程序

echo ========================================
echo EduAgent Server - 打包脚本
echo 作者: Kiseki
echo ========================================

cd ..\Server\EduAgentServer

echo.
echo [1/3] 还原依赖...
dotnet restore

echo.
echo [2/3] 发布自包含单文件...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ..\..\Release\Server

if %errorlevel% neq 0 (
    echo [错误] 打包失败！
    pause
    exit /b 1
)

echo.
echo [3/3] 复制配置文件...
copy appsettings.json ..\..\Release\Server\ /Y
copy ..\..\Database\schema.sql ..\..\Release\Server\ /Y
copy ..\..\Database\dingtalk_schema.sql ..\..\Release\Server\ /Y

echo.
echo ========================================
echo 打包完成！
echo ========================================
echo.
echo 输出目录: ..\..\Release\Server
echo.
echo 文件列表:
dir ..\..\Release\Server\*.exe /B
echo.
echo 特性:
echo   - 自包含 (无需安装 .NET 运行库)
echo   - 单文件发布
echo   - 内嵌 Web UI
echo   - 自动网络发现
echo.
pause
