#!/usr/bin/env pwsh
#Requires -Version 7.3
<#
.SYNOPSIS
    Regenerates the cmdlet metadata that Az.Tools.Validator embeds, from tools/Tools.Common/SerializedCmdlets.

.DESCRIPTION
    Run after each Az release, with the release tags fetched (`git fetch origin --tags`: they live on the release
    branch, not on main). Reads SerializedCmdlets and tools/Az/Az.psd1 from the newest release tag, or -Tag, with git
    (never from the working tree or a branch: out-of-band releases change both on main without changing Az's version),
    adds that release to data/releases.json, keeps the newest -Keep releases (four by default, so that machines that
    update Az a release or two late are still checked exactly), and writes:

      data/modules/<Module>/<Version>.json  one file per module version, written once and never changed afterwards
                                            (one cmdlet per line, so `git diff --no-index` between versions reads well)
      data/names.json                       command and alias names -> module
      data/releases.json                    each kept release's pinned module versions and source commit, plus the
                                            preview modules (outside the Az rollup) of the newest release

    A release tag is v<version>-<Month><Year>, the month written out or abbreviated (v17.1.0-December2026,
    v11.3.0-Feb2024); other tags (v42.1, v10.0.0-RC1-May2023, preview tags) are ignored. The version in the tag's
    name must be the ModuleVersion in its Az.psd1. A release already in releases.json is never changed: if it's there
    with other pins or another SerializedCmdlets tree, the script stops.

    Module versions no longer used by a kept release, or by the newest release's preview modules, are deleted.
    Dynamic parameters come from data/dynamic-parameters.json (Update-DynamicParameters.ps1) and the template rule is
    applied when the data is loaded, so neither is written into the module files. When a new release is added, the
    script reports each module whose version changed since the previous release, with the cmdlets added and removed.

    -BootstrapRef reads older releases from their tags too. -UpdateRetired rewrites data/retired.json from the
    repository's history.

.NOTES
    Repository tooling: requires PowerShell 7.3 or later (whose ConvertFrom-Json -AsHashtable keeps the order of keys,
    so recorded releases are written back unchanged) and git. Reads git objects only; writes only under -DataPath.

.EXAMPLE
    ./Update-ValidatorData.ps1

.EXAMPLE
    ./Update-ValidatorData.ps1 -BootstrapRef v17.0.0-November2026, v16.5.0-November2026, v16.4.0-October2026 -UpdateRetired
#>
[CmdletBinding()]
param(
    [string] $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..' '..' '..')).Path,
    [string] $DataPath = (Join-Path $PSScriptRoot '..' 'data'),
    [string] $Tag,
    [ValidateRange(1, 12)] [int] $Keep = 4,
    [string[]] $BootstrapRef = @(),
    [switch] $UpdateRetired
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0

$serializedPath = 'tools/Tools.Common/SerializedCmdlets'
$tagPattern = '^v(\d+\.\d+\.\d+)-(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\d{4}$'
$common = [Collections.Generic.HashSet[string]]::new([string[]]@('Verbose', 'Debug', 'ErrorAction', 'WarningAction',
        'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable', 'InformationVariable', 'OutVariable',
        'OutBuffer', 'PipelineVariable', 'WhatIf', 'Confirm'), [StringComparer]::OrdinalIgnoreCase)
$cmdletPattern = '^[A-Za-z][A-Za-z0-9]*-[A-Za-z][A-Za-z0-9]*$'
$parameterPattern = '^[A-Za-z_][A-Za-z0-9_]*$'
$writerOptions = [System.Text.Json.JsonWriterOptions]@{ Encoder = [System.Text.Encodings.Web.JavaScriptEncoder]::UnsafeRelaxedJsonEscaping }
$docOptions = [System.Text.Json.JsonDocumentOptions]::new()
$utf8 = [Text.UTF8Encoding]::new($false)

function Invoke-Git([string[]] $Arguments) {
    $out = & git -C $RepoRoot @Arguments
    if ($LASTEXITCODE) { throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
    $out
}

function Get-GitBytes([string] $Ref, [string] $Path) {
    # Raw bytes of a file at a ref, without console decoding.
    $psi = [Diagnostics.ProcessStartInfo]::new('git', [string[]]@('-C', $RepoRoot, 'show', "${Ref}:$Path"))
    $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true; $psi.UseShellExecute = $false
    $p = [Diagnostics.Process]::Start($psi)
    $ms = [IO.MemoryStream]::new()
    $p.StandardOutput.BaseStream.CopyTo($ms)
    $err = $p.StandardError.ReadToEnd()
    $p.WaitForExit()
    if ($p.ExitCode) { throw "git show ${Ref}:$Path failed: $err" }
    , $ms.ToArray()
}

function Read-Manifest([byte[]] $Bytes) {
    # Parse a .psd1 as data, without running it.
    $tmp = [IO.Path]::Combine([IO.Path]::GetTempPath(), [IO.Path]::GetRandomFileName() + '.psd1')
    try { [IO.File]::WriteAllBytes($tmp, $Bytes); Import-PowerShellDataFile -LiteralPath $tmp }
    finally { Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue }
}

function Get-NewestTag {
    # The release tag with the highest version. Two tags for that version: stop rather than guess.
    $tags = @(Invoke-Git @('tag', '--list', 'v*') | ForEach-Object { if ($_ -match $tagPattern) { [pscustomobject]@{ Name = $_; Version = [version]$Matches[1] } } })
    if (-not $tags) { throw "No release tags (v<version>-<Month><Year>) in $RepoRoot. Run git fetch origin --tags." }
    $top = ($tags | Sort-Object Version -Descending | Select-Object -First 1).Version
    $same = @($tags | Where-Object { $_.Version -eq $top })
    if ($same.Count -gt 1) { throw "Several release tags for Az ${top}: $($same.Name -join ', '). Pass -Tag." }
    $same[0].Name
}

function Get-ReleaseSource([string] $Name) {
    # A release from its tag: the version, pins, files and provenance.
    if ($Name -notmatch $tagPattern) { throw "$Name isn't a release tag (v<version>-<Month><Year>, such as v17.1.0-December2026)." }
    $label = $Matches[1]
    try { $commit = (Invoke-Git @('rev-parse', '--verify', '--quiet', "refs/tags/$Name^{commit}")).Trim() }
    catch { throw "There's no tag $Name in $RepoRoot. Run git fetch origin --tags." }
    $manifest = Read-Manifest (Get-GitBytes $commit 'tools/Az/Az.psd1')
    if ([string]$manifest.ModuleVersion -ne $label) { throw "Tag $Name is Az $label by its name, but its Az.psd1 has ModuleVersion $($manifest.ModuleVersion)." }
    # In a fixed order, case-insensitive (as the committed data has them), whatever order git or the file system gives.
    $files = [string[]]@(Invoke-Git @('ls-tree', '--name-only', $commit, "$serializedPath/") | Where-Object { $_ -like '*.json' })
    [Array]::Sort($files, [StringComparer]::OrdinalIgnoreCase)
    $tree = (Invoke-Git @('rev-parse', "${commit}:$serializedPath")).Trim()
    $pins = [ordered]@{}
    foreach ($m in $manifest.RequiredModules | Sort-Object { $_['ModuleName'] }) { $pins[$m['ModuleName']] = [string]($m['RequiredVersion'] ?? $m['ModuleVersion']) }
    [pscustomobject]@{ Tag = $Name; Version = $label; Commit = $commit; Tree = $tree; Pins = $pins; Files = $files }
}

function Get-PinDifferences($Recorded, $Found) {
    $names = @(@($Recorded.Keys) + @($Found.Keys) | Sort-Object -Unique)
    @($names | Where-Object { [string]$Recorded[$_] -ne [string]$Found[$_] } | ForEach-Object {
            '{0} {1} -> {2}' -f $_, ($Recorded[$_] ?? '(none)'), ($Found[$_] ?? '(none)')
        })
}

function Get-Prop($el, [string] $name) {
    $v = [System.Text.Json.JsonElement]::new()
    if ($el.TryGetProperty($name, [ref]$v) -and $v.ValueKind -ne 'Null') { return $v }
    $null
}

function Write-ModuleFile([System.Text.Json.JsonElement] $Root, [string] $Path) {
    $module = $Root.GetProperty('ModuleName').GetString(); $version = $Root.GetProperty('ModuleVersion').GetString()
    $types = [Collections.Generic.List[string]]::new(); $typeIndex = @{}
    $lines = [Collections.Generic.List[string]]::new()
    foreach ($c in @($Root.GetProperty('Cmdlets').EnumerateArray() | Sort-Object { $_.GetProperty('Name').GetString() })) {
        $name = $c.GetProperty('Name').GetString()
        if ($name -cnotmatch $cmdletPattern) { throw "$module $version`: unexpected cmdlet name '$name'." }
        $ms = [IO.MemoryStream]::new(); $w = [System.Text.Json.Utf8JsonWriter]::new($ms, $writerOptions)
        $w.WriteStartObject(); $w.WriteString('name', $name)
        $al = Get-Prop $c 'AliasList'
        $aliases = @(if ($al -and $al.ValueKind -eq 'Array') { $al.EnumerateArray() | ForEach-Object { $_.GetString() } | Where-Object { $_ } | Sort-Object -Unique })
        foreach ($a in $aliases) { if ($a -cnotmatch $cmdletPattern) { throw "$module $version $name`: unexpected alias '$a'." } }
        if ($aliases.Count) { $w.WritePropertyName('aliases'); $w.WriteStartArray(); foreach ($a in $aliases) { $w.WriteStringValue($a) }; $w.WriteEndArray() }
        $def = Get-Prop $c 'DefaultParameterSetName'
        if ($def -and $def.GetString() -and $def.GetString() -ne '__AllParameterSets') { $w.WriteString('defaultSet', $def.GetString()) }
        if ((Get-Prop $c 'SupportsShouldProcess')?.ValueKind -eq 'True') { $w.WriteBoolean('shouldProcess', $true) }
        if ((Get-Prop $c 'SupportsPaging')?.ValueKind -eq 'True') { $w.WriteBoolean('paging', $true) }
        $params = @($c.GetProperty('Parameters').EnumerateArray() | Where-Object { -not $common.Contains($_.GetProperty('Name').GetString()) })
        $index = @{}; $i = 0
        $w.WritePropertyName('parameters'); $w.WriteStartArray()
        foreach ($p in $params) {
            $pn = $p.GetProperty('Name').GetString()
            if ($pn -cnotmatch $parameterPattern) { throw "$module $version $name`: unexpected parameter name '$pn'." }
            $index[$pn] = $i++
            $tn = $p.GetProperty('Type').GetProperty('Name').GetString()
            if (-not $typeIndex.ContainsKey($tn)) { $typeIndex[$tn] = $types.Count; $types.Add($tn) }
            $w.WriteStartObject(); $w.WriteString('name', $pn); $w.WriteNumber('type', $typeIndex[$tn])
            $pal = Get-Prop $p 'AliasList'
            $pa = @(if ($pal -and $pal.ValueKind -eq 'Array') { $pal.EnumerateArray() | ForEach-Object { $_.GetString() } | Where-Object { $_ } })
            if ($pa.Count) { $w.WritePropertyName('aliases'); $w.WriteStartArray(); foreach ($a in $pa) { $w.WriteStringValue($a) }; $w.WriteEndArray() }
            $vs = Get-Prop $p 'ValidateSet'
            if ($vs -and $vs.ValueKind -eq 'Array' -and $vs.GetArrayLength()) { $w.WritePropertyName('validateSet'); $w.WriteStartArray(); foreach ($a in $vs.EnumerateArray()) { $w.WriteStringValue($a.GetString()) }; $w.WriteEndArray() }
            $min = Get-Prop $p 'ValidateRangeMin'; if ($min) { $w.WriteString('min', $min.ToString()) }
            $max = Get-Prop $p 'ValidateRangeMax'; if ($max) { $w.WriteString('max', $max.ToString()) }
            if ((Get-Prop $p 'ValidateNotNullOrEmpty')?.ValueKind -eq 'True') { $w.WriteBoolean('notNullOrEmpty', $true) }
            $w.WriteEndObject()
        }
        $w.WriteEndArray()
        # The all-sets entry, plus each named-set entry that differs from it (SerializedCmdlets repeats all-sets
        # parameters in every named set). flags: 1 mandatory, 2 from pipeline by value, 4 by property name.
        $sets = [ordered]@{}; $allSets = @{}
        foreach ($s in $c.GetProperty('ParameterSets').EnumerateArray()) {
            $sn = $s.GetProperty('Name').GetString()
            $entries = [Collections.Generic.List[object]]::new()
            foreach ($sp in $s.GetProperty('Parameters').EnumerateArray()) {
                $n = $sp.GetProperty('ParameterMetadata').GetProperty('Name').GetString()
                if (-not $index.ContainsKey($n)) { continue }
                $flags = [int]$sp.GetProperty('Mandatory').GetBoolean() -bor (2 * [int]$sp.GetProperty('ValueFromPipeline').GetBoolean()) -bor (4 * [int]$sp.GetProperty('ValueFromPipelineByPropertyName').GetBoolean())
                $pos = $sp.GetProperty('Position').GetInt32(); if ($pos -lt 0) { $pos = -1 }
                $entries.Add(@($index[$n], $flags, $pos))
                if ($sn -eq '__AllParameterSets') { $allSets[$n] = "$flags|$pos" }
            }
            $sets[$sn] = $entries
        }
        $w.WritePropertyName('sets'); $w.WriteStartArray()
        foreach ($sn in $sets.Keys) {
            $w.WriteStartObject(); $w.WriteString('name', $sn); $w.WritePropertyName('parameters'); $w.WriteStartArray()
            foreach ($e in $sets[$sn]) {
                $pn = $params[$e[0]].GetProperty('Name').GetString()
                if ($sn -ne '__AllParameterSets' -and $allSets.ContainsKey($pn) -and $allSets[$pn] -eq "$($e[1])|$($e[2])") { continue }
                $w.WriteStartArray(); foreach ($x in $e) { $w.WriteNumberValue([int]$x) }; $w.WriteEndArray()
            }
            $w.WriteEndArray(); $w.WriteEndObject()
        }
        $w.WriteEndArray(); $w.WriteEndObject(); $w.Flush()
        $lines.Add($utf8.GetString($ms.ToArray()))
        $w.Dispose()
    }
    $head = [ordered]@{ module = $module; version = $version; types = @($types) } | ConvertTo-Json -Compress -Depth 3
    $text = $head.Substring(0, $head.Length - 1) + ',"cmdlets":[' + "`n" + ($lines -join ",`n") + "`n]}`n"
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    [IO.File]::WriteAllText($Path, $text, $utf8)
}

function Write-JsonFile($Value, [string] $Path) {
    [IO.File]::WriteAllText($Path, (($Value | ConvertTo-Json -Depth 6) -replace "`r`n", "`n") + "`n", $utf8)
}

# --------------------------------------------------------------------------------------------------------------
$modulesPath = Join-Path $DataPath 'modules'
New-Item -ItemType Directory -Force $modulesPath | Out-Null
$releasesFile = Join-Path $DataPath 'releases.json'
$existing = if (Test-Path $releasesFile) { Get-Content $releasesFile -Raw | ConvertFrom-Json -AsHashtable } else { @{ releases = @() } }

if (-not $Tag) { $Tag = Get-NewestTag }
$sources = [Collections.Generic.List[object]]::new()
$sources.Add((Get-ReleaseSource $Tag))
foreach ($r in $BootstrapRef) { $sources.Add((Get-ReleaseSource $r)) }
$newest = $sources[0]
$twice = @($sources | Group-Object Version | Where-Object Count -gt 1 | ForEach-Object Name)
if ($twice) { throw "Az $($twice -join ', ') is given more than once." }

# A release already recorded is kept exactly as it is; one recorded with other pins or another SerializedCmdlets tree
# means the data no longer describes what that release shipped: stop.
$releases = [Collections.Generic.List[object]]::new()
foreach ($s in $sources) {
    $recorded = @($existing.releases | Where-Object { $_['version'] -eq $s.Version })
    if (-not $recorded) {
        $releases.Add([ordered]@{ version = $s.Version; commit = $s.Commit; serializedCmdletsTree = $s.Tree; modules = $s.Pins })
        continue
    }
    $differences = @(Get-PinDifferences $recorded[0]['modules'] $s.Pins)
    if ($recorded[0]['serializedCmdletsTree'] -ne $s.Tree) { $differences += "SerializedCmdlets tree $($recorded[0]['serializedCmdletsTree']) -> $($s.Tree)" }
    if ($differences) { throw "$releasesFile already has Az $($s.Version), and $($s.Tag) differs; a recorded release never changes:`n  $($differences -join "`n  ")" }
    $releases.Add($recorded[0])
}
foreach ($r in $existing.releases) { if (-not ($releases | Where-Object { $_['version'] -eq $r['version'] })) { $releases.Add($r) } }
$releases = @($releases | Sort-Object { [version]$_['version'] } -Descending | Select-Object -First $Keep)
if ($releases[0]['version'] -ne $newest.Version) { throw "Tag $($newest.Tag) is Az $($newest.Version), older than $($releases[0]['version']) in releases.json." }

# Module versions to keep: every kept release's pins, plus the newest release's preview modules.
$wanted = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
foreach ($r in $releases) { foreach ($m in $r.modules.Keys) { [void]$wanted.Add("$m/$($r.modules[$m])") } }
$preview = [ordered]@{}
$generated = 0
foreach ($s in $sources) {
    foreach ($f in $s.Files) {
        $bytes = Get-GitBytes $s.Commit $f
        $doc = [System.Text.Json.JsonDocument]::Parse([System.ReadOnlyMemory[byte]]::new([byte[]]$bytes), $docOptions)
        try {
            $mod = $doc.RootElement.GetProperty('ModuleName').GetString(); $ver = $doc.RootElement.GetProperty('ModuleVersion').GetString()
            if ($s -eq $newest) {
                if (-not $newest.Pins.Contains($mod)) { $preview[$mod] = $ver; [void]$wanted.Add("$mod/$ver") }
                elseif ($newest.Pins[$mod] -ne $ver) { throw "Az.psd1 pins $mod $($newest.Pins[$mod]) but SerializedCmdlets has $ver." }
            }
            $target = Join-Path $modulesPath $mod "$ver.json"
            if ($wanted.Contains("$mod/$ver") -and -not (Test-Path $target)) { Write-ModuleFile $doc.RootElement $target; $generated++ }
        } finally { $doc.Dispose() }
    }
}
$missing = @($wanted | Where-Object { -not (Test-Path (Join-Path $modulesPath "$_.json")) })
if ($missing) { throw "No source for: $($missing -join ', '). Pass the release's tag with -BootstrapRef." }

# What changed since the previous newest release (pinned and preview modules), before old module versions are deleted.
function Get-CmdletNames([string] $Key) {
    $file = Join-Path $modulesPath "$Key.json"
    if (-not $Key -or -not (Test-Path $file)) { return @() }
    $doc = [System.Text.Json.JsonDocument]::Parse([System.ReadOnlyMemory[byte]][IO.File]::ReadAllBytes($file), $docOptions)
    try { @($doc.RootElement.GetProperty('cmdlets').EnumerateArray() | ForEach-Object { $_.GetProperty('name').GetString() }) } finally { $doc.Dispose() }
}
$changes = [Collections.Generic.List[object]]::new()
$previous = @($existing['releases'] | Sort-Object { [version]$_['version'] } -Descending | Select-Object -First 1)
if ($previous.Count -and $previous[0]['version'] -ne $newest.Version) {
    $before = @{}; $after = @{}
    foreach ($m in $previous[0]['modules'].Keys) { $before[$m] = $previous[0]['modules'][$m] }
    if ($existing['preview']) { foreach ($m in $existing['preview'].Keys) { $before[$m] = $existing['preview'][$m] } }
    foreach ($m in $newest.Pins.Keys) { $after[$m] = $newest.Pins[$m] }
    foreach ($m in $preview.Keys) { $after[$m] = $preview[$m] }
    foreach ($m in @($before.Keys) + @($after.Keys) | Sort-Object -Unique) {
        if ($before[$m] -eq $after[$m]) { continue }
        $old = @(Get-CmdletNames $(if ($before[$m]) { "$m/$($before[$m])" }))
        $new = @(Get-CmdletNames $(if ($after[$m]) { "$m/$($after[$m])" }))
        $changes.Add([pscustomobject]@{
            Module = $m; From = $before[$m]; To = $after[$m]
            Added = @($new | Where-Object { $_ -notin $old } | Sort-Object); Removed = @($old | Where-Object { $_ -notin $new } | Sort-Object)
        })
    }
    foreach ($c in $changes) {
        $line = '{0} {1} -> {2}' -f $c.Module, ($c.From ?? '(none)'), ($c.To ?? '(removed)')
        if ($c.Added.Count) { $line += "`n  added: " + ($c.Added -join ', ') }
        if ($c.Removed.Count) { $line += "`n  removed: " + ($c.Removed -join ', ') }
        Write-Information $line -InformationAction Continue
    }
}

$removed = 0
foreach ($f in Get-ChildItem $modulesPath -Recurse -Filter '*.json') {
    if (-not $wanted.Contains("$($f.Directory.Name)/$($f.BaseName)")) { Remove-Item -LiteralPath $f.FullName; $removed++ }
}
Get-ChildItem $modulesPath -Directory | Where-Object { -not (Get-ChildItem $_.FullName) } | Remove-Item

# Names: every command and alias in the kept module versions.
$names = [Collections.Generic.SortedDictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($key in $wanted) {
    $mod = $key.Split('/')[0]
    $bytes = [IO.File]::ReadAllBytes((Join-Path $modulesPath "$key.json"))
    $doc = [System.Text.Json.JsonDocument]::Parse([System.ReadOnlyMemory[byte]]$bytes, $docOptions)
    try {
        foreach ($c in $doc.RootElement.GetProperty('cmdlets').EnumerateArray()) {
            $all = @($c.GetProperty('name').GetString())
            $a = Get-Prop $c 'aliases'; if ($a) { $all += @($a.EnumerateArray() | ForEach-Object { $_.GetString() }) }
            foreach ($n in $all) {
                if (-not $names.ContainsKey($n)) { $names[$n] = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal) }
                [void]$names[$n].Add($mod)
            }
        }
    } finally { $doc.Dispose() }
}
$namesOut = [ordered]@{}
foreach ($k in $names.Keys) { $v = @($names[$k]); $namesOut[$k] = if ($v.Count -eq 1) { $v[0] } else { $v } }
Write-JsonFile $namesOut (Join-Path $DataPath 'names.json')
Write-JsonFile ([ordered]@{ releases = @($releases); preview = $preview }) $releasesFile

if ($UpdateRetired) {
    # Azure Service Management names: the Azure and Azure.Storage manifests before ServiceManagement left this repository.
    $removal = (Invoke-Git @('log', '-1', '--diff-filter=D', '--format=%H', '--', 'src/ServiceManagement/Azure.psd1')).Trim()
    $ref = (Invoke-Git @('rev-parse', "$removal^")).Trim()
    $azure = Read-Manifest (Get-GitBytes $ref 'src/ServiceManagement/Azure.psd1')
    $storage = Read-Manifest (Get-GitBytes $ref 'src/Storage/Commands.Storage/Azure.Storage.psd1')
    $asm = @(@($azure.CmdletsToExport) + @($azure.AliasesToExport) + @($storage.CmdletsToExport) + @($storage.AliasesToExport) |
        Where-Object { $_ } | Sort-Object -Unique)
    Write-JsonFile ([ordered]@{
            source = [ordered]@{ commit = $ref; files = @('src/ServiceManagement/Azure.psd1', 'src/Storage/Commands.Storage/Azure.Storage.psd1')
                versions = [ordered]@{ Azure = [string]$azure.ModuleVersion; 'Azure.Storage' = [string]$storage.ModuleVersion } }
            azureServiceManagement = $asm
        }) (Join-Path $DataPath 'retired.json')
}

[pscustomobject]@{
    Tag = $newest.Tag; Newest = $newest.Version
    Releases = ($releases | ForEach-Object { $_['version'] }) -join ', '
    ModuleVersions = $wanted.Count; Generated = $generated; Removed = $removed; Names = $names.Count; Preview = $preview.Count
    ModulesChanged = $changes.Count
}
