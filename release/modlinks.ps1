param(
    [Parameter(Mandatory=$true)][uri]$Repository,
    [Parameter(Mandatory=$true)][uri]$Download,
    [Parameter(Mandatory=$true)][string]$Author
)
$ErrorActionPreference = 'Stop'
if ($Repository.Scheme -ne 'https' -or $Download.Scheme -ne 'https' -or [string]::IsNullOrWhiteSpace($Author)) {
    throw 'Provide a real repository, a direct HTTPS DLL URL and a non-empty author.'
}
$dll = Join-Path (Split-Path -Parent $PSScriptRoot) 'dist/PaleBar.dll'
$version = [Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString()
$sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $dll).Hash.ToLowerInvariant()
[xml]$entry = @'
<Manifest>
    <Name>PaleBar</Name>
    <Description>Boss bars for Pantheons 1-5 and their Hall of Gods arenas. Live HP, portraits and Chinese phase labels. F8 toggles, F9 repositions, F10 resizes.</Description>
    <Version />
    <Link SHA256="" />
    <Dependencies />
    <Repository />
    <Tags><Tag>Boss</Tag><Tag>Cosmetic</Tag><Tag>LLM-Assisted</Tag></Tags>
    <Authors><Author /></Authors>
</Manifest>
'@
$entry.Manifest.Version = $version
$entry.Manifest.Link.SetAttribute('SHA256',$sha)
$entry.Manifest.Link.InnerText = $Download.AbsoluteUri
$entry.Manifest.Repository = $Repository.AbsoluteUri
$entry.Manifest.Authors.Author = $Author
$entry.Save((Join-Path $PSScriptRoot 'PaleBar.manifest.xml'))
