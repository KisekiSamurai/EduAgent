@echo off
REM EduAgent 构建脚本

echo ========================================
echo EduAgent 终端管控系统 - 构建脚本
echo ========================================

echo.
echo [1/4] 还原 NuGet 包...
dotnet restore ..\EduAgent.sln

echo.
echo [2/4] 构建 ServerA...
dotnet publish ..\Server\ServerA\ServerA.csproj -c Release -o ..\publish\ServerA

echo.
echo [3/4] 构建 ServerB...
dotnet publish ..\Server\ServerB\ServerB.csproj -c Release -o ..\publish\ServerB

echo.
echo [4/4] 构建客户端...
dotnet publish ..\Client\ModuleA\ModuleA.csproj -c Release -o ..\publish\Client\ModuleA
dotnet publish ..\Client\ModuleB\ModuleB.csproj -c Release -o ..\publish\Client\ModuleB

echo.
echo ========================================
echo 构建完成！
echo ========================================
echo.
echo 输出目录: publish\
echo.
echo   ServerA\  - WebSocket 网关
echo   ServerB\  - 管理后台
echo   Client\   - 客户端 (ModuleA + ModuleB)
echo.
pause
