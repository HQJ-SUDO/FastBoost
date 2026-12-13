# FastBoost 一键编译脚本
# 使用 Windows 自带的 csc.exe，无需安装 Visual Studio 或 .NET SDK
# 用法：在仓库根目录执行  .\build.ps1

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$srcDir = Join-Path $root "src"
$outDir = Join-Path $root "发布"

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "找不到 csc.exe，请确认已安装 .NET Framework 4.x" }

New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$sources = Get-ChildItem (Join-Path $srcDir "*.cs") | ForEach-Object { $_.FullName }
$cscArgs = @(
  "/nologo", "/target:winexe", "/platform:anycpu", "/optimize+", "/codepage:65001",
  ("/win32icon:" + (Join-Path $srcDir "app.ico")),
  ("/win32manifest:" + (Join-Path $srcDir "app.manifest")),
  ("/out:" + (Join-Path $outDir "FastBoost.exe"))
) + $sources

& $csc @cscArgs
if (-not (Test-Path (Join-Path $outDir "FastBoost.exe"))) { throw "编译失败" }

Copy-Item (Join-Path $srcDir "app.ico") (Join-Path $outDir "app.ico") -Force

# 帧数测试所需组件（可选）
$pm = Join-Path $root "tools\PresentMon.exe"
if (Test-Path $pm) {
  Copy-Item $pm (Join-Path $outDir "PresentMon.exe") -Force
  Write-Host "已附带 PresentMon.exe（帧数测试可用）"
} else {
  Write-Host "未找到 tools\PresentMon.exe —— 加速功能可用，帧数测试不可用"
}

Write-Host ("编译完成: " + (Join-Path $outDir "FastBoost.exe"))
