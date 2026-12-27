# Shared code of check.ps1 and unity.ps1. Only dot-source it.
# Compiles the assemblies of the game with the C# compiler inside the Unity folder. Unity itself is not started.
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$Root = Split-Path $PSScriptRoot -Parent
$Game = Join-Path $Root 'game'
$Artifacts = Join-Path $Root 'artifacts'
$RefDir = Join-Path $Artifacts 'refs'
$Cache = Join-Path $Artifacts 'check'
$EditorDir = 'C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor'
$UnityExe = "$EditorDir/Unity.exe"
$Dotnet = "$EditorDir/Data/DotNetSdk/dotnet.exe"
$Csc = "$EditorDir/Data/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll"
$NUnit = "$EditorDir/Data/Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net472/unity-custom/nunit.framework.dll"
$NetStandard = "$EditorDir/Data/NetStandard"

$Modules = 'Player', 'World', 'Story', 'Battle', 'Art', 'Audio'
# Assembly -> folder under Assets, and the CM assemblies it uses. In the order of compiling.
$Assemblies = [ordered]@{
    'CM.Core'         = @{ Dir = 'Game/Core';      Uses = @() }
    'CM.Missions'     = @{ Dir = 'Game/Core/Missions'; Uses = @('CM.Core') }
    'CM.Contracts'    = @{ Dir = 'Game/Contracts'; Uses = @('CM.Core') }
    'CM.Save'         = @{ Dir = 'Game/App/Save';  Uses = @('CM.Core', 'CM.Contracts') }
}
foreach ($m in $Modules) { $Assemblies["CM.$m"] = @{ Dir = "Game/$m"; Uses = @('CM.Core', 'CM.Contracts') } }
$allModules = @('CM.Core', 'CM.Contracts') + ($Modules | ForEach-Object { "CM.$_" })
$Assemblies['CM.App'] = @{ Dir = 'Game/App'; Uses = $allModules + @('CM.Save', 'CM.Missions') }
$Assemblies['CM.Editor'] = @{ Dir = 'Editor'; Uses = @('CM.Core', 'CM.Contracts') }
$Assemblies['CM.Tests.Shared'] = @{ Dir = 'Tests/Shared'; Uses = @('CM.Core', 'CM.Contracts') }
$Assemblies['CM.Tests.Edit.Core'] = @{ Dir = 'Tests/Edit/Core'; Uses = @('CM.Core') }
$Assemblies['CM.Tests.Edit.Missions'] = @{ Dir = 'Tests/Edit/Missions'; Uses = @('CM.Core', 'CM.Missions') }
$Assemblies['CM.Tests.Edit.Save'] = @{ Dir = 'Tests/Edit/Save'; Uses = @('CM.Core', 'CM.Contracts', 'CM.Save', 'CM.Tests.Shared') }
foreach ($m in $Modules) { $Assemblies["CM.Tests.Edit.$m"] = @{ Dir = "Tests/Edit/$m"; Uses = @('CM.Core', 'CM.Contracts', "CM.$m", 'CM.Tests.Shared') } }
$Assemblies['CM.Tests.Play'] = @{ Dir = 'Tests/Play'; Uses = $allModules + @('CM.Save', 'CM.Missions', 'CM.App', 'CM.Tests.Shared') }
# Until Unity has compiled a new assembly once, it borrows the list of references of another one.
$Borrow = @{ 'CM.Missions' = 'CM.Core'; 'CM.Save' = 'CM.Contracts'; 'CM.Tests.Edit.Missions' = 'CM.Tests.Edit.Core'; 'CM.Tests.Edit.Save' = 'CM.Tests.Edit.Battle' }

$script:AssetsRoot = Join-Path $Game 'Assets'
$script:Built = @{}      # assembly -> @{ Key; Dll } of this run

# Starts a program without a window and with a time limit. Stops only this program (and what it started) at the limit.
function Invoke-Limited([string]$Exe, [string]$Arguments, [int]$Seconds) {
    $info = [System.Diagnostics.ProcessStartInfo]::new($Exe, $Arguments)
    $info.UseShellExecute = $false; $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true
    $info.StandardOutputEncoding = [Text.Encoding]::UTF8
    $p = [System.Diagnostics.Process]::Start($info)
    try { $p.PriorityClass = 'BelowNormal' } catch { }
    $out = $p.StandardOutput.ReadToEndAsync(); $err = $p.StandardError.ReadToEndAsync()
    $ended = $p.WaitForExit($Seconds * 1000)
    if (-not $ended) { $p.Kill($true); $p.WaitForExit() }
    $code = if ($ended) { $p.ExitCode } else { 124 }
    [pscustomobject]@{ Code = $code; TimedOut = -not $ended; Text = ($out.Result + $err.Result) }
}

