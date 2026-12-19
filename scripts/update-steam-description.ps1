#Requires -Version 7.3

[CmdletBinding(DefaultParameterSetName = 'Single')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Single')][string]$Mod,
    [Parameter(Mandatory, ParameterSetName = 'Batch')][switch]$All,
    [string]$GameDir = $env:ONI_GAME_DIR,
    [switch]$Publish
)

& "$PSScriptRoot/publish-steam.ps1" @PSBoundParameters -DescriptionOnly
