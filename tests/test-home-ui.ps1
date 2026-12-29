param([switch]$Live)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=Join-Path $root 'artifacts'
[void][IO.Directory]::CreateDirectory($out)
$src = @(Get-ChildItem (Join-Path $root 'gui') -Filter '*.cs' | ForEach-Object {$_.FullName})
$src += Join-Path $PSScriptRoot 'HomeUiTests.cs'
$exe=Join-Path $root ('Open365-HomeTest-'+[guid]::NewGuid().ToString('N')+'.exe')
$old=$env:OPEN365_UI_SCALE
try {
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:Open365.ManagerForm "/out:$exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll @src
    if ($LASTEXITCODE) {throw 'compile failed'}
    foreach ($scale in '1','1.5') {
        $env:OPEN365_UI_SCALE=$scale
        & $exe "$out\home-$scale"
        if ($LASTEXITCODE) {throw "layout failed $scale"}
    }
    if ($Live) {
        $env:OPEN365_UI_SCALE='1'
        & $exe "$out\home" live
        if ($LASTEXITCODE) {throw 'live check failed'}
    }
} finally {
    $env:OPEN365_UI_SCALE=$old
    Remove-Item -LiteralPath $exe -Force -ErrorAction SilentlyContinue
}
