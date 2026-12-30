$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$target=Join-Path $env:TEMP ("PCManiaChecks-"+[Guid]::NewGuid().ToString()+".exe")
try {
    $embedded=Get-ChildItem "$PSScriptRoot\sensorlib" -Filter *.dll | ForEach-Object {"/resource:$($_.FullName),$($_.Name)"}
& "$f\csc.exe" @embedded /r:sensorlib\LibreHardwareMonitorLib.dll /nologo /optimize+ /platform:x64 "/out:$target" /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll Checks.cs Graphics.cs Bench.cs Inspection.cs MemoryChecks.cs ResultFile.cs Release.cs Sensors.cs StartupAccess.cs Smart.cs Visual.cs
    if ($LASTEXITCODE) {throw "Build failed"}
    & $target
    if ($LASTEXITCODE) {throw "Checks failed"}
} finally {
    if (Test-Path -LiteralPath $target) {Remove-Item -LiteralPath $target}
}

