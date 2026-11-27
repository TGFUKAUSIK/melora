$root = "C:\Users\kausi\Downloads\testing\melora-repo\src"
$files = Get-ChildItem -LiteralPath $root -Recurse -Filter *.cs
foreach ($f in $files) {
    $t = [System.IO.File]::ReadAllText($f.FullName)
    $orig = $t
    $t = $t -replace '_NeedleSettings', '_MeloraSettings'
    $t = $t -replace '_NeedleRelease', '_MeloraRelease'
    $t = $t -replace 'Create_NeedleSettings', 'Create_MeloraSettings'
    $t = $t -replace 'Create_NeedleRelease', 'Create_MeloraRelease'
    $t = $t -replace 'NeedleReleasePropInit', 'MeloraReleasePropInit'
    $t = $t -replace 'NeedleReleaseSerializeHandler', 'MeloraReleaseSerializeHandler'
    $t = $t -replace 'NeedleReleaseCtorParamInit', 'MeloraReleaseCtorParamInit'
    $t = $t -replace '\bIsNeedle\b', 'IsMelora'
    $t = $t -replace '\bCountNeedle\b', 'CountMelora'
    $t = $t -replace '\bonNeedleLock\b', 'onMeloraLock'
    $t = $t -replace '\boverNeedleLock\b', 'overMeloraLock'
    $t = $t -replace 'Menu\.LockWithNeedle', 'Menu.LockWithMelora'
    $t = $t -replace 'needlemac\.com has no update feed', 'the update feed has none for Windows yet'
    if ($t -ne $orig) {
        [System.IO.File]::WriteAllText($f.FullName, $t, (New-Object System.Text.UTF8Encoding($false)))
    }
}
"pass3 done"
