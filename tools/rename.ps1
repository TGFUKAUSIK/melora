param()
$root = "C:\Users\kausi\Downloads\testing\melora-repo\src"
$files = Get-ChildItem -LiteralPath $root -Recurse -Filter *.cs
foreach ($f in $files) {
    $t = [System.IO.File]::ReadAllText($f.FullName)
    $orig = $t
    $t = $t -replace '\bNeedle\.Strings\.en-US\\', 'Melora.Strings.en-US\'
    $t = $t -replace '\bnamespace Needle\b', 'namespace Melora'
    $t = $t -replace '\bnamespace Needle\.([\w\.]+)', 'namespace Melora.$1'
    $t = $t -replace '\busing Needle\.([\w\.]+)', 'using Melora.$1'
    $t = $t -replace '\bglobal::Needle\.', 'global::Melora.'
    $t = $t -replace '\bNeedle\.(App|Core|Platform|Rendering|Ui|Identity|Data|Release|ScreenSaver|Lock|Strings)\b', 'Melora.$1'
    $t = $t -replace '"Needle\.([\w\.]+)"', '"Melora.$1"'
    $t = $t -replace '\bNeedle\.Tray\b', 'Melora.Tray'
    $t = $t -replace '\bNeedle\.Data\b', 'Melora.Data'
    $t = $t -replace '\bNeedle\.Setting', 'Melora.Setting'
    # bare identifiers
    $t = $t -replace '\bNeedleUi\b', 'MeloraUi'
    $t = $t -replace '\bNeedleScreenSaver\b', 'MeloraScreenSaver'
    $t = $t -replace '\bNeedleLock\b', 'MeloraLock'
    $t = $t -replace '\bNeedleRelease\b', 'MeloraRelease'
    $t = $t -replace '\bNeedleIdentity\b', 'MeloraIdentity'
    $t = $t -replace '\bNeedleSettings\b', 'MeloraSettings'
    $t = $t -replace '\bNeedleParts\b', 'MeloraParts'
    $t = $t -replace '\bNeedleRun\b', 'MeloraRun'
    $t = $t -replace '\bNeedleData\b', 'MeloraData'
    $t = $t -replace '\bNeedleRun\b', 'MeloraRun'
    $t = $t -replace '\bNeedleUpdate', 'MeloraUpdate'
    $t = $t -replace '\bNeedle\.Updates\b', 'Melora.Updates'
    $t = $t -replace '\bNeedle\.Update\b', 'Melora.Update'
    $t = $t -replace '\bNeedle\.Live\b', 'Melora.Live'
    $t = $t -replace '\bNeedle\.Ipc\b', 'Melora.Ipc'
    $t = $t -replace '\bNeedle\.Media\b', 'Melora.Media'
    $t = $t -replace '\bNeedle\.Island\b', 'Melora.Island'
    $t = $t -replace '\bNeedle\.Keys\b', 'Melora.Keys'
    $t = $t -replace '\bNeedle\.Lyrics\b', 'Melora.Lyrics'
    $t = $t -replace '\bNeedle\.Glow\b', 'Melora.Glow'
    $t = $t -replace '\bNeedle\.Diary\b', 'Melora.Diary'
    $t = $t -replace '\bNeedle\.Display', 'Melora.Display'
    $t = $t -replace '\bNeedle\.Launch\b', 'Melora.Launch'
    $t = $t -replace '\bNeedle\.Mirror\b', 'Melora.Mirror'
    $t = $t -replace '\bNeedle\.Symbols\b', 'Melora.Symbols'
    $t = $t -replace '\bNeedle\.Storage\b', 'Melora.Storage'
    $t = $t -replace '\bNeedle\.Taskbar\b', 'Melora.Taskbar'
    $t = $t -replace '\bNeedle\.Weather\b', 'Melora.Weather'
    $t = $t -replace '\bNeedle\.Animation\b', 'Melora.Animation'
    $t = $t -replace '\bNeedle\.Audio\b', 'Melora.Audio'
    $t = $t -replace '\bNeedle\.Desktop\b', 'Melora.Desktop'
    $t = $t -replace '\bNeedle\.Diagnostics\b', 'Melora.Diagnostics'
    $t = $t -replace '\bNeedle\.Hardware\b', 'Melora.Hardware'
    $t = $t -replace '\bNeedle\.Headphones\b', 'Melora.Headphones'
    $t = $t -replace '\bNeedle\.Imaging\b', 'Melora.Imaging'
    $t = $t -replace '\bNeedle\.Localization\b', 'Melora.Localization'
    $t = $t -replace '\bNeedle\.ScreenSaver\b', 'Melora.ScreenSaver'
    $t = $t -replace '\bNeedle\.Preview\b', 'Melora.Preview'
    $t = $t -replace '\bNeedle\.Screensaver\b', 'Melora.Screensaver'
    # remaining qualified Needle.X references and plain Needle word
    $t = $t -replace '\bNeedle\.', 'Melora.'
    $t = $t -replace '"Needle"', '"Melora"'
    $t = $t -replace '\bNeedle\b(?!Ui|Lock|Data|Release|Settings|Parts|Run|Identity|ScreenSaver)', 'Melora'
    if ($t -ne $orig) {
        [System.IO.File]::WriteAllText($f.FullName, $t, (New-Object System.Text.UTF8Encoding($false)))
    }
}
# rename directories Needle* under src
Get-ChildItem -LiteralPath $root -Recurse -Directory | Where-Object { $_.Name -eq 'Needle' } | ForEach-Object {
    $new = Join-Path $_.Parent.FullName 'Melora'
    if (Test-Path $new) { Remove-Item -LiteralPath $new -Recurse -Force -ErrorAction SilentlyContinue }
    Rename-Item -LiteralPath $_.FullName -NewName 'Melora' -Force
}
Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object { $_.Name -like '*Needle*' } | ForEach-Object {
    Rename-Item -LiteralPath $_.FullName -NewName ($_.Name -replace 'Needle','Melora') -Force
}
"rename done: $((Get-ChildItem -LiteralPath $root -Recurse -Filter *.cs | Measure-Object).Count) files"
