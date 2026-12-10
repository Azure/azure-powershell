# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------

function Assert-DocumentDBModelCondition {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) { throw $Message }
}

function Select-DocumentDBSingleModelMember {
    param([object[]] $Members, [string] $Description)
    Assert-DocumentDBModelCondition ($Members.Count -eq 1) "Expected exactly one $Description."
    return $Members[0]
}

function Get-DocumentDBModelSerializer {
    param([type] $ModelType)
    $from = @($ModelType.GetMethods() | Where-Object {
        $_.Name -ceq 'FromJsonString' -and $_.IsStatic -and
        $_.GetParameters().Count -eq 1 -and
        $_.GetParameters()[0].ParameterType -eq [string]
    })
    $to = @($ModelType.GetMethods() | Where-Object {
        $_.Name -ceq 'ToJson' -and -not $_.IsStatic -and
        $_.GetParameters().Count -eq 2 -and
        $_.GetParameters()[1].ParameterType.IsEnum
    })
    $fromMethod = Select-DocumentDBSingleModelMember $from 'FromJsonString(string) method'
    $toMethod = Select-DocumentDBSingleModelMember $to 'ToJson(container, mode) method'
    $modeType = $toMethod.GetParameters()[1].ParameterType
    foreach ($mode in @('IncludeRead', 'IncludeCreate', 'IncludeUpdate')) {
        Assert-DocumentDBModelCondition ([Enum]::GetNames($modeType) -ccontains $mode) `
            "The generated serializer is missing $mode."
    }
    return [pscustomobject]@{
        Type = $ModelType
        From = $fromMethod
        To = $toMethod
        ModeType = $modeType
    }
}

function ConvertTo-DocumentDBGeneratedModel {
    param($Serializer, [string] $Json)
    $model = $Serializer.From.Invoke($null, [object[]]@($Json))
    Assert-DocumentDBModelCondition ($null -ne $model -and $model.GetType() -eq $Serializer.Type) `
        'Deserialization did not return the discovered concrete model.'
    return ,$model
}

function ConvertFrom-DocumentDBGeneratedModel {
    param($Serializer, $Model, [string] $Mode)
    $flags = [Enum]::Parse($Serializer.ModeType, $Mode)
    $node = $Serializer.To.Invoke($Model, [object[]]@($null, $flags))
    Assert-DocumentDBModelCondition ($null -ne $node) 'The generated serializer returned null.'
    return $node.ToString()
}

function Initialize-DocumentDBFailoverModelTest {
    [CmdletBinding()]
    param(
        [ValidateNotNullOrEmpty()]
        [ValidateScript({ -not [string]::IsNullOrWhiteSpace($_) })]
        [string] $CandidateModulePath,

        [ValidateNotNullOrEmpty()]
        [ValidatePattern('^[0-9A-Fa-f]{64}$')]
        [string] $ExpectedAssemblySha256
    )
    $candidateWasSupplied = $PSBoundParameters.ContainsKey('CandidateModulePath')
    $expectedHashWasSupplied = $PSBoundParameters.ContainsKey('ExpectedAssemblySha256')
    $loadedModules = @(Get-Module -All -Name Az.DocumentDB)
    Assert-DocumentDBModelCondition ($loadedModules.Count -gt 0) `
        'The built public Az.DocumentDB module must already be loaded.'
    $assembly = Select-DocumentDBSingleModelMember @([AppDomain]::CurrentDomain.GetAssemblies() |
        Where-Object { $_.GetName().Name -ceq 'Az.DocumentDB.private' }) `
        'loaded generated private assembly'

    if (-not $candidateWasSupplied) {
        $CandidateModulePath = Join-Path (Split-Path -Parent $PSScriptRoot) 'Az.DocumentDB.psd1'
    }
    $resolvedManifest = Resolve-Path -LiteralPath $CandidateModulePath -ErrorAction Stop
    Assert-DocumentDBModelCondition ($resolvedManifest.Provider.Name -ceq 'FileSystem') `
        'The selected manifest must be a filesystem path.'
    $manifestPath = $resolvedManifest.ProviderPath
    $moduleRoot = Split-Path -Parent $manifestPath
    Assert-DocumentDBModelCondition ([IO.Path]::GetFileName($manifestPath) -ceq 'Az.DocumentDB.psd1') `
        'Select the built Az.DocumentDB manifest, not an installed module name.'
    $manifest = Import-PowerShellDataFile -LiteralPath $manifestPath
    $scriptDeclarations = @{}
    $rootDeclaration = $manifest['RootModule']
    if (-not [string]::IsNullOrWhiteSpace([string]$rootDeclaration)) {
        Assert-DocumentDBModelCondition ($rootDeclaration -is [string] -and
            [IO.Path]::GetFileName($rootDeclaration) -ceq 'Az.DocumentDB.psm1') `
            'The selected manifest must declare the expected public root script.'
        $scriptDeclarations['Root'] = $rootDeclaration
    }
    $nestedDeclarations = @($manifest['NestedModules'] | Where-Object {
        $_ -is [string] -and [IO.Path]::GetFileName($_) -ceq 'Az.DocumentDB.psm1'
    })
    Assert-DocumentDBModelCondition ($nestedDeclarations.Count -le 1) `
        'The selected manifest declares ambiguous public nested scripts.'
    if ($nestedDeclarations.Count -eq 1) {
        $scriptDeclarations['Nested'] = $nestedDeclarations[0]
    }
    Assert-DocumentDBModelCondition ($scriptDeclarations.Count -gt 0) `
        'The selected manifest must declare a public root or nested script.'

    $scriptPaths = @{}
    $scriptModules = @{}
    foreach ($role in @('Root', 'Nested')) {
        if (-not $scriptDeclarations.ContainsKey($role)) { continue }
        $scriptPath = (Resolve-Path -LiteralPath (Join-Path $moduleRoot $scriptDeclarations[$role]) `
            -ErrorAction Stop).ProviderPath
        Assert-DocumentDBModelCondition ($scriptPath.StartsWith(
            $moduleRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) `
            'The declared public script must belong to the selected module.'
        Assert-DocumentDBModelCondition ($scriptPaths.Values -notcontains $scriptPath) `
            'The public root and nested declarations must identify distinct scripts.'
        $scriptPaths[$role] = $scriptPath
        $scriptModules[$role] = Select-DocumentDBSingleModelMember @($loadedModules | Where-Object {
            $_.ModuleType -eq [System.Management.Automation.ModuleType]::Script -and
            [IO.Path]::GetFullPath($_.Path) -eq $scriptPath -and
            [IO.Path]::GetFullPath($_.ModuleBase) -eq $moduleRoot
        }) "loaded public $role script matching the selected manifest declaration"
    }
    $manifestModules = @($loadedModules | Where-Object {
        $_.ModuleType -eq [System.Management.Automation.ModuleType]::Manifest -and
        [IO.Path]::GetFullPath($_.Path) -eq $manifestPath
    })
    if ($manifestModules.Count -gt 0) {
        $loadedModule = Select-DocumentDBSingleModelMember $manifestModules `
            'loaded owner of the selected public manifest'
    } else {
        # A RootModule manifest is represented by its script module after import.
        Assert-DocumentDBModelCondition ($scriptModules.ContainsKey('Root')) `
            'The selected nested-module manifest must have a matching loaded manifest owner.'
        $loadedModule = $scriptModules['Root']
    }
    if ($scriptModules.ContainsKey('Nested')) {
        $null = Select-DocumentDBSingleModelMember @($loadedModule.NestedModules |
            Where-Object {
                $_.ModuleType -eq [System.Management.Automation.ModuleType]::Script -and
                [IO.Path]::GetFullPath($_.Path) -eq $scriptPaths['Nested'] -and
                [IO.Path]::GetFullPath($_.ModuleBase) -eq $moduleRoot
            }) 'declared public script nested under the selected manifest owner'
    }
    Assert-DocumentDBModelCondition ([IO.Path]::GetFullPath($loadedModule.ModuleBase) -eq $moduleRoot -and
        $loadedModule.Guid -eq [guid]($manifest['GUID']) -and
        $loadedModule.Version -eq [version]($manifest['ModuleVersion'])) `
        'The loaded public owner does not match the selected manifest identity.'
    foreach ($command in @('Get-AzDocumentDBMongoCluster', 'Get-AzDocumentDBReplica')) {
        Assert-DocumentDBModelCondition (@($manifest.FunctionsToExport) -ccontains $command) `
            "The selected manifest does not export $command."
        Assert-DocumentDBModelCondition ($loadedModule.ExportedCommands.ContainsKey($command)) `
            "The loaded public module does not export $command."
    }
    $relativeAssembly = Select-DocumentDBSingleModelMember @($manifest.RequiredAssemblies |
        Where-Object { [IO.Path]::GetFileName($_) -ceq 'Az.DocumentDB.private.dll' }) `
        'generated private assembly declaration'
    $assemblyPath = (Resolve-Path -LiteralPath (Join-Path $moduleRoot $relativeAssembly)).ProviderPath
    Assert-DocumentDBModelCondition ($assemblyPath.StartsWith(
        $moduleRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) `
        'The private assembly must belong to the selected module.'
    Assert-DocumentDBModelCondition ([IO.Path]::GetFullPath($assembly.Location) -eq $assemblyPath) `
        'The loaded model assembly is not from the selected build.'
    $observedAssemblySha256 = (Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
    if ($expectedHashWasSupplied) {
        Assert-DocumentDBModelCondition ($observedAssemblySha256 -eq $ExpectedAssemblySha256) `
            'The candidate assembly does not match the supplied build pin.'
    }
    $publicTypes = @($assembly.GetExportedTypes())
    $commands = @()
    foreach ($type in $publicTypes) {
        foreach ($attribute in $type.GetCustomAttributes(
            [System.Management.Automation.CmdletAttribute], $false)) {
            if ($attribute.VerbName -ceq 'Get' -and
                $attribute.NounName -cmatch '^AzDocumentDB(MongoCluster|Replica)_') {
                $outputTypes = @($type.GetCustomAttributes(
                    [System.Management.Automation.OutputTypeAttribute], $false) |
                    ForEach-Object { $_.Type } | ForEach-Object { $_.Type })
                $outputType = Select-DocumentDBSingleModelMember $outputTypes 'public output type'
                Assert-DocumentDBModelCondition ($null -ne $outputType -and
                    $outputType.IsInterface -and $outputType.Assembly -eq $assembly) `
                    'The response interface must come from the selected generated assembly.'
                $paths = @($type.GetCustomAttributes($false) | Where-Object {
                    $_.GetType().Name -ceq 'HttpPathAttribute'
                })
                Assert-DocumentDBModelCondition ($paths.Count -gt 0) `
                    'Generated API-version metadata is required.'
                foreach ($path in $paths) {
                    Assert-DocumentDBModelCondition ($path.ApiVersion -ceq '2026-10-15-preview') `
                        'These model tests require a generated October API candidate.'
                }
                $commands += [pscustomobject]@{
                    Name = $attribute.NounName
                    OutputType = $outputType
                }
            }
        }
    }
    foreach ($name in @('AzDocumentDBMongoCluster_Get', 'AzDocumentDBMongoCluster_GetViaIdentity',
        'AzDocumentDBMongoCluster_List', 'AzDocumentDBMongoCluster_List1', 'AzDocumentDBReplica_List')) {
        $null = Select-DocumentDBSingleModelMember @($commands | Where-Object {
            $_.Name -ceq $name
        }) "$name declaration"
    }
    $clusterInterface = Select-DocumentDBSingleModelMember @($commands | Where-Object {
        $_.Name -clike 'AzDocumentDBMongoCluster_*'
    } | ForEach-Object { $_.OutputType } | Select-Object -Unique) 'shared cluster output interface'
    $replicaInterface = Select-DocumentDBSingleModelMember @($commands | Where-Object {
        $_.Name -ceq 'AzDocumentDBReplica_List'
    } | ForEach-Object { $_.OutputType }) 'replica output interface'
    $shapes = @{}
    foreach ($entry in @(
        @{ Kind = 'Cluster'; Interface = $clusterInterface },
        @{ Kind = 'Replica'; Interface = $replicaInterface }
    )) {
        $modelType = Select-DocumentDBSingleModelMember @($publicTypes | Where-Object {
            $_.IsClass -and -not $_.IsAbstract -and $entry.Interface.IsAssignableFrom($_) -and
            $null -ne $_.GetMethod('FromJsonString', [type[]]@([string]))
        }) "$($entry.Kind) concrete model"
        $listType = Select-DocumentDBSingleModelMember @($publicTypes | Where-Object {
            if (-not $_.IsClass -or $_.IsAbstract) { return $false }
            $value = $_.GetProperty('Value')
            if ($null -eq $value -or $null -eq $_.GetProperty('NextLink')) { return $false }
            $sequence = $value.PropertyType
            $element = $null
            if ($sequence.IsArray) { $element = $sequence.GetElementType() }
            elseif ($sequence.IsGenericType -and $sequence.GetGenericArguments().Count -eq 1) {
                $element = $sequence.GetGenericArguments()[0]
            }
            return $element -eq $entry.Interface -and
                $null -ne $_.GetMethod('FromJsonString', [type[]]@([string]))
        }) "$($entry.Kind) list envelope"
        $publicMode = Select-DocumentDBSingleModelMember @($entry.Interface.GetProperties() |
            Where-Object {
                $_.Name -match 'Failover' -and
                @($_.GetCustomAttributes($false) | Where-Object {
                    $_.GetType().Name -ceq 'InfoAttribute' -and $_.SerializedName -ceq 'mode'
                }).Count -eq 1
            }) "$($entry.Kind) public failover mode property"
        $modeProperty = $modelType.GetProperty($publicMode.Name)
        Assert-DocumentDBModelCondition ($null -ne $modeProperty -and $modeProperty.CanRead) `
            'The public failover mode must be readable.'
        $computeProperty = $modelType.GetProperty('ComputeTier')
        Assert-DocumentDBModelCondition ($null -ne $computeProperty -and $computeProperty.CanWrite) `
            'The baseline compute-tier property must remain writable.'
        $shapes[$entry.Kind] = [pscustomobject]@{
            Kind = $entry.Kind
            IsList = $false
            Serializer = Get-DocumentDBModelSerializer $modelType
            ModeProperty = $modeProperty
            ComputeProperty = $computeProperty
        }
        $shapes[$entry.Kind + 'List'] = [pscustomobject]@{
            Kind = $entry.Kind
            IsList = $true
            Serializer = Get-DocumentDBModelSerializer $listType
            ModeProperty = $modeProperty
            ComputeProperty = $computeProperty
        }
    }
    return [pscustomobject]@{
        Shapes = $shapes
        CandidateModulePath = $manifestPath
        CandidatePathSource = if ($candidateWasSupplied) { 'CallerSupplied' } else { 'AdjacentBuiltManifest' }
        AssemblyPath = $assemblyPath
        AssemblySha256 = $observedAssemblySha256
        AssemblyHashSource = if ($expectedHashWasSupplied) {
            'CallerSuppliedAndMatched'
        } else { 'ObservedForMutationDetectionOnly' }
    }
}

