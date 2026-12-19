param([Parameter(Mandatory)][DateTimeOffset]$BuildTime)

$epoch = [DateTimeOffset]::ParseExact('2026-12-12T00:00:00+08:00', 'yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
$elapsed = $BuildTime - $epoch
if ($elapsed.Ticks -lt 0) {
    throw 'BuildTime must be on or after 2026-12-12T00:00:00+08:00.'
}
if ($elapsed.Days -gt 65534) {
    throw 'The rolling version exceeds the .NET assembly version limit.'
}
'0.{0}.{1}.{2}' -f $elapsed.Days, $elapsed.Hours, $elapsed.Minutes
