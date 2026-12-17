#!/usr/bin/env pwsh
#Requires -Version 7.2
<#
.SYNOPSIS
    Records the dynamic parameters of the Az cmdlets, for Az.Tools.Validator (data/dynamic-parameters.json).

.DESCRIPTION
    SerializedCmdlets lists dynamic parameters as ordinary ones, or leaves them out when the cmdlet creates them only
    in some sessions. PowerShell resolves a parameter name against a command's static parameters first and tries its
    dynamic parameters only when nothing static matches, so the validator needs to know which are dynamic, and needs
    the shape of those SerializedCmdlets leaves out. Only the real modules can tell.

    Saves the given Az release into -ModulesPath from MicrosoftArtifactRegistry (MAR), anonymously and without
    registering repositories, unless -ModulesPath already holds it, and for the newest release in -ReleasesFile also
    its preview modules (its "preview" list), which are surveyed only for remainingArguments. Then imports each module
    in its own pwsh process, only to read CommandInfo; nothing runs and nothing signs in. Writes:

      alwaysDynamic       names that are dynamic on every cmdlet that has them (on at least -MinCommon cmdlets)
      cmdlets             cmdlet name -> its other dynamic parameters: name, type, aliases, and per parameter set
                          [set, flags, position] as in the module data (flags: 1 mandatory, 2 pipeline, 4 by property name)
      remainingArguments  cmdlet name -> parameter -> the sets where it has ValueFromRemainingArguments, static or dynamic
                          (SerializedCmdlets doesn't record it)

    Some dynamic parameters depend on the session. Select-AzContext, Remove-AzContext and Rename-AzContext add their
    context-name parameters only when the user has saved Azure contexts. Run the survey as a user who has, or those
    parameters won't be seen: a parameter recorded in -OutFile that this survey doesn't see is kept, with a warning,
    as long as its cmdlet still exists. ValidateSet values aren't recorded: for those parameters they are the user's
    own context names. Entries of a cmdlet that no longer exists are dropped, with a warning.

    Nothing is missed silently: the script stops if MAR's Az manifest pins other module versions than -ReleasesFile
    records for that release (Update-ValidatorData.ps1 writes it from the release tag), if a module fails to load,
    or if a command's parameters can't be read (the read fails, or a dynamicparam block reports an error).

.NOTES
    Repository tooling: requires PowerShell 7.2 or later and Microsoft.PowerShell.PSResourceGet with the
    MicrosoftArtifactRegistry repository registered (anonymous). Writes only to -ModulesPath and -OutFile.

.EXAMPLE
    ./Update-DynamicParameters.ps1 -AzVersion 17.1.0 -ModulesPath (Join-Path ([IO.Path]::GetTempPath()) 'az-17.1.0')
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $AzVersion,
    [Parameter(Mandatory)] [string] $ModulesPath,
    [string] $OutFile = (Join-Path $PSScriptRoot '..' 'data' 'dynamic-parameters.json'),
    [string] $ReleasesFile = (Join-Path $PSScriptRoot '..' 'data' 'releases.json'),
    [int] $MinCommon = 100,
    [int] $Parallel = 4
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$repository = 'MicrosoftArtifactRegistry'

function Save-Exact([string] $Name, [string] $Version) {
    if (Test-Path (Join-Path $ModulesPath $Name $Version "$Name.psd1")) { return }
    $repo = Get-PSResourceRepository -Name $repository -ErrorAction SilentlyContinue
    if (-not $repo -or $repo.Uri.ToString() -ne 'https://mcr.microsoft.com/' -or $repo.CredentialInfo) {
        throw "$repository must be registered, anonymous, at https://mcr.microsoft.com/."
    }
    Save-PSResource -Name $Name -Version "[$Version]" -Path $ModulesPath -Repository $repository -SkipDependencyCheck -TrustRepository -Quiet
    if (-not (Test-Path (Join-Path $ModulesPath $Name $Version "$Name.psd1"))) { throw "Saving $Name $Version failed." }
}

New-Item -ItemType Directory -Force $ModulesPath | Out-Null
$azManifest = Join-Path $ModulesPath 'Az' $AzVersion 'Az.psd1'
if (-not (Test-Path $azManifest)) { Save-Exact 'Az' $AzVersion }
# MAR's Az manifest pins its modules in ModuleList; GitHub's in RequiredModules. A ModuleVersion entry is a minimum,
# and the release ships that version.
$manifest = Import-PowerShellDataFile -LiteralPath $azManifest
$pins = if (@($manifest['RequiredModules']).Count) { $manifest['RequiredModules'] } else { $manifest['ModuleList'] }
$modules = @($pins | ForEach-Object { [pscustomobject]@{ Name = $_['ModuleName']; Version = [string]($_['RequiredVersion'] ?? $_['ModuleVersion']) } })

# The release MAR ships must be the one the module data was generated from (its tag): compare before surveying.
function Format-Version([string] $Text) {
    $v = [version]$Text
    [version]::new($v.Major, $v.Minor, [Math]::Max(0, $v.Build), [Math]::Max(0, $v.Revision)).ToString()
}
$recorded = @((Get-Content -LiteralPath $ReleasesFile -Raw | ConvertFrom-Json -AsHashtable)['releases'] | Where-Object { $_['version'] -eq $AzVersion })
if (-not $recorded) { throw "$ReleasesFile has no Az $AzVersion. Run Update-ValidatorData.ps1 for that release first." }
$marPins = @{}; foreach ($m in $modules) { $marPins[$m.Name] = $m.Version }
$recordedPins = $recorded[0]['modules']
$differences = @(@($marPins.Keys) + @($recordedPins.Keys) | Sort-Object -Unique | Where-Object {
        -not $marPins.ContainsKey($_) -or -not $recordedPins.ContainsKey($_) -or (Format-Version $marPins[$_]) -ne (Format-Version $recordedPins[$_])
    } | ForEach-Object { '{0}: {1} recorded, {2} in MAR' -f $_, ($recordedPins[$_] ?? '(none)'), ($marPins[$_] ?? '(none)') })
if ($differences) { throw "MAR's Az $AzVersion doesn't pin the module versions $ReleasesFile records:`n  $($differences -join "`n  ")" }

foreach ($m in $modules) { Save-Exact $m.Name $m.Version }

# The newest release's preview modules (outside the rollup; releases.json "preview") are surveyed only for
# remainingArguments, which the validator needs for every module it checks; their dynamic parameters aren't recorded.
# A preview module MAR doesn't have (some are only on PSGallery) is skipped with a warning.
$releasesData = Get-Content -LiteralPath $ReleasesFile -Raw | ConvertFrom-Json -AsHashtable
$newestRelease = @($releasesData['releases'] | ForEach-Object { $_['version'] } | Sort-Object { [version]$_ })[-1]
$preview = [Collections.Generic.List[object]]::new()
$notInMar = [Collections.Generic.List[string]]::new()
if ($releasesData['preview'] -and (Format-Version $newestRelease) -eq (Format-Version $AzVersion)) {
    foreach ($name in @($releasesData['preview'].Keys | Sort-Object)) {
        $version = [string]$releasesData['preview'][$name]
        try { Save-Exact $name $version; $preview.Add([pscustomobject]@{ Name = $name; Version = $version }) }
        catch { if ("$_" -notmatch 'Not Found') { throw }; $notInMar.Add("$name $version") }
    }
} elseif ($releasesData['preview']) {
    Write-Warning "Az $AzVersion isn't the newest release in $ReleasesFile ($newestRelease), so its preview modules aren't surveyed for remainingArguments."
}
if ($notInMar.Count) { Write-Warning "These preview modules couldn't be saved from $repository, so their remainingArguments aren't surveyed: $($notInMar -join ', ')" }

$child = @'
param([string] $ModulesPath, [string] $Manifest, [string] $Name)
$env:PSModulePath = $ModulesPath + [IO.Path]::PathSeparator + $env:PSModulePath
Import-Module Microsoft.PowerShell.Utility, Microsoft.PowerShell.Management, Microsoft.PowerShell.Security
$global:PSModuleAutoloadingPreference = 'None'
$WarningPreference = 'SilentlyContinue'
Import-Module $Manifest -ErrorAction Stop
$dynamic = [Collections.Generic.List[object]]::new(); $static = @{}; $names = [Collections.Generic.List[string]]::new()
$throwing = [Collections.Generic.List[object]]::new(); $remaining = [Collections.Generic.List[object]]::new()
foreach ($c in Get-Command -Module $Name -CommandType Cmdlet, Function) {
    # get_Parameters() rather than .Parameters: PowerShell returns $null for a property whose getter throws. A dynamicparam
    # block that fails returns only the static parameters and leaves an error record.
    $Error.Clear()
    try { $ps = $c.get_Parameters() } catch { $throwing.Add([ordered]@{ name = $c.Name; error = $_.Exception.Message }); continue }
    if ($null -eq $ps -or $Error.Count) {
        $throwing.Add([ordered]@{ name = $c.Name; error = $(if ($Error.Count) { $Error[0].Exception.Message } else { 'no parameter metadata' }) })
        continue
    }
    $names.Add($c.Name)
    foreach ($p in $ps.Values) {
        [string[]] $rest = @($p.ParameterSets.GetEnumerator() | Where-Object { $_.Value.ValueFromRemainingArguments } | ForEach-Object Key)
        if ($rest.Count) {
            [Array]::Sort($rest, [StringComparer]::Ordinal)
            $remaining.Add([ordered]@{ cmdlet = $c.Name; parameter = $p.Name; sets = $rest })
        }
        if (-not $p.IsDynamic) { $static[$p.Name] = 1 + [int]$static[$p.Name]; continue }
        $sets = @($p.ParameterSets.GetEnumerator() | Sort-Object Key | ForEach-Object {
            $a = $_.Value
            , @($_.Key, ([int]$a.IsMandatory + 2 * [int]$a.ValueFromPipeline + 4 * [int]$a.ValueFromPipelineByPropertyName), [Math]::Max(-1, $a.Position))
        })
        $dynamic.Add([ordered]@{ cmdlet = $c.Name; parameter = $p.Name; type = $p.ParameterType.ToString(); aliases = @($p.Aliases | Sort-Object); sets = $sets })
    }
}
@{ module = $Name; commands = $names.Count; names = @($names); static = $static; dynamic = @($dynamic); throwing = @($throwing); remaining = @($remaining) } | ConvertTo-Json -Depth 6 -Compress
'@
$childFile = Join-Path $ModulesPath 'survey-child.ps1'
Set-Content -LiteralPath $childFile -Value $child -Encoding utf8
try {
    $all = @($modules) + @($preview) | ForEach-Object -ThrottleLimit $Parallel -Parallel {
        $manifestPath = Join-Path $using:ModulesPath $_.Name $_.Version "$($_.Name).psd1"
        $out = & (Get-Process -Id $PID).Path -NoProfile -NonInteractive -File $using:childFile -ModulesPath $using:ModulesPath -Manifest $manifestPath -Name $_.Name 2>$null
        $json = @($out) | Where-Object { $_ -like '{*' } | Select-Object -Last 1
        if ($json) { $json | ConvertFrom-Json -AsHashtable } else { @{ module = $_.Name; failed = $true } }
    }
} finally { Remove-Item -LiteralPath $childFile -ErrorAction SilentlyContinue }

$failed = @($all | Where-Object { $_['failed'] } | ForEach-Object { $_['module'] } | Sort-Object)
if ($failed) { throw "Survey failed for: $($failed -join ', ')" }

# A command whose parameters can't be read would lose its recorded dynamic parameters (none in Az 17.1.0).
$unreadable = @($all | ForEach-Object { $module = $_['module']; foreach ($t in @($_['throwing'])) { "$module $($t['name']): $($t['error'])" } } | Sort-Object)
if ($unreadable) { throw "Reading the parameters of these commands failed, so their dynamic parameters can't be surveyed:`n  $($unreadable -join "`n  ")" }

# Everything but remainingArguments comes from the rollup's modules only.
$rollup = [Collections.Generic.HashSet[string]]::new([string[]]@($modules | ForEach-Object Name), [StringComparer]::OrdinalIgnoreCase)
$results = @($all | Where-Object { $rollup.Contains($_['module']) })

$staticCount = @{}; $dynamicCount = @{}; $surveyed = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$byCmdlet = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($r in $results) {
    foreach ($k in $r['static'].Keys) { $staticCount[$k] = [int]$staticCount[$k] + [int]$r['static'][$k] }
    foreach ($n in $r['names']) { $null = $surveyed.Add($n) }
    foreach ($d in $r['dynamic']) {
        $dynamicCount[$d['parameter']] = [int]$dynamicCount[$d['parameter']] + 1
        if (-not $byCmdlet.ContainsKey($d['cmdlet'])) { $byCmdlet[$d['cmdlet']] = [Collections.Generic.List[object]]::new() }
        $byCmdlet[$d['cmdlet']].Add($d)
    }
}
$always = @($dynamicCount.Keys | Where-Object { $dynamicCount[$_] -ge $MinCommon -and -not $staticCount.ContainsKey($_) } | Sort-Object)
function ConvertTo-Entry($d) {
    $e = [ordered]@{ name = $d['parameter']; type = $d['type'] }
    if (@($d['aliases']).Count) { $e.aliases = @($d['aliases']) }
    $e.sets = @($d['sets'] | ForEach-Object { , @($_[0], [int]$_[1], [int]$_[2]) })
    $e
}
$cmdlets = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($k in $byCmdlet.Keys) {
    $extra = @($byCmdlet[$k] | Where-Object { $_['parameter'] -notin $always } | Sort-Object { $_['parameter'] } | ForEach-Object { ConvertTo-Entry $_ })
    if ($extra) { $cmdlets[$k] = [Collections.Generic.List[object]]$extra }
}
# Keep session-dependent parameters this survey didn't see (see the description), while their cmdlet still exists.
$kept = [Collections.Generic.List[string]]::new()
$dropped = [Collections.Generic.List[string]]::new()
if (Test-Path -LiteralPath $OutFile) {
    $previous = (Get-Content -LiteralPath $OutFile -Raw | ConvertFrom-Json -AsHashtable)['cmdlets']
    foreach ($k in @(if ($previous) { $previous.Keys })) {
        if (-not $surveyed.Contains($k)) { $dropped.Add($k); continue }
        foreach ($e in @($previous[$k])) {
            if ($e -isnot [System.Collections.IDictionary] -or $e['name'] -in $always) { continue }
            if (-not $cmdlets.ContainsKey($k)) { $cmdlets[$k] = [Collections.Generic.List[object]]::new() }
            if ($cmdlets[$k] | Where-Object { $_['name'] -eq $e['name'] }) { continue }
            $entry = [ordered]@{ name = $e['name']; type = $e['type'] }
            if ($e['aliases']) { $entry.aliases = @($e['aliases']) }
            $entry.sets = @($e['sets'] | ForEach-Object { , @($_[0], [int]$_[1], [int]$_[2]) })
            $cmdlets[$k].Add($entry)
            $cmdlets[$k] = [Collections.Generic.List[object]]@($cmdlets[$k] | Sort-Object { $_['name'] })
            $kept.Add("$k -$($e['name'])")
        }
    }
    if ($kept.Count) { Write-Warning "Not seen in this survey, kept from $($OutFile): $($kept -join ', ')." }
    if ($dropped.Count) { Write-Warning "No longer in Az $AzVersion, dropped from $($OutFile): $($dropped -join ', ')." }
}
$report = [ordered]@{
    az = $AzVersion
    modules = $modules.Count
    commands = [int]($results | ForEach-Object { [int]$_['commands'] } | Measure-Object -Sum).Sum
    alwaysDynamic = $always
    cmdlets = $cmdlets
}
# Parameters that take the arguments nothing else binds (ValueFromRemainingArguments), in which sets.
$remainingArguments = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($r in $all) {
    foreach ($x in @($r['remaining'])) {
        if (-not $remainingArguments.ContainsKey($x['cmdlet'])) {
            $remainingArguments[$x['cmdlet']] = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
        }
        $remainingArguments[$x['cmdlet']][$x['parameter']] = [string[]]@($x['sets'])
    }
}
$report.remainingArguments = $remainingArguments
$utf8 = [Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText($OutFile, (($report | ConvertTo-Json -Depth 8) -replace "`r`n", "`n") + "`n", $utf8)
[pscustomobject]@{ Az = $AzVersion; Modules = $modules.Count; Commands = $report.commands; AlwaysDynamic = $always -join ', '; CmdletsWithOtherDynamic = $cmdlets.Count
    RemainingArguments = @($remainingArguments.Keys | ForEach-Object { $k = $_; $remainingArguments[$k].Keys | ForEach-Object { "$k -$_" } }) -join ', '
    KeptFromPrevious = $kept -join ', ' }
