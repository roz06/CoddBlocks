$ErrorActionPreference = "Stop"

$msbuild = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (Test-Path $msbuild) {
    & $msbuild "$PSScriptRoot\CoddBlock.csproj" /p:Configuration=Release /nologo /v:minimal
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Write-Host "Built: $PSScriptRoot\bin\Release\CoddBlock.exe"
} elseif (Test-Path $csc) {
    New-Item -ItemType Directory -Force -Path "$PSScriptRoot\bin\Release" | Out-Null
    & $csc /target:winexe /optimize+ /out:"$PSScriptRoot\bin\Release\CoddBlock.exe" `
        /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
        "$PSScriptRoot\src\*.cs"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Write-Host "Built: $PSScriptRoot\bin\Release\CoddBlock.exe"
} else {
    throw "Neither MSBuild.exe nor csc.exe was found in .NET Framework v4.0.30319."
}
