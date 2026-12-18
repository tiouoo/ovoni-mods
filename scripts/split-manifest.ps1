param(
    [Parameter(Mandatory)][string]$Source,
    [Parameter(Mandatory)][string]$OutputDir
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/utf8.ps1"
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$documents = [IO.File]::ReadAllText($Source, $utf8) -split '(?m)^---[ \t]*\r?$\n?'
if ($documents.Count -ne 2 -or $documents[0] -notmatch '(?m)^staticID:' -or $documents[1] -notmatch '(?m)^version:') {
    throw "Expected a mod header and version information separated by a single --- line in '$Source'."
}

# Klei treats a UTF-8 BOM as part of the first key.
[IO.File]::WriteAllText((Join-Path $OutputDir 'mod.yaml'), $documents[0], $utf8)
[IO.File]::WriteAllText((Join-Path $OutputDir 'mod_info.yaml'), $documents[1], $utf8)
