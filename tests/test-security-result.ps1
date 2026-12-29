# 仅在子进程模拟 Windows API，不更改安全配置。
param([string]$Case)
$ErrorActionPreference='Stop'
if ($Case) {
    function Get-MpComputerStatus { [pscustomobject]@{
        RealTimeProtectionEnabled=$true; AntivirusEnabled=$true; AntivirusSignatureAge=1
    } }
    function Get-NetFirewallProfile {
        foreach ($n in 'Domain','Private','Public') {
            if ($Case -eq 'missing' -and $n -eq 'Domain') {continue}
            [pscustomobject]@{Name=$n; Enabled=($Case -ne 'noeffect')}
        }
    }
    function Get-Service { [pscustomobject]@{Status='Running'} }
    function Get-CimInstance { [pscustomobject]@{StartMode='Manual'} }
    function Set-NetFirewallProfile { }
    function Start-MpScan { throw 'demo-scan-failure' }
    $action = switch ($Case) { 'scan' {'scan'} 'noeffect' {'enable-firewall'} default {'check'} }
    & "$PSScriptRoot\..\engine\security.ps1" $action -Json
    exit $LASTEXITCODE
}
foreach ($name in 'normal','missing','noeffect','scan') {
    $raw = & powershell -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -Case $name
    $code = $LASTEXITCODE
    $r = $raw | ConvertFrom-Json
    $ok = switch ($name) {
        'normal'  { $code -eq 0 -and $r.firewall.all_on -and $r.problems.Count -eq 0 }
        'missing' { $code -eq 0 -and !$r.firewall.available -and $r.problems.Count -gt 0 }
        'noeffect' { $code -eq 1 -and $r.ok -eq $false -and $r.error -match '复查未通过' }
        'scan' { $code -eq 1 -and $r.ok -eq $false -and $r.error -eq 'demo-scan-failure' }
    }
    if (!$ok) { throw "case $name failed ($code) $raw" }
    Write-Host "[PASS] $name"
}
