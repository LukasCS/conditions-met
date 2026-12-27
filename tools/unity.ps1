<#
Everything that needs Unity. Waits for its turn (one Unity for this game at a time), has a time limit,
and stops only the Unity process that it started itself. No window, no sound.

  pwsh tools/unity.ps1 -Task Edit -Module Battle    edit mode tests of ONE package. Use this while others work:
                                                    it runs in a copy of the project (artifacts/iso/game). Packages that do
                                                    not compile in this moment are replaced there by their last good version.
  pwsh tools/unity.ps1 -Task Play -Module App       play tests in the same copy
  pwsh tools/unity.ps1 -Task Edit | Play            all tests, in the real project
  pwsh tools/unity.ps1 -Task Setup | Build | Smoke  settings and TextMeshPro files | Windows build | start the build without a window
  pwsh tools/unity.ps1 -Task Script                 plays tools/full_story.txt in the build, without a window and without sound;
                                                    pictures go to artifacts/shots/built-*.png
  pwsh tools/unity.ps1 -Task Campaign               the same with tools/campaign_1.txt, then a second start of the build with tools/campaign_2.txt:
                                                    saved in the middle of a war, closed, gone on, won; then a look into all eight missions
  pwsh tools/unity.ps1 -Task All                    Core, Setup, Edit, Play, Build, one line of result for each

  -Filter Name       only tests with this name (Unity's -testFilter: full name or regular expression)
  -WaitMinutes 60    how long to wait for the turn. Exit code 75 = no turn in this time

Logs and results: artifacts/<task>.log and .xml, with a module artifacts/<task>-<module>.log and .xml.
Pictures of tests: artifacts/shots/. Exit code 0 = good.
A turn can take longer than ten minutes when there is a queue: run it in the background and read the output later.
#>
param(
    [Parameter(Mandatory)][ValidateSet('Setup', 'Edit', 'Play', 'Build', 'Smoke', 'Script', 'Campaign', 'All')][string]$Task,
    [ValidateSet('', 'Core', 'Missions', 'Save', 'Player', 'World', 'Story', 'Battle', 'Art', 'Audio', 'App')][string]$Module = '',
    [string]$Filter = '',
    [int]$WaitMinutes = 60
)
. "$PSScriptRoot/lib.ps1"
New-Item -ItemType Directory -Force $Artifacts | Out-Null
$env:CM_ARTIFACTS = $Artifacts
$TurnFile = Join-Path $Artifacts 'unity-turn.json'
$IsoGame = Join-Path $Artifacts 'iso/game'

# Our Unity and the helpers it started, but never the licence program or the Hub, which other Unity projects may share.
function Stop-OwnUnity([int]$Id) {
    $all = Get-CimInstance Win32_Process
    $stack = @($Id); $ids = @()
    while ($stack.Count) {
        $now = $stack[0]; $stack = @($stack | Select-Object -Skip 1); $ids += $now
        $stack += @($all | Where-Object { $_.ParentProcessId -eq $now -and $_.Name -notlike 'Unity.Licensing*' -and $_.Name -notlike 'Unity Hub*' } | ForEach-Object { [int]$_.ProcessId })
    }
    foreach ($i in $ids) { Stop-Process -Id $i -Force -ErrorAction Ignore }
}

# If an earlier unity.ps1 was stopped from outside, its Unity may still run. It was started by this tool, so it may be stopped.
function Clear-OldTurn {
    if (-not (Test-Path $TurnFile)) { return }
    $old = Get-Content $TurnFile -Raw | ConvertFrom-Json
    $p = Get-Process -Id $old.Unity -ErrorAction Ignore
    if ($p -and $p.ProcessName -eq 'Unity' -and $p.StartTime.Ticks -eq $old.Start) {
        $left = [int](([datetime]$old.Until) - (Get-Date)).TotalSeconds
        Write-Host "A Unity of an earlier, stopped call still runs (process $($old.Unity)). Waiting for it, at most $([Math]::Max(0, $left)) s."
        if ($left -le 0 -or -not $p.WaitForExit($left * 1000)) { Stop-OwnUnity $old.Unity }
    }
    Remove-Item $TurnFile -ErrorAction Ignore
}

function Invoke-Unity([string]$Name, [string]$Project, [string]$Arguments, [int]$Minutes, [string]$Result = '') {
    $log = Join-Path $Artifacts "$Name.log"
    Remove-Item $log -ErrorAction Ignore
    $line = "-batchmode -projectPath `"$Project`" $Arguments -logFile `"$log`""
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process $UnityExe -ArgumentList $line -PassThru -WindowStyle Hidden
    $null = $p.Handle      # without this the exit code is lost
    try { $p.PriorityClass = 'BelowNormal' } catch { }
    @{ Unity = $p.Id; Start = $p.StartTime.Ticks; Until = (Get-Date).AddMinutes($Minutes).ToString('o'); Task = $Name } | ConvertTo-Json | Set-Content $TurnFile
    try {
        # Unity sometimes writes all results and then never ends. Two minutes after the result file it is stopped, and the line of the result says so.
        $end = (Get-Date).AddMinutes($Minutes); $hung = $false
        while (-not ($ended = $p.WaitForExit(2000)) -and (Get-Date) -lt $end) {
            if ($Result -and (Test-Path $Result) -and ((Get-Date) - (Get-Item $Result).LastWriteTime).TotalSeconds -gt 120) { $hung = $true; break }
        }
        if (-not $ended) { Stop-OwnUnity $p.Id }
    } finally {
        if (-not $p.HasExited) { Stop-OwnUnity $p.Id }      # Ctrl+C
        Remove-Item $TurnFile -ErrorAction Ignore
    }
    $code = if ($ended) { $p.ExitCode } elseif ($hung) { 0 } else { 124 }
    $problems = @()
    if (Test-Path $log) {
        $problems = @(Select-String -Path $log -Pattern 'error CS\d+', 'Shader error in', '^CM .*FAILED', 'Missing OpenXR', 'No valid Unity Editor license', 'another Unity instance', 'Scripts have compiler errors' |
            ForEach-Object { $_.Line.Trim() } | Select-Object -Unique -First 25)
    }
    [pscustomobject]@{ Code = $code; Log = $log; Problems = $problems; Hung = $hung; Seconds = [int]$clock.Elapsed.TotalSeconds }
}

$script:Results = [Collections.Generic.List[string]]::new()
$script:Bad = $false
function Add-Result([string]$Name, [bool]$Ok, [string]$Text) {
    $line = "{0} {1,-12} {2}" -f $(if ($Ok) { 'OK  ' } else { 'FAIL' }), $Name, $Text
    $script:Results.Add($line); if (-not $Ok) { $script:Bad = $true }
    Write-Host $line
}

function Invoke-Method([string]$Name, [string]$Method, [int]$Minutes, [string]$Expect) {
    $r = Invoke-Unity $Name $Game "-executeMethod $Method" $Minutes
    $line = Select-String -Path $r.Log -Pattern $Expect -ErrorAction Ignore | Select-Object -First 1
    $ok = $r.Code -eq 0 -and $null -ne $line
    if (-not $ok) { $r.Problems | ForEach-Object { Write-Host "  $_" } }
    $note = if ($line) { $line.Line.Trim() } elseif ($r.Code -eq 124) { 'time limit' } else { "see $($r.Log)" }
    Add-Result $Name $ok "exit $($r.Code), $($r.Seconds) s, $note"
    $ok
}

function Invoke-Tests([string]$Platform, [string]$Project, [string]$Name, [string]$AssemblyNames, [int]$Minutes) {
    $xml = Join-Path $Artifacts "$Name.xml"
    Remove-Item $xml -ErrorAction Ignore
    $arguments = "-runTests -testPlatform $Platform -testResults `"$xml`""
    if ($AssemblyNames) { $arguments += " -assemblyNames $AssemblyNames" }
    if ($Filter) { $arguments += " -testFilter `"$Filter`"" }
    $r = Invoke-Unity $Name $Project $arguments $Minutes $xml
    if (-not (Test-Path $xml)) {
        $r.Problems | ForEach-Object { Write-Host "  $_" }
        Add-Result $Name $false "exit $($r.Code), $($r.Seconds) s, no test result, see $($r.Log)"
        return $false
    }
    $doc = [xml]::new(); $doc.Load($xml)
    $run = $doc.'test-run'
    foreach ($c in $doc.SelectNodes("//test-case[@result='Failed']")) {
        Write-Host "  FAILED $($c.fullname)"
        Write-Host ('    ' + ("$($c.SelectSingleNode('failure/message').InnerText)".Trim() -replace "`n", "`n    "))
        Write-Host ('    ' + (("$($c.SelectSingleNode('failure/stack-trace').InnerText)".Trim() -split "`n" | Select-Object -First 4) -join "`n    "))
    }
    $r.Problems | Where-Object { $_ -like 'Shader error*' } | ForEach-Object { Write-Host "  $_" }
    $ok = $r.Code -eq 0 -and [int]$run.passed -gt 0 -and [int]$run.failed -eq 0
    $exit = if ($r.Hung) { 'did not end after its results and was stopped' } else { "exit $($r.Code)" }
    Add-Result $Name $ok "$exit, $($r.Seconds) s, $($run.passed) of $($run.total) tests passed, $xml"
    $ok
}

# The copy of the project for the tests of one package.
function Update-Iso([string]$Wanted) {
    $own = if ($Wanted -eq 'App') { 'CM.App', 'CM.Tests.Play' } else { "CM.$Wanted", "CM.Tests.Edit.$Wanted" }
    New-Item -ItemType Directory -Force $IsoGame | Out-Null
    function Copy-Tree([string]$From, [string]$To, [string[]]$More) {
        $null = & robocopy $From $To /NFL /NDL /NJH /NJS /NP /R:5 /W:1 @More
        if ($LASTEXITCODE -ge 8) { throw "robocopy $From -> $To failed with $LASTEXITCODE" }
        $global:LASTEXITCODE = 0
    }
    if (-not (Test-Path "$IsoGame/Library")) {
        Write-Host 'First use: copying the Library folder of the project (once).'
        Copy-Tree "$Game/Library" "$IsoGame/Library" @('/E', '/MT:8', '/XF', '*.lock', '*-lock', '*.pid')
    }
    Copy-Tree "$Game/Packages" "$IsoGame/Packages" @('/MIR')
    Copy-Tree "$Game/ProjectSettings" "$IsoGame/ProjectSettings" @('/MIR')
    # .meta files: those of the project win, those that Unity made in the copy stay.
    Copy-Tree "$Game/Assets" "$IsoGame/Assets" @('/MIR', '/XF', '*.meta')
    Copy-Tree "$Game/Assets" "$IsoGame/Assets" @('/S', '/IF', '*.meta')

    $script:AssetsRoot = Join-Path $IsoGame 'Assets'
    $script:Built = @{}
    $goodDir = Join-Path $Artifacts 'good'
    # A folder of another assembly inside this one is neither copied nor deleted with it.
    function Skip-Nested([string]$Assembly) {
        $nested = @(Get-Nested $Assembly)
        if ($nested.Count) { '/XD'; $nested | ForEach-Object { [IO.Path]::GetFullPath((Join-Path $script:AssetsRoot $_)); [IO.Path]::GetFullPath((Join-Path $goodDir $_)) } }
    }
    foreach ($a in $Assemblies.Keys) {
        $dir = $Assemblies[$a].Dir
        $isTest = $a -like 'CM.Tests.Edit*' -or $a -eq 'CM.Tests.Play'
        if ($isTest -and $own -notcontains $a) {
            Remove-Item (Join-Path $script:AssetsRoot $dir) -Recurse -Force -ErrorAction Ignore
            continue
        }
        $r = Resolve-Assembly $a @($Assemblies.Keys)      # here every error counts: nothing is replaced by an old dll
        if ($r.Ok) {
            if ($own -notcontains $a) { Copy-Tree (Join-Path $script:AssetsRoot $dir) (Join-Path $goodDir $dir) (@('/MIR') + (Skip-Nested $a)) }
            continue
        }
        if ($own -contains $a -and (-not $r.Assembly -or $r.Assembly -eq $a)) {
            Write-Host $r.Text; Add-Result "$Task-$Module" $false "$a does not compile, Unity was not started"; return $false
        }
        $old = Join-Path $goodDir $dir
        if (-not (Test-Path $old)) { Write-Host $r.Text; Add-Result "$Task-$Module" $false "$a does not compile and has no good version yet"; return $false }
        Write-Host "WARNING: $a does not compile at the moment (not your package). Its last good version is used. First error:"
        Write-Host ('  ' + (($r.Text -split "`n") | Where-Object { $_ -match 'error' } | Select-Object -First 1))
        Copy-Tree $old (Join-Path $script:AssetsRoot $dir) (@('/MIR') + (Skip-Nested $a))
        $script:Built.Remove($a)
        $r = Resolve-Assembly $a @($Assemblies.Keys)
        if (-not $r.Ok) { Write-Host $r.Text; Add-Result "$Task-$Module" $false "the last good version of $a does not compile with the present contracts"; return $false }
    }
    $true
}

function Invoke-Smoke {
    $exe = Join-Path $Root 'build/ConditionsMet.exe'
    $log = Join-Path $Artifacts 'smoke.log'
    if (-not (Test-Path $exe)) { Add-Result 'Smoke' $false 'no build'; return }
    Remove-Item $log -ErrorAction Ignore
    # -batchmode: no window. -nographics: no picture. The game must set the volume to 0 in batchmode and obey -quitAfter.
    $r = Invoke-Limited $exe "-batchmode -nographics -flat -quitAfter 15 -logFile `"$log`"" 90
    $errors = @(Select-String -Path $log -Pattern 'Exception', '^Crash' -ErrorAction Ignore | ForEach-Object { $_.Line } | Select-Object -Unique -First 10)
    $errors | ForEach-Object { Write-Host "  $_" }
    $stages = @(Select-String -Path $log -Pattern '^CM STAGE (\S+)' -ErrorAction Ignore | ForEach-Object { $_.Matches[0].Groups[1].Value }) -join ' '
    Add-Result 'Smoke' ($r.Code -eq 0 -and $errors.Count -eq 0) "exit $($r.Code), stages: $stages"
}

# In batch mode Unity shows no window. Should there be one all the same, the game is stopped at once.
function Invoke-Script([string]$Name = 'Script', [string]$File = 'full_story.txt', [string]$Save = '', [int]$Limit = 420) {
    $exe = Join-Path $Root 'build/ConditionsMet.exe'
    $log = Join-Path $Artifacts "$($Name.ToLower()).log"
    if (-not (Test-Path $exe)) { Add-Result $Name $false 'no build'; return }
    Remove-Item $log -ErrorAction Ignore
    $shots = Join-Path $Artifacts 'shots'
    # Unity asks the headset software which graphics card it wants before any code of the game runs. This run must not reach it:
    # with a file that does not exist nothing is found. Lines with [XR] in the log are about that and are no fault.
    $env:XR_RUNTIME_JSON = Join-Path $Artifacts 'no-headset.json'
    $keep = if ($Save) { ' -save "' + $Save + '"' } else { '' }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process $exe -ArgumentList "-batchmode -script `"$PSScriptRoot/$File`" -shots `"$shots`"$keep -logFile `"$log`"" -PassThru -WindowStyle Hidden
    $null = $p.Handle
    $window = $false
    while (-not $p.HasExited -and $clock.Elapsed.TotalSeconds -lt $Limit) {
        $p.Refresh()
        if (-not $p.HasExited -and $p.MainWindowHandle -ne 0) { $window = $true; break }
        Start-Sleep -Milliseconds 250
    }
    if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force; $p.WaitForExit(5000) | Out-Null }
    $env:XR_RUNTIME_JSON = $null
    $bad = @(Select-String -Path $log -Pattern 'Exception', '^Crash', 'CM SCRIPT FAILED', 'shader.*(not supported|error)' -ErrorAction Ignore | ForEach-Object { $_.Line.Trim() } | Where-Object { $_ -notmatch '^\[XR\]' } | Select-Object -Unique -First 10)
    $bad | ForEach-Object { Write-Host "  $_" }
    $done = [bool](Select-String -Path $log -Pattern '^CM SCRIPT DONE' -Quiet -ErrorAction Ignore)
    $stages = @(Select-String -Path $log -Pattern '^CM STAGE (\S+)' -ErrorAction Ignore | ForEach-Object { $_.Matches[0].Groups[1].Value }) -join ' '
    $note = if ($window) { 'a window appeared, stopped' } else { "stages: $stages" }
    Add-Result $Name ($done -and -not $window -and $p.ExitCode -eq 0 -and $bad.Count -eq 0) "exit $($p.ExitCode), $([int]$clock.Elapsed.TotalSeconds) s, $note"
}

if ($Module -and $Task -notin 'Edit', 'Play') { throw '-Module works only with -Task Edit or Play' }
if ($Module -eq 'App' -and $Task -eq 'Edit') { throw 'App has only play tests: -Task Play -Module App' }
if ($Module -and $Module -ne 'App' -and $Task -eq 'Play') { throw 'Only App has play tests. Other modules: -Task Edit' }

if ($Task -eq 'All') {
    & (Get-Process -Id $PID).Path -NoProfile -File "$PSScriptRoot/check.ps1" -Core -TimeLimit 90
    Add-Result 'Core' ($LASTEXITCODE -eq 0) "exit $LASTEXITCODE"
    & (Get-Process -Id $PID).Path -NoProfile -File "$PSScriptRoot/check.ps1" -Missions -TimeLimit 90
    Add-Result 'Missions' ($LASTEXITCODE -eq 0) "exit $LASTEXITCODE"
}

$mutex = [Threading.Mutex]::new($false, 'Global\ConditionsMetUnity')
$mine = $false
try {
    $until = (Get-Date).AddMinutes($WaitMinutes); $said = $false
    while (-not $mine) {
        try { $mine = $mutex.WaitOne(5000) } catch [Threading.AbandonedMutexException] { $mine = $true }
        if ($mine) { break }
        if ((Get-Date) -gt $until) { Write-Host "BUSY: no turn within $WaitMinutes minutes."; exit 75 }
        if (-not $said) {
            $who = try { (Get-Content $TurnFile -Raw -ErrorAction Stop | ConvertFrom-Json).Task } catch { 'unknown' }
            Write-Host "Waiting for the turn. Unity is busy with: $who"; $said = $true
        }
    }
    Clear-OldTurn

    if ($Module) {
        if (Update-Iso $Module) {
            $platform = if ($Task -eq 'Edit') { 'EditMode' } else { 'PlayMode' }
            $assembly = if ($Task -eq 'Edit') { "CM.Tests.Edit.$Module" } else { 'CM.Tests.Play' }
            $null = Invoke-Tests $platform $IsoGame ("$Task-$Module".ToLower()) $assembly 9
        }
    } else {
        if ($Task -in 'Setup', 'All') {
            if (Invoke-Method 'setup' 'Setup.Run' 10 '^CM SETUP DONE') { $null = Invoke-Method 'text' 'Setup.Text' 5 '^CM TEXT DONE' }
            Save-References
        }
        if ($Task -in 'Edit', 'All') { $null = Invoke-Tests 'EditMode' $Game 'edit' '' 40 }
        if ($Task -in 'Play', 'All') { $null = Invoke-Tests 'PlayMode' $Game 'play' '' 60 }
        if ($Task -in 'Build', 'All') { $null = Invoke-Method 'build' 'Build.Windows' 30 '^CM BUILD Succeeded' }
        if ($Task -in 'Smoke', 'All') { Invoke-Smoke }
        if ($Task -in 'Script', 'All') { Invoke-Script }
        if ($Task -in 'Campaign', 'All') {
            $save = Join-Path $Artifacts "campaign-test/save.bin"       # never the save of the player
            New-Item -ItemType Directory -Force (Split-Path $save) | Out-Null
            Get-ChildItem (Split-Path $save) -Filter 'save.bin*' -File | Remove-Item
            Invoke-Script 'Campaign1' 'campaign_1.txt' $save 400
            Invoke-Script 'Campaign2' 'campaign_2.txt' $save 900
        }
    }
} finally {
    if ($mine) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
if ($Task -eq 'All') { Write-Host "`n--- result ---"; $script:Results | ForEach-Object { Write-Host $_ } }
exit $(if ($script:Bad) { 1 } else { 0 })
