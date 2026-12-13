[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path $compiler)) { throw 'Requires the .NET Framework 4.x C# compiler on 64-bit Windows.' }
    New-Item build -ItemType Directory -Force | Out-Null
    $common=@('/nologo','/codepage:65001','/optimize+','/r:System.Web.Extensions.dll')
    & $compiler @common /target:winexe /win32icon:assets\DuetOrb.ico /out:build\Board.exe src\*.cs
    if ($LASTEXITCODE) { throw 'Build failed' }
    if ($Test) {
        & $compiler @common /target:exe /main:TestBall /out:build\TestBall.exe src\*.cs tests\TestBall.cs
        if ($LASTEXITCODE) { throw 'Test build failed' }
        Set-Location build
        & .\TestBall.exe
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
} finally { Pop-Location }
