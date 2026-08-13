# EduAgent 完整打包脚本
# 作者: Kiseki
# 包含: 模块打包 + Flutter GUI + 数字签名

param(
    [switch]$Sign,
    [switch]$Clean,
    [switch]$SkipFlutter
)

$ErrorActionPreference = "Stop"
$basePath = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$releasePath = "$basePath\Release"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "EduAgent - 完整打包" -ForegroundColor Cyan
Write-Host "作者: Kiseki" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# ========================================
# 步骤 1: 生成证书 (如果需要签名)
# ========================================
if ($Sign) {
    Write-Host "[步骤 1/5] 生成数字证书..." -ForegroundColor Yellow

    $certPath = "$releasePath\Cert"
    if (!(Test-Path "$certPath\thumbprint.txt")) {
        & "$basePath\Scripts\generate-cert.ps1"
    } else {
        Write-Host "  证书已存在，跳过生成" -ForegroundColor Gray
    }
} else {
    Write-Host "[步骤 1/5] 跳过证书生成 (未启用签名)" -ForegroundColor Gray
}

# ========================================
# 步骤 2: 打包 C# 模块
# ========================================
Write-Host ""
Write-Host "[步骤 2/5] 打包 C# 模块..." -ForegroundColor Yellow

& "$basePath\Scripts\package-modules.ps1" -Sign:$Sign -Clean:$Clean

# ========================================
# 步骤 3: 构建 Flutter GUI
# ========================================
if (!$SkipFlutter) {
    Write-Host ""
    Write-Host "[步骤 3/5] 构建 Flutter GUI..." -ForegroundColor Yellow

    Push-Location "$basePath\Flutter"

    # 获取依赖
    Write-Host "  获取 Flutter 依赖..." -ForegroundColor Gray
    flutter pub get 2>&1 | Out-Null

    # 构建 Windows 应用
    Write-Host "  构建 Windows 桌面应用..." -ForegroundColor Gray
    flutter build windows --release 2>&1 | Out-Null

    if ($LASTEXITCODE -eq 0) {
        # 复制到发布目录
        $flutterOutput = "$releasePath\Flutter"
        if (!(Test-Path $flutterOutput)) {
            New-Item -ItemType Directory -Path $flutterOutput -Force | Out-Null
        }
        Copy-Item -Path "build\windows\x64\runner\Release\*" -Destination $flutterOutput -Recurse -Force
        Write-Host "  Flutter GUI 构建完成" -ForegroundColor Green
    } else {
        Write-Host "  [警告] Flutter 构建失败，请确保已安装 Flutter SDK" -ForegroundColor Red
    }

    Pop-Location
} else {
    Write-Host ""
    Write-Host "[步骤 3/5] 跳过 Flutter 构建" -ForegroundColor Gray
}

# ========================================
# 步骤 4: 签名所有文件
# ========================================
if ($Sign) {
    Write-Host ""
    Write-Host "[步骤 4/5] 签名可执行文件..." -ForegroundColor Yellow

    $thumbprint = Get-Content "$releasePath\Cert\thumbprint.txt" -ErrorAction SilentlyContinue
    if ($thumbprint) {
        $cert = Get-Item "Cert:\CurrentUser\My\$thumbprint" -ErrorAction SilentlyContinue
        if ($cert) {
            # 签名所有 .exe 和 .dll 文件
            $filesToSign = @(
                "$releasePath\ModuleA\*.exe",
                "$releasePath\ModuleA\*.dll",
                "$releasePath\ModuleB\*.exe",
                "$releasePath\ModuleB\*.dll",
                "$releasePath\Flutter\eduagent_gui.exe"
            )

            foreach ($pattern in $filesToSign) {
                $files = Get-ChildItem $pattern -ErrorAction SilentlyContinue
                foreach ($file in $files) {
                    $result = Set-AuthenticodeSignature -FilePath $file.FullName -Certificate $cert -TimestampServer "http://timestamp.digicert.com" -HashAlgorithm SHA256
                    if ($result.Status -eq "Valid") {
                        Write-Host "  已签名: $($file.Name)" -ForegroundColor Green
                    } else {
                        Write-Host "  签名失败: $($file.Name)" -ForegroundColor Red
                    }
                }
            }
        } else {
            Write-Host "  [警告] 未找到签名证书" -ForegroundColor Red
        }
    }
} else {
    Write-Host ""
    Write-Host "[步骤 4/5] 跳过签名 (未启用)" -ForegroundColor Gray
}

# ========================================
# 步骤 5: 创建最终压缩包
# ========================================
Write-Host ""
Write-Host "[步骤 5/5] 创建最终发布包..." -ForegroundColor Yellow

# 创建完整发布包
$finalZip = "$releasePath\EduAgent-v1.0.0-Kiseki.zip"
if (Test-Path $finalZip) {
    Remove-Item $finalZip -Force
}

# 收集所有文件
$tempDir = "$releasePath\_temp_package"
if (Test-Path $tempDir) {
    Remove-Item $tempDir -Recurse -Force
}
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

# 复制模块
@("ModuleA", "ModuleB", "Flutter") | ForEach-Object {
    $src = "$releasePath\$_"
    if (Test-Path $src) {
        Copy-Item -Path $src -Destination "$tempDir\$_" -Recurse
    }
}

# 复制文档和脚本
Copy-Item -Path "$basePath\Docs\README.md" -Destination $tempDir -ErrorAction SilentlyContinue
Copy-Item -Path "$basePath\Scripts\install-client.bat" -Destination $tempDir -ErrorAction SilentlyContinue
Copy-Item -Path "$basePath\Scripts\uninstall-client.bat" -Destination $tempDir -ErrorAction SilentlyContinue

# 复制证书 (如果有)
if (Test-Path "$releasePath\Cert\EduAgent-Kiseki.cer") {
    Copy-Item -Path "$releasePath\Cert\EduAgent-Kiseki.cer" -Destination $tempDir
}

# 创建压缩包
Compress-Archive -Path "$tempDir\*" -DestinationPath $finalZip -Force

# 清理临时目录
Remove-Item $tempDir -Recurse -Force

$size = (Get-Item $finalZip).Length / 1MB
Write-Host "  发布包: $finalZip ($([math]::Round($size, 2)) MB)" -ForegroundColor Green

# ========================================
# 完成
# ========================================
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "打包完成！" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "发布内容:" -ForegroundColor White
Write-Host "  ModuleA/     - 通信守护进程服务" -ForegroundColor Gray
Write-Host "  ModuleB/     - 业务执行引擎" -ForegroundColor Gray
Write-Host "  Flutter/     - GUI 管理面板" -ForegroundColor Gray
Write-Host ""
Write-Host "文件位置:" -ForegroundColor White
Write-Host "  $finalZip" -ForegroundColor Yellow
Write-Host ""
Write-Host "作者: Kiseki" -ForegroundColor Cyan
Write-Host ""
