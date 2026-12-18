#Requires -Version 7.4
param(
    [Parameter(Mandatory)][ValidateSet('Save', 'Restore')][string]$Mode,
    [Parameter(Mandatory)][ValidatePattern('^[0-9]+$')][string]$BuildId,
    [string]$GameDir = $env:ONI_GAME_DIR,
    [string]$CacheFile = (Join-Path $env:RUNNER_TEMP 'oni-managed.bin')
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/utf8.ps1"
$managed = Join-Path $GameDir 'OxygenNotIncluded_Data/Managed'
$key = [Convert]::FromBase64String($env:ONI_CACHE_KEY)
if ($key.Length -ne 32) { throw 'ONI_CACHE_KEY 必须是 32 字节随机密钥的 Base64 编码。' }

# Public repositories can expose cache contents to forks. Authenticate the build ID
# and decrypt only authenticated archives. Never include SteamCMD or Steam user data.
$context = [Text.Encoding]::UTF8.GetBytes("oni-managed-v1-457140-windows-$BuildId")
$aes = [Security.Cryptography.AesGcm]::new($key, 16)
$buffer = [IO.MemoryStream]::new()
try {
    if ($Mode -eq 'Save') {
        $zip = [IO.Compression.ZipArchive]::new($buffer, 'Create', $true)
        try {
            foreach ($dll in Get-ChildItem -LiteralPath $managed -Filter '*.dll' -File) {
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $dll.FullName, $dll.Name) | Out-Null
            }
        }
        finally { $zip.Dispose() }
        $nonce = [Security.Cryptography.RandomNumberGenerator]::GetBytes(12)
        $tag = [byte[]]::new(16)
        $cipher = [byte[]]::new($buffer.Length)
        $aes.Encrypt($nonce, $buffer.ToArray(), $cipher, $tag, $context)
        $stream = [IO.File]::Create($CacheFile)
        try {
            $stream.Write($nonce, 0, $nonce.Length)
            $stream.Write($tag, 0, $tag.Length)
            $stream.Write($cipher, 0, $cipher.Length)
        }
        finally { $stream.Dispose() }
    }
    else {
        $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($CacheFile))
        try {
            $nonce = $reader.ReadBytes(12)
            $tag = $reader.ReadBytes(16)
            $cipher = $reader.ReadBytes($reader.BaseStream.Length - 28)
        }
        finally { $reader.Dispose() }
        $plain = [byte[]]::new($cipher.Length)
        $aes.Decrypt($nonce, $cipher, $tag, $plain, $context)
        $buffer.Write($plain, 0, $plain.Length)
        $buffer.Position = 0
        $zip = [IO.Compression.ZipArchive]::new($buffer, 'Read')
        try {
            [IO.Directory]::CreateDirectory($managed) | Out-Null
            foreach ($entry in $zip.Entries) {
                if ($entry.FullName -notmatch '^[^/\\:]+\.dll$') { throw '缓存中存在非程序集文件。' }
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $managed $entry.Name), $true)
            }
        }
        finally { $zip.Dispose() }
    }
}
finally {
    $buffer.Dispose()
    $aes.Dispose()
}
