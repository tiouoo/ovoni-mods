param([string]$GameDir)

if ($GameDir) { return $GameDir }

# Match Directory.Build.props. Read only the game path, without evaluating shell expressions.
$file = Join-Path $PSScriptRoot '../.env'
if (Test-Path -LiteralPath $file -PathType Leaf) {
    $pattern = '(?m)^[ \t]*ONI_GAME_DIR[ \t]*=[ \t]*[\x22\x27]?([^\r\n]*?)[\x22\x27]?[ \t]*\r?$'
    $value = [regex]::Match([IO.File]::ReadAllText($file), $pattern).Groups[1].Value
    if ($value) { return $value }
}
if ($env:ONI_GAME_DIR) { return $env:ONI_GAME_DIR }
throw 'Set ONI_GAME_DIR in the repository .env or environment, or pass -GameDir.'
