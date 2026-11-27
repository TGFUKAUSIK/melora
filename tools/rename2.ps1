$root = "C:\Users\kausi\Downloads\testing\melora-repo\src"
$files = Get-ChildItem -LiteralPath $root -Recurse -Filter *.cs
foreach ($f in $files) {
    $t = [System.IO.File]::ReadAllText($f.FullName)
    $orig = $t
    # variable/identifiers: needleSettings, needleLock, byNeedle, NeedleFolders
    $t = $t -replace '\bneedleSettings', 'meloraSettings'
    $t = $t -replace '\bneedleLock', 'meloraLock'
    $t = $t -replace '\bNeedleFolders', 'MeloraFolders'
    $t = $t -replace '\bbyNeedle\b', 'byMelora'
    $t = $t -replace '\bNeedleLock', 'MeloraLock'
    # settings keys (serialized JSON keys — keep semantics, rename)
    $t = $t -replace '"NeedleLockHotkey"', '"MeloraLockHotkey"'
    $t = $t -replace '"NeedleLockIdle"', '"MeloraLockIdle"'
    # emails / domains
    $t = $t -replace 'needleofcial@gmail\.com', 'melora@melora.app'
    $t = $t -replace 'https://needlemac\.com[^"]*', 'https://melora.app'
    if ($t -ne $orig) {
        [System.IO.File]::WriteAllText($f.FullName, $t, (New-Object System.Text.UTF8Encoding($false)))
    }
}
"pass2 done"
