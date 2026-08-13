# EduAgent 模块打包脚本
# 作者: Kiseki

param(
    [switch]$Sign,
    [switch]$Clean
)

$ErrorActionPreference = "Stop"
$basePath = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$releasePath = "$basePath\Release"
$certPath = "$releasePath\Cert"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "EduAgent - 模块打包" -ForegroundColor Cyan
Write-Host "作者: Kiseki" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

# 清理旧文件
if ($Clean) {
    Write-Host ""
    Write-Host "[清理] 删除旧的发布文件..." -ForegroundColor Yellow
    @("ModuleA", "ModuleB", "PacEngine") | ForEach-Object {
        if (Test-Path "$releasePath\$_") {
            Remove-Item "$releasePath\$_" -Recurse -Force
        }
    }
}

# 构建函数
function Build-Module {
    param(
        [string]$ModuleName,
        [string]$ProjectPath,
        [string]$OutputPath
    )

    Write-Host ""
    Write-Host "[$ModuleName] 开始构建..." -ForegroundColor Yellow

    # 还原依赖
    Write-Host "  还原 NuGet 包..." -ForegroundColor Gray
    dotnet restore $ProjectPath 2>&1 | Out-Null

    # 发布
    Write-Host "  发布 Release 版本..." -ForegroundColor Gray
    dotnet publish $ProjectPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $OutputPath 2>&1 | Out-Null

    if ($LASTEXITCODE -ne 0) {
        Write-Host "  [错误] 构建失败！" -ForegroundColor Red
        return $false
    }

    Write-Host "  构建完成: $OutputPath" -ForegroundColor Green
    return $true
}

# 签名函数
function Sign-Module {
    param(
        [string]$ModulePath,
        [string]$Thumbprint
    )

    Write-Host "  签名文件..." -ForegroundColor Gray

    $exeFiles = Get-ChildItem $ModulePath -Filter "*.exe" -ErrorAction SilentlyContinue
    $dllFiles = Get-ChildItem $ModulePath -Filter "*.dll" -ErrorAction SilentlyContinue

    $allFiles = $exeFiles + $dllFiles

    foreach ($file in $allFiles) {
        $result = Set-AuthenticodeSignature -FilePath $file.FullName -Certificate (Get-Item "Cert:\CurrentUser\My\$Thumbprint") -TimestampServer "http://timestamp.digicert.com" -HashAlgorithm SHA256
        if ($result.Status -eq "Valid") {
            Write-Host "    已签名: $($file.Name)" -ForegroundColor Green
        } else {
            Write-Host "    签名失败: $($file.Name) - $($result.StatusMessage)" -ForegroundColor Red
        }
    }
}

# 打包函数
function Package-Module {
    param(
        [string]$ModuleName,
        [string]$ModulePath
    )

    Write-Host ""
    Write-Host "[$ModuleName] 创建压缩包..." -ForegroundColor Yellow

    $zipPath = "$releasePath\$ModuleName.zip"
    if (Test-Path $zipPath) {
        Remove-Item $zipPath -Force
    }

    Compress-Archive -Path "$ModulePath\*" -DestinationPath $zipPath -Force
    $size = (Get-Item $zipPath).Length / 1MB

    Write-Host "  压缩包: $zipPath ($([math]::Round($size, 2)) MB)" -ForegroundColor Green
}

# ========================================
# 主流程
# ========================================

# 1. 构建 ModuleA
$moduleAPath = "$releasePath\ModuleA"
$moduleASuccess = Build-Module -ModuleName "ModuleA" -ProjectPath "$basePath\Client\ModuleA\ModuleA.csproj" -OutputPath $moduleAPath

# 2. 构建 ModuleB
$moduleBPath = "$releasePath\ModuleB"
$moduleBSuccess = Build-Module -ModuleName "ModuleB" -ProjectPath "$basePath\Client\ModuleB\ModuleB.csproj" -OutputPath $moduleBPath

# 3. 构建 PacEngine (作为独立可执行)
$pacPath = "$releasePath\PacEngine"
$pacSuccess = Build-Module -ModuleName "PacEngine" -ProjectPath "$basePath\Client\ModuleA\ModuleA.csproj" -OutputPath $pacPath

# 4. 签名
if ($Sign) {
    Write-Host ""
    Write-Host "[签名] 开始代码签名..." -ForegroundColor Yellow

    $thumbprint = Get-Content "$certPath\thumbprint.txt" -ErrorAction SilentlyContinue
    if ($thumbprint) {
        if ($moduleASuccess) { Sign-Module -ModulePath $moduleAPath -Thumbprint $thumbprint }
        if ($moduleBSuccess) { Sign-Module -ModulePath $moduleBPath -Thumbprint $thumbprint }
        if ($pacSuccess) { Sign-Module -ModulePath $pacPath -Thumbprint $thumbprint }
    } else {
        Write-Host "  [警告] 未找到证书，请先运行 generate-cert.ps1" -ForegroundColor Red
    }
}

# 5. 打包
Write-Host ""
Write-Host "[打包] 创建压缩包..." -ForegroundColor Yellow

if ($moduleASuccess) { Package-Module -ModuleName "ModuleA" -ModulePath $moduleAPath }
if ($moduleBSuccess) { Package-Module -ModuleName "ModuleB" -ModulePath $moduleBPath }
if ($pacSuccess) { Package-Module -ModuleName "PacEngine" -ModulePath $pacPath }

# 6. 生成版本信息
Write-Host ""
Write-Host "[版本] 生成版本信息..." -ForegroundColor Yellow

$versionInfo = @{
    Version = "1.0.0"
    Author = "Kiseki"
    BuildTime = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Modules = @{
        ModuleA = @{
            Description = "通信守护进程服务"
            Path = "ModuleA.zip"
            Signed = $Sign.IsPresent
        }
        ModuleB = @{
            Description = "业务执行引擎"
            Path = "ModuleB.zip"
            Signed = $Sign.IsPresent
        }
        PacEngine = @{
            Description = "PAC代理劫持引擎"
            Path = "PacEngine.zip"
            Signed = $Sign.IsPresent
        }
    }
}

$versionInfo | ConvertTo-Json -Depth 5 | Out-File "$releasePath\version.json" -Encoding UTF8

Write-Host "  版本信息: $releasePath\version.json" -ForegroundColor Green

# 完成
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "打包完成！" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "输出目录: $releasePath" -ForegroundColor White
Write-Host ""
Write-Host "文件列表:" -ForegroundColor White
Get-ChildItem $releasePath -File | ForEach-Object {
    $size = if ($_.Extension -eq ".zip") { "$([math]::Round($_.Length / 1MB, 2)) MB" } else { "$($_.Length) bytes" }
    Write-Host "  $($_.Name) ($size)" -ForegroundColor Gray
}
Write-Host ""