# Folders of other assemblies inside the folder of this one (Core/Missions, App/Save), as paths below Assets.
function Get-Nested([string]$Assembly) {
    $dir = $Assemblies[$Assembly].Dir + '/'
    @($Assemblies.Keys | ForEach-Object { $Assemblies[$_].Dir } | Where-Object { $_.StartsWith($dir) })
}

function Get-Sources([string]$Assembly) {
    $dir = Join-Path $script:AssetsRoot $Assemblies[$Assembly].Dir
    if (-not (Test-Path $dir)) { return @() }
    $others = @(Get-Nested $Assembly | ForEach-Object { [IO.Path]::GetFullPath((Join-Path $script:AssetsRoot $_)) + '\' })
    @(Get-ChildItem $dir -Recurse -Filter *.cs -File | Where-Object { $f = $_.FullName; -not ($others | Where-Object { $f.StartsWith($_, 'OrdinalIgnoreCase') }) } | Sort-Object FullName)
}

function Get-TextHash([string]$Text) {
    $sha = [Security.Cryptography.SHA256]::Create()
    ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text))) -replace '-', '').Substring(0, 20)
}

# Compiles one assembly. Returns Ok, Dll, Key, Text (compiler messages). Results are kept by content, so a second call is free.
#   -Plain   for the .NET runner: only netstandard and NUnit, no files from Unity's Library folder
#   -Player  as in the finished game: without UNITY_EDITOR and without UnityEditor
function Build-Assembly([string]$Assembly, [string[]]$UseDlls, [string[]]$UseKeys, [switch]$Plain, [switch]$Player) {
    $sources = Get-Sources $Assembly
    if ($sources.Count -eq 0) { return [pscustomobject]@{ Ok = $false; Dll = $null; Key = ''; Text = "$Assembly has no .cs files" } }
    $options = @('-target:library', '-nologo', '-langversion:9.0', '-optimize+', '-debug:portable', '-deterministic', '-utf8output',
        '-preferreduilang:en-US', '-nostdlib+', '-nowarn:0169,0649,0282,1701,1702')
    if ($Plain) {
        $options += '-define:UNITY_INCLUDE_TESTS;CM_DOTNET'
        $refs = @("$NetStandard/ref/2.1.0/netstandard.dll") + @(Get-ChildItem "$NetStandard/compat/2.1.0/shims" -Recurse -Filter *.dll | ForEach-Object FullName)
        if ($Assembly -like 'CM.Tests*') { $refs += $NUnit }
    } else {
        $file = Join-Path $RefDir "$Assembly.txt"
        if (-not (Test-Path $file) -and $Borrow[$Assembly]) { $file = Join-Path $RefDir "$($Borrow[$Assembly]).txt" }
        if (-not (Test-Path $file)) { throw "No $file. Run once: pwsh tools/unity.ps1 -Task Setup" }
        $lines = Get-Content $file
        $defines = @($lines | Where-Object { $_ -like 'define *' } | ForEach-Object { $_.Substring(7) })
        $refs = @($lines | Where-Object { $_ -like 'ref *' } | ForEach-Object { $_.Substring(4) })
        if ($Player) {
            $defines = @($defines | Where-Object { $_ -notlike 'UNITY_EDITOR*' })
            $refs = @($refs | Where-Object { (Split-Path $_ -Leaf) -notlike 'UnityEditor*' -and (Split-Path $_ -Leaf) -notlike '*.Editor.dll' })
        }
        $options += '-define:' + ($defines -join ';')
    }
    $text = ($options -join "`n") + ($refs -join "`n") + ($UseKeys -join ',')
    # A file that somebody writes in this moment is read again.
    foreach ($s in $sources) {
        for ($try = 0; ; $try++) {
            try { $text += $s.FullName.Substring($script:AssetsRoot.Length) + [IO.File]::ReadAllText($s.FullName); break }
            catch { if ($try -ge 5) { throw }; Start-Sleep -Milliseconds 200 }
        }
    }
    $key = Get-TextHash $text
    $final = Join-Path $Cache "$key/$Assembly.dll"
    $messages = Join-Path $Cache "$key/$Assembly.txt"
    if (Test-Path $final) { return [pscustomobject]@{ Ok = $true; Dll = $final; Key = $key; Text = (Get-Content $messages -Raw) } }

    $work = Join-Path $Cache "work/$PID-$key"
    New-Item -ItemType Directory -Force $work | Out-Null
    $rsp = Join-Path $work 'csc.rsp'
    $all = $options + "-out:`"$work/$Assembly.dll`"" + @(($refs + $UseDlls) | ForEach-Object { "-r:`"$_`"" }) + @($sources | ForEach-Object { "`"$($_.FullName)`"" })
    [IO.File]::WriteAllLines($rsp, [string[]]$all)
    $r = Invoke-Limited $Dotnet "exec `"$Csc`" -noconfig `"@$rsp`"" 60
    $shown = (($r.Text -split "`r?`n") | Where-Object { $_.Trim() } | ForEach-Object { $_.Replace($script:AssetsRoot + '\', '') } | Select-Object -Unique) -join "`n"
    if ($r.Code -eq 0) {
        [IO.File]::WriteAllText("$work/$Assembly.txt", $shown)
        New-Item -ItemType Directory -Force (Split-Path $final) | Out-Null
        foreach ($f in "$Assembly.txt", "$Assembly.pdb", "$Assembly.dll") {   # the dll last: it says that all is there
            try { Move-Item "$work/$f" (Join-Path (Split-Path $final) $f) -Force } catch { if (-not (Test-Path $final)) { throw } }
        }
    }
    Remove-Item $work -Recurse -Force -ErrorAction Ignore
    if ($r.TimedOut) { $shown += "`ncompiler stopped after 60 s" }
    [pscustomobject]@{ Ok = ($r.Code -eq 0); Dll = $final; Key = $key; Text = $shown }
}

# Compiles an assembly and all that it uses. An assembly of ANOTHER package that does not compile in this moment is
# replaced by its last version that did, with a warning. So nobody has to wait for the others.
function Resolve-Assembly([string]$Assembly, [string[]]$Own, [switch]$Plain) {
    $id = if ($Plain) { "plain-$Assembly" } else { $Assembly }
    if ($script:Built.ContainsKey($id)) { return $script:Built[$id] }
    $dlls = @(); $keys = @()
    foreach ($u in $Assemblies[$Assembly].Uses) {
        $d = Resolve-Assembly $u $Own -Plain:$Plain
        if (-not $d.Ok) { return $d }
        $dlls += $d.Dll; $keys += $d.Key
    }
    $r = Build-Assembly $Assembly $dlls $keys -Plain:$Plain
    $good = Join-Path $Cache "good/$id.txt"
    if ($r.Ok) {
        New-Item -ItemType Directory -Force (Split-Path $good) | Out-Null
        try { [IO.File]::WriteAllText($good, $r.Key) } catch { }
    } elseif ($Own -notcontains $Assembly -and (Test-Path $good)) {
        $key = [IO.File]::ReadAllText($good)
        $old = Join-Path $Cache "$key/$Assembly.dll"
        if (Test-Path $old) {
            Write-Host "WARNING: $Assembly does not compile at the moment (not your package). Its last good version is used. First error:"
            Write-Host ('  ' + (($r.Text -split "`n") | Where-Object { $_ -match 'error' } | Select-Object -First 1))
            $r = [pscustomobject]@{ Ok = $true; Dll = $old; Key = $key; Text = '' }
        }
    }
    $r | Add-Member Assembly $Assembly -Force
    $script:Built[$id] = $r
    $r
}

# After Unity has compiled the project: keep its lists of references and defines, and copies of the package files,
# so check.ps1 works also while Unity is busy.
function Save-References {
    $dag = Get-ChildItem (Join-Path $Game 'Library/Bee/artifacts') -Directory -Filter '*E.dag' -ErrorAction Ignore |
        Where-Object { Test-Path (Join-Path $_.FullName 'CM.App.rsp') } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $dag) { Write-Host 'WARNING: no compiler lists found in Library/Bee'; return }
    $dllDir = Join-Path $RefDir 'dll'
    New-Item -ItemType Directory -Force $dllDir | Out-Null
    foreach ($a in $Assemblies.Keys) {
        $rsp = Join-Path $dag.FullName "$a.rsp"
        if (-not (Test-Path $rsp)) { continue }
        $out = [Collections.Generic.List[string]]::new()
        foreach ($line in Get-Content $rsp) {
            if ($line -match '^[-/]define:(.+)$') { $out.Add("define $($Matches[1])") }
            elseif ($line -match '^[-/]r(eference)?:"?([^"]+)"?$') {
                $path = $Matches[2]; $leaf = (Split-Path $path -Leaf) -replace '\.ref\.dll$', '.dll'
                if ($leaf -like 'CM.*') { continue }
                if ($path -like 'Library*' -or $path -like 'Packages*') {
                    $from = Join-Path $Game "Library/ScriptAssemblies/$leaf"
                    if (-not (Test-Path $from)) { $from = Join-Path $Game $path }
                    $to = Join-Path $dllDir $leaf
                    $old = Get-Item $to -ErrorAction Ignore; $new = Get-Item $from
                    if (-not $old -or $old.Length -ne $new.Length -or $old.LastWriteTime -ne $new.LastWriteTime) {
                        try { Copy-Item $from $to -Force } catch { if (-not $old) { throw } }
                    }
                    $path = $to
                }
                $out.Add("ref $path")
            }
        }
        $file = Join-Path $RefDir "$a.txt"
        $text = ($out -join "`n") + "`n"
        if (-not (Test-Path $file) -or [IO.File]::ReadAllText($file) -ne $text) { [IO.File]::WriteAllText($file, $text) }
    }
}
