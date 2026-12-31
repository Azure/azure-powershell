#!/usr/bin/env pwsh
#Requires -Version 7.3
<#
.SYNOPSIS
    Refreshes the cmdlet metadata that Az.Tools.Validator embeds (data/) from the built Az modules.

.DESCRIPTION
    Imports each module of an Az release once, in its own pwsh process, only to read its CommandInfo: no cmdlet runs
    and nothing signs in. Needs no network access and no registered repository. Writes:

      data/modules/<Module>/<Version>.json  one file per module version, written once and never changed afterwards
                                            (one cmdlet per line, so `git diff --no-index` between versions reads well)
      data/names.json                       command and alias names -> module
      data/releases.json                    each kept release's pinned module versions, and the current preview modules
                                            (outside the Az rollup)
      data/dynamic-parameters.json          alwaysDynamic: names that are dynamic on every cmdlet that has them (on at
                                            least -MinCommon cmdlets); cmdlets: the rollup's other dynamic parameters;
                                            remainingArguments: the parameters of every module that take the arguments
                                            nothing else binds (ValueFromRemainingArguments), and in which sets

    The release is the one tools/Az/Az.psd1 and tools/AzPreview/AzPreview.psd1 describe, in the working tree or at -Tag:
    Az's version, the rollup's pinned versions, and every module with its version. Modules only in AzPreview.psd1 are
    preview modules. The script stops if the two disagree.

    -ModulesPath holds the modules, as <Name>/<Name>.psd1 (the build output) or <Name>/<Version>/<Name>.psd1 (saved or
    unpacked packages). A build's own manifests can still have the version from before the release was prepared, so in
    the first layout an older version is accepted, and the version recorded is the one in AzPreview.psd1; a newer one
    stops the script. The second layout needs the exact version.

    What's already recorded stays. A module file never changes, and neither does a release: the script stops if it's
    recorded with other module versions. The newest -Keep releases are kept (four by default, so that machines that
    update Az a release or two late are still checked exactly), and module versions that neither they nor the current
    preview modules use are deleted. A preview module that isn't in -ModulesPath, or is no longer in AzPreview.psd1, keeps
    its recorded version, with a warning, because it can still be installed.

    Some dynamic parameters depend on the session: Select-AzContext, Remove-AzContext and Rename-AzContext add their
    context-name parameters only for a user with saved Azure contexts. A recorded dynamic parameter that this run doesn't
    see is kept, with a warning, while its cmdlet exists. The ValidateSet of a dynamic parameter isn't recorded: for those
    parameters it's the user's own context names.

    Run it on Windows, as for the data already recorded. A few cmdlets have other parameters elsewhere: Get- and
    Set-AzStorageFileContent have -PreserveSMBAttribute only on Windows.

    All or nothing: everything is written to a temporary folder and checked first. If a rollup module is missing, or any
    module can't be loaded or read, the script throws and changes nothing. Run again with the same release and modules, it
    changes nothing either.

    data/retired.json isn't refreshed: it's a fixed list from this repository's history.

.PARAMETER ModulesPath
    The folder with the modules to read. The default is the build output, artifacts/Release.

.PARAMETER Tag
    Read the two manifests from this release tag (such as v17.1.0-December2026) with git, not from the working tree.

.PARAMETER BumpVersion
    If the data changed, also add one to the last number of the validator's version, and describe the change in its
    ChangeLog and release notes.

.NOTES
    Repository tooling: requires PowerShell 7.3 or later (whose ConvertFrom-Json -AsHashtable keeps the order of keys, so
    recorded releases are written back unchanged), and git for -Tag. It fails by throwing, never by calling exit, and
    leaves $LASTEXITCODE and PSModulePath alone, so that a script that calls it can catch the failure and go on.

.EXAMPLE
    ./Update-ValidatorData.ps1 -BumpVersion

    After a Release build, with the release's versions already in the working tree.

.EXAMPLE
    ./Update-ValidatorData.ps1 -Tag v17.1.0-December2026 -ModulesPath ~/az-17.1.0 -BumpVersion

    After a release, from its tag and its packages, saved or unpacked as <Name>/<Version>.
