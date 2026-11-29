param(
    [string]$IsccPath = ''
)

$ErrorActionPreference = 'Stop'
$installerDir = $PSScriptRoot
$projectDir = Split-Path -Parent $installerDir
$projectFile = Join-Path $projectDir 'MyMediaWallpaper.csproj'
$publishDir = Join-Path $installerDir ('artifacts\publish-' + [guid]::NewGuid().ToString('N'))
$installerScript = Join-Path $installerDir 'MyMediaWallpaper.iss'

if ([string]::IsNullOrWhiteSpace($IsccPath)) {
    $compiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($compiler) { $IsccPath = $compiler.Source }
    else {
        $candidates = @(
            (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
            (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe')
        )
        $IsccPath = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }
}
if (-not $IsccPath -or -not (Test-Path -LiteralPath $IsccPath -PathType Leaf)) {
    throw 'Inno Setup compiler ISCC.exe not found. Supply -IsccPath.'
}

& dotnet publish $projectFile -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

& $IsccPath ("/DSourceDir=$publishDir") $installerScript
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }
Write-Host "Installer: $(Join-Path $installerDir 'artifacts\dist')"
