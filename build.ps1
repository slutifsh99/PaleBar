param(
    [Parameter(Mandatory=$true)][string]$Managed,
    [string]$Portraits,
    [string]$BuildDir = (Join-Path $PSScriptRoot 'build')
)
$ErrorActionPreference = 'Stop'
$managedPath = (Resolve-Path -LiteralPath $Managed).Path
New-Item -ItemType Directory -Force -Path $BuildDir | Out-Null
$buildPath = (Resolve-Path -LiteralPath $BuildDir).Path
$compiler = (Get-ChildItem -Path "$env:ProgramFiles/dotnet/sdk/*/Roslyn/bincore/csc.dll" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
if (!$compiler) {throw 'Install the .NET SDK first.'}
if ($Portraits) {
    $fw="$env:SystemRoot/Microsoft.NET/Framework64/v4.0.30319"
    dotnet "$compiler" -nologo -nostdlib+ -target:exe -optimize+ "-out:$buildPath/Atlas.exe" "-r:$fw/mscorlib.dll" "-r:$fw/System.dll" "-r:$fw/System.Core.dll" "-r:$fw/System.Drawing.dll" "$PSScriptRoot/tools/Atlas.cs"
    if ($LASTEXITCODE) {throw 'Atlas compiler build failed'}
    & "$buildPath/Atlas.exe" (Resolve-Path -LiteralPath $Portraits).Path $buildPath
    if ($LASTEXITCODE) {throw 'HUD creation failed'}
} else {
    Copy-Item -Path "$PSScriptRoot/art/Atlas.*" -Destination $buildPath
}
$libs = @('mscorlib','System.Core','System','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','PlayMaker') |
    ForEach-Object {"$managedPath/$_.dll"}
$libs += @(Get-ChildItem -Path "$managedPath/UnityEngine*.dll" | ForEach-Object {$_.FullName})
$refs = $libs | Sort-Object -Unique | ForEach-Object {"-r:$_"}
$files = (Get-ChildItem "$PSScriptRoot/src/*.cs" | Sort-Object Name).FullName
dotnet "$compiler" -nologo -langversion:latest -deterministic+ -target:library -optimize+ -nostdlib+ "-out:$buildPath/PaleBar.dll" "-resource:$buildPath/Atlas.png,PaleBar.Atlas.png" "-resource:$buildPath/Atlas.tsv,PaleBar.Atlas.tsv" $refs $files
if ($LASTEXITCODE) {throw 'Build failed. Check the path to Managed with Modding API installed.'}
Get-Item -LiteralPath "$buildPath/PaleBar.dll" | Select-Object FullName, Length
