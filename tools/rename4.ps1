$root = "C:\Users\kausi\Downloads\testing\melora-repo\src"
$files = Get-ChildItem -LiteralPath $root -Recurse -Filter *.cs
foreach ($f in $files) {
    $t = [System.IO.File]::ReadAllText($f.FullName)
    $orig = $t
    $t = $t -replace '\bNeedleId\b', 'MeloraId'
    $t = $t -replace '\bShowNeedle\b', 'ShowMelora'
    $t = $t -replace '\bNeedleContext\b', 'MeloraContext'
    $t = $t -replace 'NeedleMac\.Melora', 'Melora.App'
    $t = $t -replace 'NEEDLE_RESOURCES', 'MELORA_RESOURCES'
    $t = $t -replace 'Needle_Ui_', 'Melora_Ui_'
    $t = $t -replace 'NeedleUiVtableClasses', 'MeloraUiVtableClasses'
    $t = $t -replace 'NeedleUiGenericHelpers', 'MeloraUiGenericHelpers'
    $t = $t -replace '\bSentToNeedle\b', 'SentToMelora'
    $t = $t -replace '\bVolumeChangedByNeedle\b', 'VolumeChangedByMelora'
    if ($t -ne $orig) {
        [System.IO.File]::WriteAllText($f.FullName, $t, (New-Object System.Text.UTF8Encoding($false)))
    }
}
# rename XamlTypeInfo folders + files
Get-ChildItem -LiteralPath $root -Recurse -Directory | Where-Object { $_.Name -like '*Needle*' } | ForEach-Object {
    Rename-Item -LiteralPath $_.FullName -NewName ($_.Name -replace 'Needle','Melora') -Force
}
Get-ChildItem -LiteralPath $root -Recurse -File -Filter *.cs | Where-Object { $_.Name -like '*Needle*' } | ForEach-Object {
    Rename-Item -LiteralPath $_.FullName -NewName ($_.Name -replace 'Needle','Melora') -Force
}
"pass4 done"
