param([Parameter(Mandatory=$true)][string]$Managed)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
& "$root/build.ps1" -Managed $Managed
& "$root/tests/check.ps1"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $out | Out-Null
Copy-Item -LiteralPath "$root/build/PaleBar.dll" -Destination $out -Force
function Write-PaleBarArchive([string]$OutputName,[System.Collections.IDictionary]$Files) {
    $path = Join-Path $out $OutputName
    $part = "$path.$([guid]::NewGuid().ToString('N')).tmp"
    $zip = [IO.Compression.ZipFile]::Open($part,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $Files.GetEnumerator()) {
            $source = Join-Path $root $item.Value
            $entry = $zip.CreateEntry($item.Key,[IO.Compression.CompressionLevel]::Optimal)
            # Pin ZIP metadata so rebuilding on another machine is reproducible.
            $entry.LastWriteTime = [DateTimeOffset]::new(1980,1,1,0,0,0,[TimeSpan]::Zero)
            $writer = $entry.Open()
            try {
                $reader = [IO.File]::OpenRead($source)
                try { $reader.CopyTo($writer) } finally { $reader.Dispose() }
            } finally { $writer.Dispose() }
        }
    } finally { $zip.Dispose() }
    $zip = [IO.Compression.ZipFile]::OpenRead($part)
    try {
        if ($zip.Entries.Count -ne $Files.Count) {throw 'Wrong file count'}
        foreach ($entry in $zip.Entries) {
            $stream = $entry.Open()
            try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
            finally { $stream.Dispose() }
            $source = Join-Path $root $Files[$entry.FullName]
            if ($hash -ne (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash) {throw 'Incorrect ZIP content'}
        }
    } finally { $zip.Dispose() }
    if ([IO.File]::Exists($path)) { [IO.File]::Replace($part,$path,[System.Management.Automation.Language.NullString]::Value) }
    else { [IO.File]::Move($part,$path) }
}
$player = [ordered]@{'PaleBar/PaleBar.dll'='build/PaleBar.dll';'PaleBar/README.md'='README.md'}
$code = [ordered]@{}
$code['tests/Arenas.tsv'] = 'tests/Arenas.tsv'
foreach($name in @('README.md','build.ps1','pack.ps1','art/Atlas.png','art/Atlas.tsv','tools/Atlas.cs','src/Version.cs','src/Artwork.cs','src/PaleBar.cs','src/Encounter.cs','tests/README.md','tests/Checks.cs','tests/TraceCheck.cs','tests/check.ps1','release/modlinks.ps1')) {
    $code[$name] = $name
}
Write-PaleBarArchive 'PaleBar-v1.0.0.zip' $player
Write-PaleBarArchive 'PaleBar-v1.0.0-source.zip' $code
$files = @('PaleBar.dll','PaleBar-v1.0.0.zip','PaleBar-v1.0.0-source.zip')
$files | ForEach-Object { (Get-FileHash -LiteralPath (Join-Path $out $_) -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $_ } |
    Set-Content -LiteralPath "$out/SHA256SUMS.txt" -Encoding ASCII
Get-Content -LiteralPath "$out/SHA256SUMS.txt"
