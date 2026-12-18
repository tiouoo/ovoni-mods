# Dot-source before capturing native output. Console encoding is shared by parallel runspaces.
$OutputEncoding = [Text.UTF8Encoding]::new($false)
if ([Console]::OutputEncoding.CodePage -ne 65001) {
    [Console]::OutputEncoding = $OutputEncoding
}
