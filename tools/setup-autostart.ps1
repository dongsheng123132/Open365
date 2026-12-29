# Create a logon scheduled task so Open365 tray auto-starts elevated (no UAC at logon).
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'Open365.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build Open365.exe first.' }
$log = Join-Path $root '.tmp-task.log'
$out = schtasks.exe /Create /TN 'Open365Tray' /TR "`"$exe`" --tray" /SC ONLOGON /RL HIGHEST /F 2>&1
$verify = schtasks.exe /Query /TN 'Open365Tray' /FO LIST 2>&1
Set-Content -Path $log -Value (@($out) + '----VERIFY----' + @($verify)) -Encoding UTF8
