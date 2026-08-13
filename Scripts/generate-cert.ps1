# EduAgent 自签名数字证书生成脚本 (PowerShell)
# 作者: Kiseki

$ErrorActionPreference = "Stop"

$certPath = "..\Release\Cert"
$certName = "EduAgent-Kiseki"
$password = ConvertTo-SecureString -String "EduAgent2024" -Force -AsPlainText

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "EduAgent - 自签名数字证书生成" -ForegroundColor Cyan
Write-Host "作者: Kiseki" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

# 创建目录
if (!(Test-Path $certPath)) {
    New-Item -ItemType Directory -Path $certPath -Force | Out-Null
}

Write-Host ""
Write-Host "[1/4] 创建代码签名证书..." -ForegroundColor Yellow

# 创建自签名证书
$cert = New-SelfSignedCertificate `
    -Subject "CN=EduAgent Code Signing, O=Kiseki, C=CN" `
    -Type CodeSigningCert `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -NotAfter (Get-Date).AddYears(10) `
    -HashAlgorithm SHA256 `
    -KeyLength 2048 `
    -KeyUsage DigitalSignature `
    -FriendlyName "EduAgent Code Signing - Kiseki"

Write-Host "证书指纹: $($cert.Thumbprint)" -ForegroundColor Green

Write-Host ""
Write-Host "[2/4] 导出 CER 文件..." -ForegroundColor Yellow
Export-Certificate -Cert $cert -FilePath "$certPath\$certName.cer" -Force | Out-Null
Write-Host "已导出: $certPath\$certName.cer" -ForegroundColor Green

Write-Host ""
Write-Host "[3/4] 导出 PFX 文件..." -ForegroundColor Yellow
Export-PfxCertificate -Cert $cert -FilePath "$certPath\$certName.pfx" -Password $password -Force | Out-Null
Write-Host "已导出: $certPath\$certName.pfx" -ForegroundColor Green

Write-Host ""
Write-Host "[4/4] 安装证书到受信任的根证书存储..." -ForegroundColor Yellow
$rootStore = New-Object System.Security.Cryptography.X509Certificates.X509Store("Root", "CurrentUser")
$rootStore.Open("ReadWrite")
$rootStore.Add($cert)
$rootStore.Close()
Write-Host "证书已安装到受信任的根证书颁发机构" -ForegroundColor Green

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "证书生成完成！" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "证书信息:" -ForegroundColor White
Write-Host "  主题: $($cert.Subject)" -ForegroundColor Gray
Write-Host "  指纹: $($cert.Thumbprint)" -ForegroundColor Gray
Write-Host "  有效期: $($cert.NotBefore) - $($cert.NotAfter)" -ForegroundColor Gray
Write-Host ""
Write-Host "文件位置:" -ForegroundColor White
Write-Host "  $certPath\$certName.cer" -ForegroundColor Gray
Write-Host "  $certPath\$certName.pfx" -ForegroundColor Gray
Write-Host ""
Write-Host "PFX 密码: EduAgent2024" -ForegroundColor Yellow
Write-Host ""

# 保存指纹到文件供后续使用
$cert.Thumbprint | Out-File "$certPath\thumbprint.txt"
