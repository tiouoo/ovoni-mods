[CmdletBinding()]
param(
    [string]$Mod
)

$arguments = @{ Clean = $true }
if ($Mod) {
    $arguments.Mod = $Mod
}

& (Join-Path $PSScriptRoot 'build.ps1') @arguments
exit $LASTEXITCODE
