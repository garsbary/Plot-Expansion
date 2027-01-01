# Run in a fresh pwsh process against a local Release build. No Unity scene, save or activation.
param(
    [string]$GameDir = $env:GAME_DIR,
    [string]$Mod = "$PSScriptRoot/../src/PlotExpansion/bin/Release/netstandard2.1/PlotExpansion.dll"
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'Probably Stolen_Data/Managed'
[void][Reflection.Assembly]::LoadFrom("$managed/UnityEngine.CoreModule.dll")
$game = [Reflection.Assembly]::LoadFrom("$managed/Assembly-CSharp.dll")
$manager = $game.GetType('StoreEventManager', $true)
$eventType = $game.GetType('StoreEvent', $true)
$active = $manager.GetField('activeEvents', 'Instance,NonPublic')
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $Mod))
$gate = $assembly.GetType('PlotExpansion.LunScheduler', $true).GetMethod('RiotConflict', [Reflection.BindingFlags]'Static,NonPublic')
if (!$gate -or !$active) { throw 'UNKNOWN incompatible assemblies' }

function Test-RiotCase([string]$case, [string]$expected) {
    $m = [Activator]::CreateInstance($manager)
    $riot = [Activator]::CreateInstance($eventType)
    $riot.identifier = 'll_riot'
    $other = [Activator]::CreateInstance($eventType)
    $other.identifier = 'fixture'
    $events = $active.GetValue($m)
    switch ($case) {
        'active' { $events.Add($riot) }
        'incompatible' { $other.imcompatibleEvents.Add($riot.identifier); $events.Add($other) }
        'same' { $other.InitOperation('FACTION_LOWER_LEVEL'); $events.Add($other) }
        'different' { $other.InitOperation('FACTION_OTHER'); $events.Add($other) }
        'future' { $m.futurEvents.Add($riot) }
        'futureOther' { $m.futurEvents.Add($other) }
        'futureFaction' { $other.InitOperation('FACTION_OTHER'); $m.futurEvents.Add($other) }
        'cooldown' { $m.eventTracker[$riot.identifier] = 1 }
        'expired' { $m.eventTracker[$riot.identifier] = 0 }
    }
    $before = @($events)
    $queue = @($m.futurEvents)
    $timer = $m.eventTracker[$riot.identifier]
    $actual = $gate.Invoke($null, @($m, $riot, ($case -eq 'lockdown')))
    if (!$actual) { $actual = 'allow' }
    $after = $active.GetValue($m)
    if ($actual -ne $expected -or $before.Count -ne $after.Count -or
        ($before.Count -and $before[0] -ne $after[0]) -or $queue.Count -ne $m.futurEvents.Count -or
        ($queue.Count -and $queue[0] -ne $m.futurEvents[0]) -or $timer -ne $m.eventTracker[$riot.identifier]) {
        throw "FAIL $case expected=$expected actual=$actual or event state changed"
    }
    "PASS $case $actual"
}
Test-RiotCase clean allow
Test-RiotCase lockdown lockdown
Test-RiotCase active active
Test-RiotCase cooldown cooldown
Test-RiotCase expired allow
Test-RiotCase incompatible incompatible
Test-RiotCase same active-lower-level
Test-RiotCase different allow
Test-RiotCase future queued
Test-RiotCase futureFaction queued
Test-RiotCase futureOther allow
