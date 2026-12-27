<#
Fast checks without Unity. No turn needed; many can run at the same time.

  pwsh tools/check.ps1 -Core                   compiles CM.Core and runs its tests with .NET      (limit 60 s)
  pwsh tools/check.ps1 -Core -Filter BotWins   only tests with this part in the name
  pwsh tools/check.ps1 -Missions               compiles CM.Missions and runs its tests with .NET  (limit 60 s; -Filter works too)
  pwsh tools/check.ps1 -Module Battle          type check of one module and its edit tests        (some seconds)
  pwsh tools/check.ps1 -Module All             type check of everything

Modules: Core, Missions, Save, Contracts, Player, World, Story, Battle, Art, Audio, App (with the play tests), Editor, All.
If another package does not compile in this moment, its last good version is used and a warning is printed.
Exit code 0 = good, 1 = does not compile, 2 = a test failed, 124 = time limit.
#>
param(
    [switch]$Core,
    [switch]$Missions,
    [ValidateSet('Core', 'Missions', 'Save', 'Contracts', 'Player', 'World', 'Story', 'Battle', 'Art', 'Audio', 'App', 'Editor', 'All')][string]$Module,
    [string]$Filter = '',
    [int]$TimeLimit = 60
)
. "$PSScriptRoot/lib.ps1"
if (-not $Core -and -not $Missions -and -not $Module) { Get-Help $PSCommandPath; exit 1 }
$clock = [Diagnostics.Stopwatch]::StartNew()

function Show([string]$Name, $Result) {
    if ($Result.Text) { Write-Host $Result.Text }
    Write-Host ("{0} {1}" -f $(if ($Result.Ok) { 'OK  ' } else { 'FAIL' }), $Name)
}

# Compiles the rules and one test assembly for .NET and runs the tests.
function Invoke-Plain([string]$Name, [string[]]$Own) {
    $test = "CM.Tests.Edit.$Name"
    $dlls = @()
    foreach ($a in @($Assemblies[$test].Uses) + $test) {
        $r = Resolve-Assembly $a $Own -Plain
        Show "$a (.NET)" $r
        if (-not $r.Ok) { exit 1 }
        $dlls += $r
    }
    $run = Join-Path $Cache "run/$PID-$Name"
    New-Item -ItemType Directory -Force $run | Out-Null
    try {
        foreach ($r in $dlls) { Copy-Item $r.Dll $run; Copy-Item ($r.Dll -replace '\.dll$', '.pdb') $run }
        Copy-Item $NUnit $run
        $refs = @("$NetStandard/ref/2.1.0/netstandard.dll") + @(Get-ChildItem "$NetStandard/compat/2.1.0/shims" -Recurse -Filter *.dll | ForEach-Object FullName) + $NUnit
        $lines = @('-target:exe', '-nologo', '-langversion:9.0', '-nostdlib+', '-nowarn:1701,1702', '-preferreduilang:en-US', "-out:`"$run/Runner.dll`"") +
            @($refs | ForEach-Object { "-r:`"$_`"" }) + "`"$PSScriptRoot/coretests/Runner.cs`""
        [IO.File]::WriteAllLines("$run/runner.rsp", [string[]]$lines)
        $r = Invoke-Limited $Dotnet "exec `"$Csc`" -noconfig `"@$run/runner.rsp`"" 60
        if ($r.Code -ne 0) { Write-Host $r.Text; Write-Host 'FAIL the test runner does not compile'; exit 1 }
        [IO.File]::WriteAllText("$run/Runner.runtimeconfig.json", '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}')
        $xml = "$($Name.ToLower()).xml"
        $r = Invoke-Limited $Dotnet "exec `"$run/Runner.dll`" `"$run/$test.dll`" `"$run/$xml`" `"$Filter`"" $TimeLimit
        Write-Host $r.Text.TrimEnd()
        if (Test-Path "$run/$xml") { Copy-Item "$run/$xml" (Join-Path $Artifacts $xml) -Force }
        if ($r.TimedOut) { Write-Host "FAIL $Name tests: stopped at the limit of $TimeLimit s. The last line above is the last finished test." }
        else { Write-Host ("{0} $Name tests, {1:0.0} s in all" -f $(if ($r.Code -eq 0) { 'OK  ' } else { 'FAIL' }), $clock.Elapsed.TotalSeconds) }
        if ($r.Code -ne 0) { exit $r.Code }
    } finally { Remove-Item $run -Recurse -Force -ErrorAction Ignore }
}

if ($Core) { Invoke-Plain 'Core' @('CM.Core', 'CM.Tests.Edit.Core') }
if ($Missions) { Invoke-Plain 'Missions' @('CM.Missions', 'CM.Tests.Edit.Missions') }

if ($Module) {
    $wanted = switch ($Module) {
        'All' { @($Assemblies.Keys) }
        'Contracts' { 'CM.Contracts', 'CM.Tests.Shared' }
        'App' { 'CM.App', 'CM.Tests.Play' }
        'Editor' { , 'CM.Editor' }
        default { "CM.$Module", "CM.Tests.Edit.$Module" }
    }
    $bad = 0
    foreach ($a in $wanted) {
        if ((Get-Sources $a).Count -eq 0) { Write-Host "none $a has no .cs files"; continue }
        $r = Resolve-Assembly $a $wanted
        $name = $a
        if (-not $r.Ok -and $r.Assembly -and $r.Assembly -ne $a) { $name = "$a (because of $($r.Assembly))" }
        Show $name $r
        if (-not $r.Ok) { $bad++; continue }
        if ($a -like 'CM.Tests*' -or $a -eq 'CM.Editor') { continue }
        # The finished game has no UnityEditor. This finds a use of it that would break only the build.
        $uses = @($Assemblies[$a].Uses | ForEach-Object { Resolve-Assembly $_ $wanted })
        $p = Build-Assembly $a @($uses | ForEach-Object Dll) @($uses | ForEach-Object Key) -Player
        if (-not $p.Ok) { Show "$a (as in the finished game, without UnityEditor)" $p; $bad++ }
    }
    Write-Host ("{0} type check of {1}, {2:0.0} s" -f $(if ($bad) { 'FAIL' } else { 'OK  ' }), $Module, $clock.Elapsed.TotalSeconds)
    if ($bad) { exit 1 }
}
exit 0