#>
[CmdletBinding()]
param(
    [string] $RepoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..' '..' '..')).Path,
    [string] $ModulesPath = (Join-Path $RepoRoot 'artifacts' 'Release'),
    [string] $Tag,
    [string] $DataPath = (Join-Path $RepoRoot 'tools' 'Az.Tools.Validator' 'data'),
    [ValidateRange(1, 12)] [int] $Keep = 4,
    [ValidateRange(1, [int]::MaxValue)] [int] $MinCommon = 100,
    [ValidateRange(1, 64)] [int] $Parallel = 4,
    [switch] $BumpVersion
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0

$tagPattern = '^v(\d+\.\d+\.\d+)-(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\d{4}\z'
$readTimeout = [TimeSpan]::FromMinutes(15)
$ignoreCase = [StringComparer]::OrdinalIgnoreCase
$utf8 = [Text.UTF8Encoding]::new($false)

# ------------------------------------------------------------------------------------------- reading one module

# Runs in a new pwsh for each module. Writes <Name>.module.json (the module file) and <Name>.survey.json (what the other
# files need, or the error).
$readModule = {
    param([string] $ModulesPath, [string] $Manifest, [string] $Name, [string] $Version, [string] $OutPath)
    $ErrorActionPreference = 'Stop'
    Set-StrictMode -Version 3.0
    # Only these modules and PowerShell's own, whatever else this machine has installed.
    $env:PSModulePath = $ModulesPath + [IO.Path]::PathSeparator + (Join-Path $PSHOME 'Modules')

    $ignoreCase = [StringComparer]::OrdinalIgnoreCase
    $utf8 = [Text.UTF8Encoding]::new($false)
    $allSets = '__AllParameterSets'
    $common = [Collections.Generic.HashSet[string]]::new([string[]]@('Verbose', 'Debug', 'ErrorAction', 'WarningAction',
            'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable', 'InformationVariable', 'OutVariable',
            'OutBuffer', 'PipelineVariable', 'WhatIf', 'Confirm'), $ignoreCase)
    # What the validator accepts when it loads the data (MetadataStore.cs).
    $patterns = @{
        'cmdlet' = '^[A-Za-z][A-Za-z0-9]*-[A-Za-z][A-Za-z0-9]*\z'
        'parameter' = '^[A-Za-z_][A-Za-z0-9_]*\z'
        'parameter alias' = '^[A-Za-z_][A-Za-z0-9_, ]*\z'
        'parameter set' = '^[A-Za-z_][A-Za-z0-9_ .\-]*\z'
        'type' = '^(?!.*(?:\[,|,,|,\]))[A-Za-z_][A-Za-z0-9_.+`,\[\]]*\z' # and so no arrays of more than one dimension
    }

    function Confirm-Name([string] $Kind, [string] $Value) {
        if ($Value -cnotmatch $patterns[$Kind]) { throw "unexpected $Kind name '$Value'." }
        $Value
    }

    function Get-Flags($Mandatory, $Pipeline, $ByPropertyName) { [int]$Mandatory + 2 * [int]$Pipeline + 4 * [int]$ByPropertyName }

    function Write-Strings($Writer, [string] $Property, [Collections.Generic.IEnumerable[string]] $Values) {
        $list = [Collections.Generic.List[string]]::new($Values)
        if (-not $list.Count) { return }
        $Writer.WritePropertyName($Property)
        $Writer.WriteStartArray()
        foreach ($v in $list) { $Writer.WriteStringValue($v) }
        $Writer.WriteEndArray()
    }

    $survey = [ordered]@{ module = $Name }
    try {
        Import-Module Microsoft.PowerShell.Utility, Microsoft.PowerShell.Management, Microsoft.PowerShell.Security
        $global:PSModuleAutoloadingPreference = 'None'
        $WarningPreference = 'SilentlyContinue'
        Import-Module $Manifest -ErrorAction Stop
        $module = Get-Module -Name $Name

        # GetEnumerator() rather than .Values, .Keys or .Count on every table of parameters: cmdlets have parameters with
        # those names, and PowerShell then returns that entry instead of the property.
        $commands = [Collections.Generic.SortedDictionary[string, object]]::new($ignoreCase)
        $aliases = [Collections.Generic.Dictionary[string, object]]::new($ignoreCase)
        if ($module) {
            foreach ($e in @($module.ExportedCmdlets.GetEnumerator()) + @($module.ExportedFunctions.GetEnumerator())) {
                $commands["$($e.Value.Verb)-$($e.Value.Noun)"] = $e.Value
            }
            foreach ($e in $module.ExportedAliases.GetEnumerator()) {
                $target = $e.Value.ReferencedCommand
                if (-not $target) { continue }
                if (-not $aliases.ContainsKey($target.Name)) { $aliases[$target.Name] = [Collections.Generic.SortedSet[string]]::new($ignoreCase) }
                $null = $aliases[$target.Name].Add((Confirm-Name 'cmdlet' $e.Value.Name))
            }
        }
        if (-not $commands.Count) { throw 'it exports no commands.' }

        $lines = [Collections.Generic.List[string]]::new()
        $types = [Collections.Generic.List[string]]::new()
        $typeIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
        $static = [Collections.Generic.SortedDictionary[string, object]]::new($ignoreCase) # parameter -> its cmdlets
        $dynamic = [Collections.Generic.List[object]]::new()
        $remaining = [Collections.Generic.List[object]]::new()
        $unreadable = [Collections.Generic.List[string]]::new()
        $writerOptions = [System.Text.Json.JsonWriterOptions]@{ Encoder = [System.Text.Encodings.Web.JavaScriptEncoder]::UnsafeRelaxedJsonEscaping }
        foreach ($entry in $commands.GetEnumerator()) {
            $cmdlet = Confirm-Name 'cmdlet' $entry.Key
            $command = $entry.Value

            # get_Parameters() rather than .Parameters: PowerShell returns $null for a property whose getter throws. A
            # dynamicparam block that fails returns only the static parameters and leaves an error record.
            $Error.Clear()
            $table = $null
            try { $table = $command.get_Parameters() } catch { $null = $_ }
            if ($null -eq $table -or $Error.Count) {
                $unreadable.Add("$cmdlet`: $(if ($Error.Count) { $Error[0].Exception.Message } else { 'no parameter metadata' })")
                continue
            }
            $attribute = if ($command.CommandType -eq 'Cmdlet') {
                $command.ImplementingType.GetCustomAttributes([System.Management.Automation.CmdletAttribute], $false)
            } else {
                $command.ScriptBlock.Attributes | Where-Object { $_ -is [System.Management.Automation.CmdletBindingAttribute] }
            }

            $stream = [IO.MemoryStream]::new()
            $w = [System.Text.Json.Utf8JsonWriter]::new($stream, $writerOptions)
            $w.WriteStartObject()
            $w.WriteString('name', $cmdlet)
            if ($aliases.ContainsKey($command.Name)) { Write-Strings $w 'aliases' $aliases[$command.Name] }
            $default = $command.DefaultParameterSet
            if ($default -and $default -ne $allSets) { $w.WriteString('defaultSet', (Confirm-Name 'parameter set' $default)) }
            if ($attribute -and $attribute.SupportsShouldProcess) { $w.WriteBoolean('shouldProcess', $true) }
            if ($attribute -and $attribute.SupportsPaging) { $w.WriteBoolean('paging', $true) }

            # Set name -> [parameter index, flags, position] of its parameters. Flags: 1 mandatory, 2 from the pipeline by
            # value, 4 by property name.
            $sets = [Collections.Specialized.OrderedDictionary]::new($ignoreCase)
            $w.WritePropertyName('parameters')
            $w.WriteStartArray()
            $i = -1
            foreach ($e in $table.GetEnumerator()) {
                if ($common.Contains($e.Key)) { continue }
                $i++
                $p = $e.Value
                $type = Confirm-Name 'type' $p.ParameterType.ToString()
                if (-not $typeIndex.ContainsKey($type)) { $typeIndex[$type] = $types.Count; $types.Add($type) }
                [string[]] $parameterAliases = @($p.Aliases | ForEach-Object { Confirm-Name 'parameter alias' $_ })

                $validateSet = [Collections.Generic.List[string]]::new()
                $min = $max = $inAllSets = $null
                $notNullOrEmpty = $false
                $declared = [Collections.Generic.List[object]]::new()
                foreach ($a in $p.Attributes) {
                    if ($a -is [System.Management.Automation.ParameterAttribute]) {
                        $set = if ($a.ParameterSetName) { Confirm-Name 'parameter set' $a.ParameterSetName } else { $allSets }
                        $value = @($i, (Get-Flags $a.Mandatory $a.ValueFromPipeline $a.ValueFromPipelineByPropertyName), [Math]::Max(-1, $a.Position))
                        if (-not $sets.Contains($set)) { $sets[$set] = [Collections.Generic.List[object]]::new() }
                        $all = "$value $($a.ValueFromRemainingArguments)"
                        if ($set -eq $allSets) { $inAllSets = $all }
                        $declared.Add(@{ Set = $set; Value = $value; All = $all })
                    } elseif ($a -is [System.Management.Automation.ValidateSetAttribute]) {
                        # A dynamic parameter's values can depend on the session, and be the user's own.
                        if (-not $p.IsDynamic) { $validateSet.AddRange([string[]]@($a.ValidValues)) }
                    } elseif ($a -is [System.Management.Automation.ValidateRangeAttribute]) {
                        $min = $a.MinRange
                        $max = $a.MaxRange
                    } elseif ($a -is [System.Management.Automation.ValidateNotNullOrEmptyAttribute]) { $notNullOrEmpty = $true }
                }
                foreach ($d in $declared) {
                    # An entry for a named set that only repeats the one for all sets says nothing.
                    if ($d.Set -ne $allSets -and $d.All -eq $inAllSets) { continue }
                    $sets[$d.Set].Add($d.Value)
                }

                $w.WriteStartObject()
                $w.WriteString('name', (Confirm-Name 'parameter' $p.Name))
                $w.WriteNumber('type', $typeIndex[$type])
                Write-Strings $w 'aliases' $parameterAliases
                Write-Strings $w 'validateSet' $validateSet
                if ($null -ne $min) { $w.WriteString('min', [Convert]::ToString($min, [cultureinfo]::InvariantCulture)) }
                if ($null -ne $max) { $w.WriteString('max', [Convert]::ToString($max, [cultureinfo]::InvariantCulture)) }
                if ($notNullOrEmpty) { $w.WriteBoolean('notNullOrEmpty', $true) }
                $w.WriteEndObject()

                $bySet = [Collections.Generic.SortedDictionary[string, object]]::new($ignoreCase)
                foreach ($e in $p.ParameterSets.GetEnumerator()) { $bySet[$e.Key] = $e.Value }
                $rest = @(foreach ($e in $bySet.GetEnumerator()) { if ($e.Value.ValueFromRemainingArguments) { $e.Key } })
                if ($rest) { $remaining.Add([ordered]@{ cmdlet = $cmdlet; name = $p.Name; sets = $rest }) }
                if (-not $p.IsDynamic) {
                    if (-not $static.ContainsKey($p.Name)) { $static[$p.Name] = [Collections.Generic.List[string]]::new() }
                    $static[$p.Name].Add($cmdlet)
                    continue
                }
                [Array]::Sort($parameterAliases, $ignoreCase)
                $dynamic.Add([ordered]@{
                        cmdlet = $cmdlet
                        name = $p.Name
                        type = $type
                        aliases = $parameterAliases
                        sets = @(foreach ($e in $bySet.GetEnumerator()) {
                                $s = $e.Value
                                , @($e.Key, (Get-Flags $s.IsMandatory $s.ValueFromPipeline $s.ValueFromPipelineByPropertyName), [Math]::Max(-1, $s.Position))
                            })
                    })
            }
            $w.WriteEndArray()
            # The common parameters are in all sets, so every command has that entry, even when no recorded parameter is in it.
            if (-not $sets.Contains($allSets)) { $sets[$allSets] = @() }
            $w.WritePropertyName('sets')
            $w.WriteStartArray()
            foreach ($e in $sets.GetEnumerator()) {
                $w.WriteStartObject()
                $w.WriteString('name', $e.Key)
                $w.WritePropertyName('parameters')
                $w.WriteStartArray()
                foreach ($value in $e.Value) {
                    $w.WriteStartArray()
                    foreach ($x in $value) { $w.WriteNumberValue([int]$x) }
                    $w.WriteEndArray()
                }
                $w.WriteEndArray()
                $w.WriteEndObject()
            }
            $w.WriteEndArray()
            $w.WriteEndObject()
            $w.Dispose()
            $lines.Add($utf8.GetString($stream.ToArray()))
        }
        if ($unreadable.Count) { throw "the parameters of these commands can't be read:`n    $($unreadable -join "`n    ")" }

        $head = [ordered]@{ module = $Name; version = $Version; types = @($types) } | ConvertTo-Json -Compress -Depth 3
        $text = $head.Substring(0, $head.Length - 1) + ',"cmdlets":[' + "`n" + ($lines -join ",`n") + "`n]}`n"
        [IO.File]::WriteAllText((Join-Path $OutPath "$Name.module.json"), $text, $utf8)
        $survey.commands = @($commands.GetEnumerator() | ForEach-Object Key)
        $survey.static = $static
        $survey.dynamic = $dynamic
        $survey.remaining = $remaining
    } catch { $survey.error = $_.Exception.Message }
    [IO.File]::WriteAllText((Join-Path $OutPath "$Name.survey.json"), ($survey | ConvertTo-Json -Depth 6 -Compress), $utf8)
}

# ---------------------------------------------------------------------------------------------------- functions

function New-Table { [Collections.Generic.SortedDictionary[string, object]]::new($ignoreCase) }

function Read-Manifest([string] $Path) {
    # As data, without running it. The limit skipped is on a file's size: these are the repository's own.
    Import-PowerShellDataFile -LiteralPath $Path -SkipLimitCheck
}

function Read-ReleaseManifest([string] $Path) {
    # tools/Az/Az.psd1 or tools/AzPreview/AzPreview.psd1, from the working tree or -Tag.
    if (-not $Tag) { return Read-Manifest (Join-Path $RepoRoot $Path) }
    $info = [Diagnostics.ProcessStartInfo]::new('git')
    foreach ($a in '-C', $RepoRoot, 'show', "refs/tags/${Tag}:$Path") { $info.ArgumentList.Add($a) }
    $info.RedirectStandardOutput = $info.RedirectStandardError = $info.CreateNoWindow = $true
    $git = [Diagnostics.Process]::Start($info)
    $errors = $git.StandardError.ReadToEndAsync()
    $file = Join-Path $staging (Split-Path $Path -Leaf)
    $out = [IO.File]::Create($file)
    try { $git.StandardOutput.BaseStream.CopyTo($out) } finally { $out.Dispose() }
    $git.WaitForExit()
    if ($git.ExitCode) { throw "Can't read $Path at tag $Tag in $RepoRoot (run git fetch origin --tags): $($errors.Result.Trim())" }
    Read-Manifest $file
}

function Get-Pins($Manifest, [string] $Path) {
    # Module name -> version. A ModuleVersion entry is a minimum, and the release ships that version.
    $pins = New-Table
    foreach ($m in $Manifest['RequiredModules']) { $pins[$m['ModuleName']] = [string]($m['RequiredVersion'] ?? $m['ModuleVersion']) }
    if (-not $pins.Count) { throw "$Path lists no modules." }
    $pins
}

function Get-Differences($Old, $New) {
    # Between two tables of module name -> version. $null where a module is missing.
    $all = New-Table
    foreach ($e in $Old.GetEnumerator()) { $all[$e.Key] = [pscustomobject]@{ Module = $e.Key; From = $e.Value; To = $null } }
    foreach ($e in $New.GetEnumerator()) {
        if (-not $all.ContainsKey($e.Key)) { $all[$e.Key] = [pscustomobject]@{ Module = $e.Key; From = $null; To = $null } }
        $all[$e.Key].To = $e.Value
    }
    $all.GetEnumerator() | ForEach-Object Value | Where-Object { $_.From -ne $_.To }
}

function Format-Differences($Differences) { @($Differences | ForEach-Object { "$($_.Module) $($_.From ?? '(none)') -> $($_.To ?? '(none)')" }) -join "`n  " }

function ConvertTo-FullVersion([string] $Text) {
    $v = [version]$Text
    [version]::new($v.Major, $v.Minor, [Math]::Max(0, $v.Build), [Math]::Max(0, $v.Revision))
}

function Find-Module([string] $Name, [string] $Version) {
    # The manifest to import for this module of the release, or nothing. Throws if the version there can't be this release's.
    $versioned = Join-Path $ModulesPath $Name $Version "$Name.psd1"
    $exact = Test-Path -LiteralPath $versioned -PathType Leaf
    $manifest = if ($exact) { $versioned } else { Join-Path $ModulesPath $Name "$Name.psd1" }
    if (-not (Test-Path -LiteralPath $manifest -PathType Leaf)) { return }
    $found = [string](Read-Manifest $manifest)['ModuleVersion']
    $order = (ConvertTo-FullVersion $found).CompareTo((ConvertTo-FullVersion $Version))
    if ($order -gt 0 -or ($exact -and $order)) { throw "$manifest has version $found, but the release has $Version." }
    $manifest
}

function Read-Json([string] $Path) { Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json -AsHashtable }

function Write-Json($Value, [string] $Path) {
    [IO.File]::WriteAllText($Path, (($Value | ConvertTo-Json -Depth 8) -replace "`r`n", "`n") + "`n", $utf8)
}

function Test-SameText([string] $Path, [string] $Other) {
    # Ignoring line endings, which git may have changed in the working tree.
    (Test-Path -LiteralPath $Other) -and
    [IO.File]::ReadAllText($Path).Replace("`r`n", "`n") -ceq [IO.File]::ReadAllText($Other).Replace("`r`n", "`n")
}

function Read-CommandNames([string] $Module, [string] $Version) {
    # Command -> its aliases, from the recorded module file or else the one this run wrote, checking that it's the right one.
    $file = @($DataPath, $staging | ForEach-Object { Join-Path $_ 'modules' $Module "$Version.json" } | Where-Object { Test-Path -LiteralPath $_ })
    if (-not $file) { throw "There's no data for $Module $Version." }
    $names = New-Table
    $doc = [System.Text.Json.JsonDocument]::Parse([IO.File]::ReadAllText($file[0]))
    try {
        $root = $doc.RootElement
        if ($root.GetProperty('module').GetString() -ne $Module -or $root.GetProperty('version').GetString() -ne $Version) {
            throw "$($file[0]) isn't the data of $Module $Version."
        }
        foreach ($c in $root.GetProperty('cmdlets').EnumerateArray()) {
            $aliases = [System.Text.Json.JsonElement]::new()
            $has = $c.TryGetProperty('aliases', [ref]$aliases)
            $names[$c.GetProperty('name').GetString()] = @(if ($has) { $aliases.EnumerateArray() | ForEach-Object { $_.GetString() } })
        }
    } finally { $doc.Dispose() }
    $names
}

function Edit-Text([string] $Path, [string] $Pattern, [string] $Replacement) {
    # Replaces the only match in a text file's staged copy, making that copy first, and keeps its encoding. Returns the copy.
    $copy = Join-Path $staging (Split-Path $Path -Leaf)
    if (-not (Test-Path -LiteralPath $copy)) { [IO.File]::Copy($Path, $copy) }
    $bytes = [IO.File]::ReadAllBytes($copy)
    $bom = $bytes.Count -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [IO.File]::ReadAllText($copy)
    $found = [regex]::Matches($text, $Pattern)
    if ($found.Count -ne 1) { throw "Expected one match for $Pattern in $Path, found $($found.Count)." }
    $text = $text.Remove($found[0].Index, $found[0].Length).Insert($found[0].Index, $Replacement)
    [IO.File]::WriteAllText($copy, $text, [Text.UTF8Encoding]::new($bom))
    $copy
}

function Publish-Changes($Changes) {
    # Copies each staged Source to its Target, or deletes the Target when there's no Source. If one fails, puts back
    # everything already done.
    $undo = [Collections.Generic.Stack[object]]::new()
    $complete = $false
    try {
        foreach ($c in $Changes) {
            $backup = $null
            if (Test-Path -LiteralPath $c.Target) {
                $backup = Join-Path $staging "backup-$($undo.Count)"
                [IO.File]::Copy($c.Target, $backup)
            }
            $undo.Push(@{ Target = $c.Target; Backup = $backup })
            if ($c.Source) {
                $null = [IO.Directory]::CreateDirectory((Split-Path $c.Target))
                [IO.File]::Copy($c.Source, $c.Target, $true)
            } else { [IO.File]::Delete($c.Target) }
        }
        $complete = $true
    } finally {
        # Everything is tried before anything is reported: a warning can end the script, when the caller asks for that.
        $stuck = [Collections.Generic.List[string]]::new()
        if (-not $complete) {
            foreach ($u in $undo) {
                try { if ($u.Backup) { [IO.File]::Copy($u.Backup, $u.Target, $true) } else { [IO.File]::Delete($u.Target) } }
                catch {
                    # The file that couldn't be written is often the one that can't be put back, and then it never changed.
                    $unchanged = try { $u.Backup -and (Get-FileHash -LiteralPath $u.Backup).Hash -eq (Get-FileHash -LiteralPath $u.Target).Hash } catch { $false }
                    if (-not $unchanged) { $stuck.Add("$($u.Target) ($($u.Backup ?? 'new'))") }
                }
            }
        }
        # Folders left empty. git doesn't see them, so one that can't be deleted doesn't matter.
        foreach ($folder in @($undo | ForEach-Object { Split-Path $_.Target } | Sort-Object -Unique)) {
            try { if (-not [IO.Directory]::GetFileSystemEntries($folder).Count) { [IO.Directory]::Delete($folder) } } catch { $null = $_ }
        }
        if ($stuck) {
            $script:keepStaging = $true
            Write-Warning "These files couldn't be put back. What they were is in the files in brackets: $($stuck -join ', ')."
        }
    }
}

# --------------------------------------------------------------------------------------------------------------

$RepoRoot = $PSCmdlet.GetUnresolvedProviderPathFromPSPath($RepoRoot)
$ModulesPath = $PSCmdlet.GetUnresolvedProviderPathFromPSPath($ModulesPath)
$DataPath = $PSCmdlet.GetUnresolvedProviderPathFromPSPath($DataPath)
if (-not (Test-Path -LiteralPath $ModulesPath -PathType Container)) { throw "There's no folder $ModulesPath." }
$staging = Join-Path ([IO.Path]::GetTempPath()) "azv-refresh-$([guid]::NewGuid().ToString('N'))"
$null = [IO.Directory]::CreateDirectory($staging)
$keepStaging = $false
try {
    # The release: Az's version, the rollup's pins, and every module listed with them.
    if ($Tag -and $Tag -cnotmatch $tagPattern) { throw "$Tag isn't a release tag (v<version>-<Month><Year>, such as v17.1.0-December2026)." }
    $tagVersion = if ($Tag) { $Matches[1] }
    $az = Read-ReleaseManifest 'tools/Az/Az.psd1'
    $azPreview = Read-ReleaseManifest 'tools/AzPreview/AzPreview.psd1'
    $release = [string]$az['ModuleVersion']
    if ($Tag -and $tagVersion -ne $release) { throw "Tag $Tag is Az $tagVersion by its name, but its Az.psd1 has ModuleVersion $release." }
    if ([string]$azPreview['ModuleVersion'] -ne $release) { throw "Az.psd1 has ModuleVersion $release, but AzPreview.psd1 has $($azPreview['ModuleVersion'])." }
    $pins = Get-Pins $az 'Az.psd1'
    $listed = Get-Pins $azPreview 'AzPreview.psd1'
    $disagree = @(Get-Differences $pins $listed | Where-Object { $_.From })
    if ($disagree) { throw "AzPreview.psd1 doesn't have the module versions that Az.psd1 has:`n  $(Format-Differences $disagree)" }

    # What's recorded, and the releases to keep.
    $releasesFile = Join-Path $DataPath 'releases.json'
    $recorded = if (Test-Path -LiteralPath $releasesFile) { Read-Json $releasesFile } else { @{ releases = @(); preview = @{} } }
    $releases = @($recorded['releases'])
    $last = $releases | Sort-Object { [version]$_['version'] } -Descending | Select-Object -First 1
    $same = $releases | Where-Object { $_['version'] -eq $release }
    if (-not $same) { $releases += [ordered]@{ version = $release; modules = $pins } }
    elseif ($changed = @(Get-Differences $same['modules'] $pins)) {
        throw "$releasesFile already has Az $release with other module versions; a recorded release never changes:`n  $(Format-Differences $changed)"
    }
    $releases = @($releases | Sort-Object { [version]$_['version'] } -Descending | Select-Object -First $Keep)
    if ($releases[0]['version'] -ne $release) { throw "This is Az $release, older than $($releases[0]['version']) in $releasesFile." }
    $recordedPreview = New-Table
    foreach ($e in $recorded['preview'].GetEnumerator()) { $recordedPreview[$e.Key] = $e.Value }

    # The modules to read. Every rollup module must be there. A preview module that isn't keeps what's recorded.
    $toRead = [Collections.Generic.List[object]]::new()
    $missing = [Collections.Generic.List[string]]::new()
    $preview = New-Table
    $keptModules = [Collections.Generic.List[string]]::new()
    foreach ($m in $listed.GetEnumerator()) {
        $manifest = Find-Module $m.Key $m.Value
        $isPreview = -not $pins.ContainsKey($m.Key)
        if ($manifest) {
            $toRead.Add([pscustomobject]@{ Name = $m.Key; Version = $m.Value; Manifest = $manifest })
            if ($isPreview) { $preview[$m.Key] = $m.Value }
        } elseif (-not $isPreview) { $missing.Add("$($m.Key) $($m.Value)") }
        elseif ($recordedPreview.ContainsKey($m.Key)) {
            $preview[$m.Key] = $recordedPreview[$m.Key]
            $keptModules.Add($m.Key)
            Write-Warning "Preview module $($m.Key) $($m.Value) isn't in $ModulesPath. Kept its recorded version, $($recordedPreview[$m.Key])."
        } else { Write-Warning "Preview module $($m.Key) $($m.Value) isn't in $ModulesPath, and no version of it is recorded. Skipped it." }
    }
    if ($missing) { throw "These modules of Az $release aren't in $ModulesPath`: $($missing -join ', ')." }
    foreach ($e in $recordedPreview.GetEnumerator()) {
        if ($listed.ContainsKey($e.Key)) { continue }
        $preview[$e.Key] = $e.Value
        $keptModules.Add($e.Key)
        Write-Warning "Preview module $($e.Key) is no longer in AzPreview.psd1. Kept its recorded version, $($e.Value)."
    }

    # Read them, each in a process of its own. Not with ForEach-Object -Parallel: opening its runspaces changes PSModulePath
    # for the whole session.
    $child = Join-Path $staging 'read-module.ps1'
    [IO.File]::WriteAllText($child, $readModule.ToString(), $utf8)
    function Get-Literal([string] $Text) { "'$([System.Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($Text))'" }
    $queue = [Collections.Generic.Queue[object]]::new($toRead)
    $running = [Collections.Generic.List[object]]::new()
    $surveyOf = New-Table
    $failures = New-Table
    try {
        while ($queue.Count -or $running.Count) {
            while ($queue.Count -and $running.Count -lt $Parallel) {
                $m = $queue.Dequeue()
                $info = [Diagnostics.ProcessStartInfo]::new([Environment]::ProcessPath)
                # With &, not -File, which would run the child in the global scope: a dynamicparam block that reads a variable
                # it never set would then find the child's.
                $command = "& $(Get-Literal $child) -ModulesPath $(Get-Literal $ModulesPath) -Manifest $(Get-Literal $m.Manifest)" +
                " -Name $(Get-Literal $m.Name) -Version $(Get-Literal $m.Version) -OutPath $(Get-Literal $staging)"
                foreach ($a in '-NoProfile', '-NonInteractive', '-Command', $command) { $info.ArgumentList.Add($a) }
                $info.WorkingDirectory = [IO.Path]::GetTempPath() # not $staging, which then couldn't be deleted on Windows
                $info.RedirectStandardInput = $info.RedirectStandardOutput = $info.RedirectStandardError = $info.CreateNoWindow = $true
                $process = [Diagnostics.Process]::Start($info)
                $process.StandardInput.Close()
                $null = $process.StandardOutput.ReadToEndAsync()
                $running.Add(@{ Name = $m.Name; Process = $process; Errors = $process.StandardError.ReadToEndAsync(); Clock = [Diagnostics.Stopwatch]::StartNew() })
            }
            Start-Sleep -Milliseconds 50
            foreach ($r in @($running | Where-Object { $_.Process.HasExited -or $_.Clock.Elapsed -gt $readTimeout })) {
                $result = Join-Path $staging "$($r.Name).survey.json"
                if (-not $r.Process.HasExited) { $failures[$r.Name] = 'reading it took too long.'; continue }
                $null = $running.Remove($r)
                if (Test-Path -LiteralPath $result) {
                    $surveyOf[$r.Name] = Read-Json $result
                    if ($surveyOf[$r.Name]['error']) { $failures[$r.Name] = $surveyOf[$r.Name]['error'] }
                } else {
                    $detail = if ($r.Errors.Wait(5000)) { $r.Errors.Result.Trim() }
                    $failures[$r.Name] = "its process ended with exit code $($r.Process.ExitCode). $detail"
                }
            }
            if ($running | Where-Object { $failures.ContainsKey($_.Name) }) { break }
        }
    } finally { foreach ($r in $running) { try { $r.Process.Kill($true) } catch { $null = $_ } } }
    if ($failures.Count) { throw "These modules can't be read:`n  $(@($failures.GetEnumerator() | ForEach-Object { "$($_.Key): $($_.Value)" }) -join "`n  ")" }
    $surveys = @($surveyOf.GetEnumerator() | ForEach-Object Value)
    foreach ($m in $toRead) {
        $folder = [IO.Directory]::CreateDirectory((Join-Path $staging 'modules' $m.Name)).FullName
        [IO.File]::Move((Join-Path $staging "$($m.Name).module.json"), (Join-Path $folder "$($m.Version).json"))
    }

    # Names: every command and alias of the module versions to keep, those of the kept releases and the preview modules.
    $wanted = New-Table
    foreach ($table in @($releases | ForEach-Object { $_['modules'] }) + @(, $preview)) {
        foreach ($e in $table.GetEnumerator()) { $wanted["$($e.Key)/$($e.Value)"] = @($e.Key, $e.Value) }
    }
    $names = New-Table
    $keptCommands = [Collections.Generic.HashSet[string]]::new($ignoreCase)
    foreach ($e in $wanted.GetEnumerator()) {
        $module, $version = $e.Value
        foreach ($c in (Read-CommandNames $module $version).GetEnumerator()) {
            if ($module -in $keptModules) { $null = $keptCommands.Add($c.Key) }
            foreach ($n in @($c.Key) + $c.Value) {
                if (-not $names.ContainsKey($n)) { $names[$n] = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal) }
                $null = $names[$n].Add($module)
            }
        }
    }
    $namesOut = [ordered]@{}
    foreach ($e in $names.GetEnumerator()) {
        $modules = @($e.Value)
        $namesOut[$e.Key] = if ($modules.Count -eq 1) { $modules[0] } else { $modules }
    }

    # Dynamic parameters, from the rollup's modules only.
    $rollup = @($surveys | Where-Object { $pins.ContainsKey($_['module']) })
    $static = New-Table # parameter -> the cmdlets that have it as an ordinary one
    foreach ($s in $rollup) {
        foreach ($e in $s['static'].GetEnumerator()) {
            if (-not $static.ContainsKey($e.Key)) { $static[$e.Key] = [Collections.Generic.HashSet[string]]::new($ignoreCase) }
            $static[$e.Key].UnionWith([string[]]$e.Value)
        }
    }
    $commands = [Collections.Generic.HashSet[string]]::new([string[]]@($rollup | ForEach-Object { $_['commands'] }), $ignoreCase)
    $found = @($rollup | ForEach-Object { $_['dynamic'] })
    $uses = New-Table
    foreach ($p in $found) { $uses[$p['name']] = 1 + $(if ($uses.ContainsKey($p['name'])) { $uses[$p['name']] } else { 0 }) }
    [string[]] $always = @($uses.GetEnumerator() | Where-Object { $_.Value -ge $MinCommon -and -not $static.ContainsKey($_.Key) } | ForEach-Object Key)
    $dynamic = New-Table
    function Add-Dynamic([string] $Cmdlet, $Parameter) {
        # Returns whether it was added: not when it's always dynamic, or the cmdlet already has it.
        $name = $Parameter['name']
        if ($name -in $always) { return $false }
        if (-not $dynamic.ContainsKey($Cmdlet)) { $dynamic[$Cmdlet] = New-Table }
        if ($dynamic[$Cmdlet].ContainsKey($name)) { return $false }
        $new = [ordered]@{ name = $name; type = $Parameter['type'] }
        if ($Parameter['aliases']) { $new.aliases = @($Parameter['aliases']) }
        $new.sets = @($Parameter['sets'])
        $dynamic[$Cmdlet][$name] = $new
        $true
    }
    foreach ($p in $found) { $null = Add-Dynamic $p['cmdlet'] $p }

    # Parameters that take the remaining arguments, from every module.
    $remaining = New-Table
    function Add-Remaining([string] $Cmdlet, [string] $Parameter, $Sets) {
        if (-not $remaining.ContainsKey($Cmdlet)) { $remaining[$Cmdlet] = New-Table }
        if (-not $remaining[$Cmdlet].ContainsKey($Parameter)) { $remaining[$Cmdlet][$Parameter] = @($Sets) }
    }
    foreach ($s in $surveys) { foreach ($p in $s['remaining']) { Add-Remaining $p['cmdlet'] $p['name'] $p['sets'] } }

    # Keep what this run couldn't see: session-dependent parameters, and what's recorded of the kept preview modules.
    $dynamicFile = Join-Path $DataPath 'dynamic-parameters.json'
    if (Test-Path -LiteralPath $dynamicFile) {
        $before = Read-Json $dynamicFile
        $kept = [Collections.Generic.List[string]]::new()
        $dropped = [Collections.Generic.List[string]]::new()
        foreach ($c in $before['cmdlets'].GetEnumerator()) {
            if (-not $commands.Contains($c.Key)) { $dropped.Add($c.Key); continue }
            foreach ($p in $c.Value) {
                $isStatic = $static.ContainsKey($p['name']) -and $static[$p['name']].Contains($c.Key)
                if (-not $isStatic -and (Add-Dynamic $c.Key $p)) { $kept.Add("$($c.Key) -$($p['name'])") }
            }
        }
        if ($kept) { Write-Warning "Kept these recorded dynamic parameters, which this run didn't see: $($kept -join ', ')." }
        if ($dropped) { Write-Warning "Dropped the recorded dynamic parameters of these cmdlets, which Az $release doesn't have: $($dropped -join ', ')." }
        foreach ($c in $before['remainingArguments'].GetEnumerator()) {
            foreach ($p in $c.Value.GetEnumerator()) {
                if ($keptCommands.Contains($c.Key) -or "$($c.Key) -$($p.Key)" -in $kept) { Add-Remaining $c.Key $p.Key $p.Value }
            }
        }
    }
    $dynamicOut = [ordered]@{}
    foreach ($e in $dynamic.GetEnumerator()) { $dynamicOut[$e.Key] = @($e.Value.GetEnumerator() | ForEach-Object Value) }

    # Stage the other files, and list what changes.
    Write-Json $namesOut (Join-Path $staging 'names.json')
    Write-Json ([ordered]@{ releases = $releases; preview = $preview }) (Join-Path $staging 'releases.json')
    Write-Json ([ordered]@{
            az = $release
            modules = $pins.Count
            commands = [int]($rollup | ForEach-Object { @($_['commands']).Count } | Measure-Object -Sum).Sum
            alwaysDynamic = $always
            cmdlets = $dynamicOut
            remainingArguments = $remaining
        }) (Join-Path $staging 'dynamic-parameters.json')
    $changes = [Collections.Generic.List[object]]::new()
    $modulesFolder = Join-Path $DataPath 'modules'
    foreach ($e in $wanted.GetEnumerator()) {
        $target = Join-Path $modulesFolder "$($e.Key).json"
        if (-not (Test-Path -LiteralPath $target)) { $changes.Add(@{ Source = Join-Path $staging 'modules' "$($e.Key).json"; Target = $target }) }
    }
    $added = $changes.Count
    if (Test-Path -LiteralPath $modulesFolder) {
        foreach ($f in Get-ChildItem -LiteralPath $modulesFolder -Recurse -File -Filter '*.json') {
            if (-not $wanted.ContainsKey("$($f.Directory.Name)/$($f.BaseName)")) { $changes.Add(@{ Source = $null; Target = $f.FullName }) }
        }
    }
    $deleted = $changes.Count - $added
    foreach ($name in 'names.json', 'dynamic-parameters.json', 'releases.json') {
        $source = Join-Path $staging $name
        $target = Join-Path $DataPath $name
        if (-not (Test-SameText $source $target)) { $changes.Add(@{ Source = $source; Target = $target }) }
    }

    # The modules that changed since the newest recorded release, with the cmdlets added and removed.
    $changedModules = @()
    if ($last) {
        $old = New-Table
        $new = New-Table
        foreach ($table in $last['modules'], $recordedPreview) { foreach ($e in $table.GetEnumerator()) { $old[$e.Key] = $e.Value } }
        foreach ($table in $pins, $preview) { foreach ($e in $table.GetEnumerator()) { $new[$e.Key] = $e.Value } }
        $changedModules = @(Get-Differences $old $new)
        foreach ($m in $changedModules) {
            $had = if ($m.From) { Read-CommandNames $m.Module $m.From } else { New-Table }
            $has = if ($m.To) { Read-CommandNames $m.Module $m.To } else { New-Table }
            $line = "$($m.Module) $($m.From ?? '(none)') -> $($m.To ?? '(removed)')"
            $gained = @($has.GetEnumerator() | ForEach-Object Key | Where-Object { -not $had.ContainsKey($_) })
            $lost = @($had.GetEnumerator() | ForEach-Object Key | Where-Object { -not $has.ContainsKey($_) })
            if ($gained) { $line += "`n  added: $($gained -join ', ')" }
            if ($lost) { $line += "`n  removed: $($lost -join ', ')" }
            Write-Information $line -InformationAction Continue
        }
    }

    $newVersion = $null
    if ($BumpVersion -and $changes.Count) {
        $validator = Join-Path $RepoRoot 'tools' 'Az.Tools.Validator'
        $manifest = Join-Path $validator 'Az.Tools.Validator' 'Az.Tools.Validator.psd1'
        $props = Join-Path $validator 'Directory.Build.props'
        $changeLog = Join-Path $validator 'Az.Tools.Validator' 'ChangeLog.md'
        $current = [string](Read-Manifest $manifest)['ModuleVersion']
        $null = [version]$current # or it fails here
        [int[]] $numbers = $current.Split('.')
        $numbers[-1]++
        $newVersion = $numbers -join '.'
        $line = "* Updated the cmdlet metadata to Az $release"

        $null = Edit-Text $manifest "(?m)(?<=^ModuleVersion = ')$([regex]::Escape($current))(?=')" $newVersion
        $changes.Add(@{ Source = Edit-Text $manifest "(?<=\bReleaseNotes = ')(?:[^']|'')*(?=')" $line; Target = $manifest })
        $changes.Add(@{ Source = Edit-Text $props "(?<=<Version>)$([regex]::Escape($current))(?=</Version>)" $newVersion; Target = $props })
        # The new entry goes first in its section. Other changes add theirs at the end, so the two merge without a conflict.
        $text = [IO.File]::ReadAllText($changeLog)
        $section = [regex]::Match($text, '(?ms)^## Upcoming Release[ \t]*\r?$.*?(?=^## |\z)').Value
        if ($line -notin @($section -split '\r?\n' | ForEach-Object { $_.TrimEnd() })) {
            $newLine = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
            $changes.Add(@{ Source = Edit-Text $changeLog '(?m)(?<=^## Upcoming Release[ \t]*\r?\n)' "$line$newLine"; Target = $changeLog })
        }
    }

    Publish-Changes $changes
    [pscustomobject]@{
        Az = $release
        Releases = @($releases | ForEach-Object { $_['version'] }) -join ', '
        ModulesRead = $toRead.Count
        ModulesChanged = $changedModules.Count
        FilesAdded = $added
        FilesDeleted = $deleted
        Names = $names.Count
        PreviewModules = $preview.Count
        KeptPreviewModules = $keptModules -join ', '
        DataChanged = [bool]$changes.Count
        NewVersion = $newVersion
    }
} finally { if (-not $keepStaging) { Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue } }
