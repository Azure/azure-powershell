# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------

# Normal discovery uses the active Pester TestDrive. A private runner can supply an
# existing filesystem root; this suite creates and cleans only its own child directory.
#Requires -Version 5.1
param(
    [Parameter()]
    [ValidateNotNullOrEmpty()]
    [ValidateScript({ -not [string]::IsNullOrWhiteSpace($_) })]
    [string] $ArtifactDirectory
)

$rawJsonArtifactDirectorySupplied = $PSBoundParameters.ContainsKey('ArtifactDirectory')
$rawJsonCases = foreach ($inputParameter in @('JsonString', 'JsonFilePath')) {
    foreach ($shape in @(
        @{ Name = 'Enabled'; Mode = 'Enabled'; BodyApi = '2099-12-31-preview' }
        @{ Name = 'Disabled'; Mode = 'Disabled'; BodyApi = '2026-09-01' }
        @{ Name = 'FutureMode'; Mode = 'FutureMode'; BodyApi = '1900-01-01-preview' }
        @{ Name = 'Omitted'; Mode = $null; BodyApi = $null }
    )) {
        @{
            InputParameter = $inputParameter
            CaseName = $shape.Name
            Mode = $shape.Mode
            BodyApi = $shape.BodyApi
        }
    }
}

Describe 'New-AzDocumentDBMongoCluster raw JSON request contract' {
    BeforeAll {
        $script:rawJsonState = $null
        $script:rawJsonInputDirectory = $null
        $publicModules = @(Get-Module -Name Az.DocumentDB | Where-Object {
            $_.ExportedCommands.ContainsKey('New-AzDocumentDBMongoCluster')
        })
        if ($publicModules.Count -eq 0) {
            throw 'Import the built Az.DocumentDB module in the guarded offline runner before running request tests.'
        }
        if ($rawJsonArtifactDirectorySupplied) {
            $inputRoot = $ArtifactDirectory
        }
        else {
            $testDrive = Get-PSDrive -Name TestDrive -PSProvider FileSystem -ErrorAction Stop
            if ([string]::IsNullOrWhiteSpace($testDrive.Root)) {
                throw 'An active filesystem Pester TestDrive is required when ArtifactDirectory is omitted.'
            }
            $inputRoot = $testDrive.Root
        }
        $root = Get-Item -LiteralPath $inputRoot -ErrorAction Stop
        if (-not $root.PSIsContainer -or $root.PSProvider.Name -ne 'FileSystem') {
            throw 'ArtifactDirectory must resolve to an existing filesystem directory.'
        }
        $childPath = Join-Path $root.FullName ('documentdb-raw-json-' + [guid]::NewGuid().ToString('N'))
        $child = New-Item -ItemType Directory -Path $childPath -ErrorAction Stop
        $script:rawJsonInputDirectory = $child.FullName
        . (Join-Path $PSScriptRoot 'DocumentDB.RequestTestHelpers.ps1')
        $script:rawJsonState = Initialize-DocumentDBRequestTest
        $script:rawJsonSubscription = '00000000-0000-0000-0000-000000000000'
        $script:rawJsonResourceGroup = 'raw-json-test-rg'
        $script:rawJsonClusterName = 'raw-json-test-cluster'
        $script:rawJsonClusterId = '/subscriptions/{0}/resourceGroups/{1}/providers/Microsoft.DocumentDB/mongoClusters/{2}' -f `
            $script:rawJsonSubscription, $script:rawJsonResourceGroup, $script:rawJsonClusterName
        $script:rawJsonResponse = @{
            id = $script:rawJsonClusterId
            name = $script:rawJsonClusterName
            type = 'Microsoft.DocumentDB/mongoClusters'
            location = 'eastus'
            properties = @{ provisioningState = 'Succeeded' }
        } | ConvertTo-Json -Depth 4
    }

    AfterAll {
        try {
            if ($script:rawJsonInputDirectory -and [System.IO.Directory]::Exists($script:rawJsonInputDirectory)) {
                [System.IO.Directory]::Delete($script:rawJsonInputDirectory, $false)
            }
        }
        finally {
            if ($script:rawJsonState) {
                Restore-DocumentDBRequestTest -State $script:rawJsonState
            }
        }
    }

    It 'retains the two existing New raw JSON parameter sets' {
        $command = Get-Command 'Az.DocumentDB\New-AzDocumentDBMongoCluster'
        foreach ($entry in @(
            @{ SetName = 'CreateViaJsonString'; Parameter = 'JsonString' }
            @{ SetName = 'CreateViaJsonFilePath'; Parameter = 'JsonFilePath' }
        )) {
            $sets = @($command.ParameterSets | Where-Object { $_.Name -eq $entry.SetName })
            $sets.Count | Should -Be 1
            $parameters = @($sets[0].Parameters | Where-Object { $_.Name -eq $entry.Parameter })
            $parameters.Count | Should -Be 1
            $parameters[0].IsMandatory | Should -Be $true
        }
    }

    It 'does not invent public Update JSON parameter sets' {
        $command = Get-Command 'Az.DocumentDB\Update-AzDocumentDBMongoCluster'
        $command.Parameters.ContainsKey('JsonString') | Should -Be $false
        $command.Parameters.ContainsKey('JsonFilePath') | Should -Be $false
        @($command.ParameterSets | Where-Object { $_.Name -match 'Json' }).Count | Should -Be 0
    }

    It 'passes <InputParameter> <CaseName> unchanged with the configured API' -TestCases $rawJsonCases {
        param($InputParameter, $CaseName, $Mode, $BodyApi)

        # Formatting, escapes and unknown fields expose an unwanted typed round trip.
        $failoverMember = ''
        if ($null -ne $Mode) {
            $failoverMember = '"serviceManagedFailover" : { "mode" : "' + $Mode + '" },'
        }
        $versionMembers = ''
        if ($null -ne $BodyApi) {
            $versionMembers = '"apiVersion" : "' + $BodyApi + '", "api-version" : "' + $BodyApi + '",'
        }
        $json = @'
{
  __VERSION__
  "location" : "eastus",
  "properties" : {
    __FAILOVER__
    "futureRawJsonField" : {
      "nested" : { "marker" : "synthetic-\u2603", "enabled" : true },
      "items" : [ 7, "unchanged", null ]
    }
  }
}
'@
        $json = $json.Replace('__VERSION__', $versionMembers).Replace('__FAILOVER__', $failoverMember)
        $capture = New-DocumentDBRequestCapture -Responses @(
            @{ Method = 'PUT'; Body = $script:rawJsonResponse }
        )
        $fallthrough = [pscustomobject]@{ Count = 0 }
        $tripwire = [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.SendAsyncStep]{
            $fallthrough.Count++
            throw 'RAW_JSON_TEST_CAPTURE_FELL_THROUGH'
        }.GetNewClosure()
        $parameters = @{
            Name = $script:rawJsonClusterName
            ResourceGroupName = $script:rawJsonResourceGroup
            SubscriptionId = $script:rawJsonSubscription
            HttpPipelinePrepend = $capture.Pipeline
            HttpPipelineAppend = $tripwire
            NoWait = $true
            Confirm = $false
            ErrorAction = 'Stop'
        }
        $inputPath = $null
        $inputCreated = $false
        try {
            if ($InputParameter -eq 'JsonFilePath') {
                $inputPath = Join-Path $script:rawJsonInputDirectory (
                    'raw-json-{0}-{1}.json' -f $CaseName, [guid]::NewGuid().ToString('N'))
                $stream = [System.IO.File]::Open(
                    $inputPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
                $inputCreated = $true
                try {
                    $bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($json)
                    $stream.Write($bytes, 0, $bytes.Length)
                }
                finally {
                    $stream.Dispose()
                }
                $parameters.JsonFilePath = $inputPath
            }
            else {
                $parameters.JsonString = $json
            }

            New-AzDocumentDBMongoCluster @parameters | Out-Null

            $capture.Requests.Count | Should -Be 1
            $fallthrough.Count | Should -Be 0
            $request = $capture.Requests[0]
            $request.Method | Should -Be 'PUT'
            $request.ContentType | Should -Match '^application/json'
            [string]::Equals($request.Content, $json, [System.StringComparison]::Ordinal) |
                Should -Be $true
            $body = $request.Content | ConvertFrom-Json
            $body.properties.futureRawJsonField.nested.marker |
                Should -Be ('synthetic-' + [char]0x2603)
            $body.properties.futureRawJsonField.nested.enabled | Should -Be $true
            @($body.properties.futureRawJsonField.items).Count | Should -Be 3
            $body.properties.futureRawJsonField.items[0] | Should -Be 7
            $body.properties.futureRawJsonField.items[1] | Should -Be 'unchanged'
            ($null -eq $body.properties.futureRawJsonField.items[2]) | Should -Be $true
            if ($null -eq $Mode) {
                $body.properties.PSObject.Properties.Name | Should -Not -Contain 'serviceManagedFailover'
                $body.PSObject.Properties.Name | Should -Not -Contain 'apiVersion'
                $body.PSObject.Properties.Name | Should -Not -Contain 'api-version'
            }
            else {
                $body.properties.serviceManagedFailover.mode | Should -BeExactly $Mode
                $body.apiVersion | Should -BeExactly $BodyApi
                $body.'api-version' | Should -BeExactly $BodyApi
            }
            # Body version-looking members must never select the service API.
            $uri = [System.Uri]$request.RequestUri
            $uri.AbsolutePath | Should -BeExactly $script:rawJsonClusterId
            $uri.Query | Should -BeExactly '?api-version=2026-10-15-preview'
        }
        finally {
            if ($inputCreated -and (Test-Path -LiteralPath $inputPath)) {
                Remove-Item -LiteralPath $inputPath -ErrorAction Stop
            }
        }
    }
}
