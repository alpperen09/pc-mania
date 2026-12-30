param([string]$Output="PCMania.exe")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$embedded=Get-ChildItem "$PSScriptRoot\sensorlib" -Filter *.dll | ForEach-Object {"/resource:$($_.FullName),$($_.Name)"}
& "$f\csc.exe" @embedded /resource:art\silk.png,silk /resource:art\0.png,part0 /resource:art\1.png,part1 /resource:art\2.png,part2 /resource:art\3.png,part3 /r:sensorlib\LibreHardwareMonitorLib.dll /nologo /optimize+ /platform:x64 /target:winexe /win32icon:art\mania.ico "/out:$Output" /r:System.Xaml.dll /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$f\WPF\WindowsBase.dll" "/r:$f\WPF\PresentationCore.dll" "/r:$f\WPF\PresentationFramework.dll" /resource:Main.xaml,Main.xaml App.cs Bench.cs Graphics.cs Inspection.cs MemoryChecks.cs ResultFile.cs Release.cs Sensors.cs StartupAccess.cs Smart.cs Visual.cs Compare.cs Design.cs
if ($LASTEXITCODE) {throw "Build failed"}