function New-DocumentDBFailoverModelFixture {
    param([string] $State, [string] $Kind, [int] $Index)
    $properties = [ordered]@{ compute = [ordered]@{ tier = 'M30' } }
    if ($State -eq 'EmptyObject') {
        $properties['serviceManagedFailover'] = [ordered]@{}
    }
    elseif ($State -ne 'Omitted') {
        $properties['serviceManagedFailover'] = [ordered]@{ mode = $State }
    }
    $item = [ordered]@{
        id = "/synthetic/offline/$Kind/$Index"
        name = "offline-$Kind-$Index"
        properties = $properties
    }
    if ($Kind -eq 'Cluster') { $item['location'] = 'synthetic-location' }
    return $item
}

function Assert-DocumentDBFailoverModelWire {
    param($Item, [string] $State)
    $properties = Select-DocumentDBSingleModelMember @($Item.PSObject.Properties |
        Where-Object { $_.Name -ceq 'properties' }) 'properties object'
    $members = @($properties.Value.PSObject.Properties | Where-Object {
        $_.Name -match 'Failover'
    })
    if ($State -eq 'Omitted') {
        Assert-DocumentDBModelCondition ($members.Count -eq 0) `
            'Omitted failover configuration must not be inserted.'
        return
    }
    if ($State -eq 'EmptyObject' -and $members.Count -eq 0) {
        # The generated AddIf helper omits empty JSON objects without inventing a mode.
        return
    }
    $member = Select-DocumentDBSingleModelMember $members 'failover object'
    Assert-DocumentDBModelCondition ($member.Name -ceq 'serviceManagedFailover') `
        'The failover wire property has changed casing or nesting.'
    Assert-DocumentDBModelCondition ($member.Value -is [pscustomobject]) `
        'Failover configuration must serialize as an object.'
    $keys = @($member.Value.PSObject.Properties)
    if ($State -eq 'EmptyObject') {
        Assert-DocumentDBModelCondition ($keys.Count -eq 0) `
            'An omitted mode must not acquire a default.'
        return
    }
    Assert-DocumentDBModelCondition ($keys.Count -eq 1 -and $keys[0].Name -ceq 'mode') `
        'The mode wire property must have its exact name without extra fields.'
    Assert-DocumentDBModelCondition ($keys[0].Value -is [string] -and
        $keys[0].Value -ceq $State) 'The failover mode string was changed or lost.'
}

function Invoke-DocumentDBFailoverModelCase {
    param($Shape, [string[]] $States)
    $fixtures = @()
    for ($i = 0; $i -lt $States.Count; $i++) {
        $fixtures += New-DocumentDBFailoverModelFixture $States[$i] $Shape.Kind $i
    }
    $fixture = if ($Shape.IsList) { [ordered]@{ value = @($fixtures) } } else { $fixtures[0] }
    $json = ConvertTo-Json -InputObject $fixture -Depth 20 -Compress
    $model = ConvertTo-DocumentDBGeneratedModel $Shape.Serializer $json
    $readJson = ConvertFrom-DocumentDBGeneratedModel $Shape.Serializer $model 'IncludeRead'
    $read = ConvertFrom-Json -InputObject $readJson
    $roundTrip = ConvertTo-DocumentDBGeneratedModel $Shape.Serializer $readJson
    $secondRead = ConvertFrom-Json -InputObject (
        ConvertFrom-DocumentDBGeneratedModel $Shape.Serializer $roundTrip 'IncludeRead')
    if ($Shape.IsList) {
        Assert-DocumentDBModelCondition ($read.value -is [array] -and
            $read.value.Count -eq $States.Count -and $secondRead.value -is [array] -and
            $secondRead.value.Count -eq $States.Count) 'A list round-trip changed its array shape.'
        Assert-DocumentDBModelCondition (@($model.Value).Count -eq $States.Count -and
            @($roundTrip.Value).Count -eq $States.Count) 'A typed list changed its item count.'
        $actualItems = @($read.value)
        $roundTripItems = @($secondRead.value)
        $typedItems = @($model.Value)
        $typedRoundTripItems = @($roundTrip.Value)
    }
    else {
        $actualItems = @($read)
        $roundTripItems = @($secondRead)
        $typedItems = @($model)
        $typedRoundTripItems = @($roundTrip)
    }
    for ($i = 0; $i -lt $States.Count; $i++) {
        foreach ($actual in @($actualItems[$i], $roundTripItems[$i])) {
            Assert-DocumentDBFailoverModelWire $actual $States[$i]
            Assert-DocumentDBModelCondition ($actual.id -ceq $fixtures[$i].id -and
                $actual.name -ceq $fixtures[$i].name) 'A read round-trip changed resource identity.'
            Assert-DocumentDBModelCondition ($actual.properties.compute.tier -ceq 'M30') `
                'A read round-trip lost unrelated compute configuration.'
        }
        # Inspect wire output first: generated property getters may allocate nested objects.
        foreach ($typed in @($typedItems[$i], $typedRoundTripItems[$i])) {
            $mode = $Shape.ModeProperty.GetValue($typed, $null)
            if ($States[$i] -in @('Omitted', 'EmptyObject')) {
                Assert-DocumentDBModelCondition ($null -eq $mode -or [string]$mode -ceq '') `
                    'The public mode property acquired an unrequested default.'
            }
            else {
                Assert-DocumentDBModelCondition ([string]$mode -ceq $States[$i]) `
                    'The public mode property did not preserve the service value.'
            }
        }
    }
    if (-not $Shape.IsList -and $Shape.Kind -eq 'Cluster') {
        foreach ($mode in @('IncludeCreate', 'IncludeUpdate', 'IncludeCreate, IncludeUpdate')) {
            $writeModel = ConvertTo-DocumentDBGeneratedModel $Shape.Serializer $json
            $Shape.ComputeProperty.SetValue($writeModel, 'M40', $null)
            $writeJson = ConvertFrom-DocumentDBGeneratedModel $Shape.Serializer $writeModel $mode
            $writeRoundTrip = ConvertTo-DocumentDBGeneratedModel $Shape.Serializer $writeJson
            $writeAgainJson = ConvertFrom-DocumentDBGeneratedModel $Shape.Serializer $writeRoundTrip $mode
            foreach ($serialized in @($writeJson, $writeAgainJson)) {
                $write = ConvertFrom-Json -InputObject $serialized
                Assert-DocumentDBFailoverModelWire $write $States[0]
                Assert-DocumentDBModelCondition ($write.properties.compute.tier -ceq 'M40') `
                    'The unrelated compute mutation was not preserved.'
                Assert-DocumentDBModelCondition (@($write.PSObject.Properties | Where-Object {
                    $_.Name -in @('id', 'name')
                }).Count -eq 0) 'Read-only resource identity leaked into write serialization.'
            }
        }
    }
}
