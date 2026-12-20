param(
    [ValidateSet('apk','prepare','smoke')][string] $Mode = 'apk',
    [string] $Editor = $env:UNITY_EDITOR
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$version = ((Get-Content 'ProjectSettings/ProjectVersion.txt' -First 1) -split ' ')[1]
if (!$Editor) { $Editor = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (!(Test-Path -LiteralPath $Editor)) { throw "Set UNITY_EDITOR to the Unity $version executable." }
New-Item -ItemType Directory -Force -Path Builds | Out-Null
$method = 'Prepare'
$extra = ''
$quit = '-quit'
if ($Mode -eq 'smoke') { $method = 'Smoke'; $extra = '-northfallSmoke'; $quit = '' }
if ($Mode -eq 'apk') { $method = 'BuildAndroid'; $extra = '-buildTarget Android' }
$log = Join-Path $PSScriptRoot "Builds\$method.log"
$arguments = "-batchmode -nographics $quit -projectPath `"$PSScriptRoot`" $extra -executeMethod Northfall.EditorTools.Factory.$method -logFile `"$log`""
$proc = Start-Process -FilePath $Editor -Wait -PassThru -ArgumentList $arguments
if ($proc.ExitCode -ne 0) { Get-Content -LiteralPath $log -Tail 100; throw "Unity exited $($proc.ExitCode)" }
if ($Mode -eq 'smoke' -and !(Select-String -LiteralPath $log -Pattern 'NORTHFALL_SMOKE_OK' -Quiet)) { throw "Smoke check incomplete, see $log" }
$output = if ($Mode -eq 'apk') {'Builds\Northfall.apk'} else {'Assets\Resources\Northfall.asset'}
if (!(Test-Path $output)) { throw "Missing $output, see $log" }
Get-Item -LiteralPath $output
