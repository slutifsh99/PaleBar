param([string]$Trace)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $PSScriptRoot
$out = Join-Path $base 'build'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$csc = (Get-ChildItem "$env:ProgramFiles/dotnet/sdk/*/Roslyn/bincore/csc.dll" | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
$fw = "$env:SystemRoot/Microsoft.NET/Framework64/v4.0.30319"
dotnet "$csc" -nologo -nostdlib+ -target:exe -optimize+ "-out:$out/Checks.exe" "-r:$fw/mscorlib.dll" "-r:$fw/System.dll" "-r:$fw/System.Core.dll" "$base/src/Encounter.cs" "$PSScriptRoot/TraceCheck.cs" "$PSScriptRoot/Checks.cs"
if ($LASTEXITCODE) {throw 'Could not compile the checks'}
if ($Trace) { & "$out/Checks.exe" "$PSScriptRoot/Arenas.tsv" $Trace } else { & "$out/Checks.exe" "$PSScriptRoot/Arenas.tsv" }
if ($LASTEXITCODE) {throw 'Encounter test failed'}
