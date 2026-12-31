param([switch]$Check)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path $csc)) { throw "Missing .NET Framework x64 compiler: $csc" }
    $options = if ($Check) {
        New-Item -ItemType Directory -Force build/check | Out-Null
        @('/define:CHECK','/target:exe','/out:build/check/test.exe')
    } else {
        New-Item -ItemType Directory -Force build | Out-Null
        @('/target:winexe','/out:build/Graphite-2.13.exe')
    }
    $sources = (Get-ChildItem -LiteralPath src -Filter '*.cs').FullName
    & $csc /nologo /codepage:65001 /optimize+ /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll @options @sources
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    if ($Check) {
        & .\build\check\test.exe --map --view
        if ($LASTEXITCODE) { throw 'Check failed' }
    }
} finally {
    Pop-Location
}
