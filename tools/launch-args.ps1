# The run settings a test script was given (as its shell's variables: PROBE=..., TF_SHOT=..., XP_...) turned into the
# game's arguments --NAME=value: the game reads no environment variable. The names: tools/launch-names.txt (made by
# tools/launch-names.sh from the code). Dot-sourced by run-hidden.ps1 and live.sh: $LaunchArgs is the list.
$names = Get-Content (Join-Path $PSScriptRoot 'launch-names.txt')
$LaunchArgs = @()
foreach ($n in $names) {
    $v = [Environment]::GetEnvironmentVariable($n)
    if ($null -ne $v -and $v -ne '') { $LaunchArgs += "--$n=$v" }
}
