# Used by run.ps1 inside the disposable better-wires fixture with a mock Steam API.
param([Parameter(Mandatory)][string]$Sandbox)
$ErrorActionPreference = 'Stop'
if (!(Test-Path "$Sandbox/scripts/steam-api.ps1") -or (Test-Path "$Sandbox/.git")) { throw 'Expected an isolated test fixture.' }
$entry = "$Sandbox/scripts/publish-all.ps1"
$remote = "$Sandbox/dist/origin.git"
$cache = "$Sandbox/dist/publish-cache/better-wires"
$callsFile = "$Sandbox/calls"
$repo = 'example/fixture'

# Only Git operations on the disposable local repository reach the real Git executable.
function git {
    if ($args[0] -eq 'remote') { return "https://github.com/$repo.git" }
    if ($args[0] -eq 'ls-remote') { return }
    & git.exe @args
    $global:LASTEXITCODE = $LASTEXITCODE
}
function gh {
    $global:LASTEXITCODE = 0
    switch -Wildcard ($args -join ' ') {
        'auth status *' { return }
        'api repos/* --jq .full_name' { return $repo }
        'api repos/*/releases?per_page=*' { return }
        'api repos/*/contents/changelog.md?ref=changelog' {
            return @{ sha = 'abc'; content = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("## 发布记录`n")) } | ConvertTo-Json
        }
        'release create *' {
            if (!(Test-Path $callsFile)) { throw 'Expected Steam submission before GitHub' }
            $zip, $label = $args[-1] -split '#'
            @{ name = 'better-wires.zip'; label = $label; digest = "sha256:$((Get-FileHash $zip).Hash)"; state = 'uploaded' } |
                ConvertTo-Json | Set-Content "$Sandbox/dist/asset.json"
            return
        }
        'release view *' {
            return @{ isDraft = $true; databaseId = 123; assets = @((Get-Content "$Sandbox/dist/asset.json" -Raw | ConvertFrom-Json)) } |
                ConvertTo-Json -Depth 4
        }
        'api --method PATCH *' { return 'test' }
        'api --method PUT *' { Add-Content $callsFile 'archive'; return }
        default { throw "Unexpected gh call: $args" }
    }
}

git init -q --bare $remote
git -C $Sandbox init -q -b main
git -C $Sandbox remote add origin $remote
Set-Content "$Sandbox/.gitignore" -Value 'dist/', 'bin/', 'obj/', '.env', 'calls'
git -C $Sandbox add .
git -C $Sandbox -c user.name=Test -c user.email=test@example.com -c commit.gpgsign=false commit -qm first
git -C $Sandbox push -q origin HEAD
git -C $Sandbox -c user.name=Test -c user.email=test@example.com -c commit.gpgsign=false commit --allow-empty -qm second
try { & $entry -Publish; throw 'Expected unpushed commit to stop publication' }
catch { if ($_.Exception.Message -notlike '*git push origin HEAD*') { throw } }
if ((Test-Path $cache) -or (Test-Path $callsFile)) { throw 'Unpushed commit reached build or upload' }
git -C $Sandbox push -q origin HEAD
& $entry -Create
if ((Test-Path $callsFile) -or !(Test-Path "$cache/README.md")) { throw 'Invalid combined preview' }
$dll = Get-Item "$cache/OvoniBetterWires.dll"
$time = $dll.LastWriteTimeUtc
& $entry -Create -Publish
if ((Get-Item $dll.FullName).LastWriteTimeUtc -ne $time -or (Get-Content $callsFile -Tail 1) -ne 'archive') {
    throw 'Expected cached build and both submissions'
}
Set-Content "$cache/README.md" 'damaged'
& $entry
if ((Get-Content "$cache/README.md" -Raw) -cne (Get-Content "$Sandbox/src/Mods/better-wires/README.md" -Raw)) {
    throw 'Damaged cache was reused'
}
Write-Host 'Combined publishing tests passed.'
