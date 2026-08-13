@echo off
REM EduAgent 自签名数字证书生成脚本
REM 作者: Kiseki

echo ========================================
echo EduAgent - 自签名数字证书生成
echo 作者: Kiseki
echo ========================================

REM 检查管理员权限
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [错误] 请以管理员权限运行此脚本！
    pause
    exit /b 1
)

set CERT_PATH=..\Release\Cert
set CERT_NAME=EduAgent-Kiseki

echo.
echo [1/3] 生成代码签名证书...
makecert -r -pe -n "CN=EduAgent Code Signing, O=Kiseki, C=CN" ^
    -ss PrivateCertStore ^
    -sr LocalMachine ^
    -a sha256 ^
    -len 2048 ^
    -eku 1.3.6.1.5.5.7.3.3 ^
    %CERT_PATH%\%CERT_NAME%.cer

if %errorlevel% neq 0 (
    echo [提示] makecert 未找到，尝试使用 PowerShell...
    powershell -ExecutionPolicy Bypass -File generate-cert.ps1
    goto :end
)

echo.
echo [2/3] 导出 PFX 文件...
certutil -exportPFX -p "EduAgent2024" PrivateCertStore %CERT_NAME% %CERT_PATH%\%CERT_NAME%.pfx

echo.
echo [3/3] 复制证书到发布目录...
copy %CERT_PATH%\%CERT_NAME%.cer %CERT_PATH%\EduAgent.cer

echo.
echo ========================================
echo 证书生成完成！
echo ========================================
echo.
echo 证书文件位置:
echo   %CERT_PATH%\%CERT_NAME%.cer  (公钥证书)
echo   %CERT_PATH%\%CERT_NAME%.pfx  (含私钥，用于签名)
echo.
echo 密码: EduAgent2024
echo.
:end
pause
