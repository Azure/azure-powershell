# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------

# Accepted October generation declares the optional ServiceManagedFailoverMode parameter.
# Missing metadata MUST fail, never skip these tests; generation is not runtime validation.
# Run with Pester 4.10.1 after an offline import of the built module. No loadEnv.ps1.
# Normal discovery uses the active filesystem TestDrive root inside BeforeAll. Private
# runners may supply an existing task-private ArtifactDirectory; each run owns only its child.
# NoWait tests request construction only, not operation completion or service acceptance.
param(
    [Parameter()]
    [ValidateNotNullOrEmpty()]
    [ValidateScript({ -not [string]::IsNullOrWhiteSpace($_) })]
    [string] $ArtifactDirectory
)

Describe 'New-AzDocumentDBMongoCluster automatic failover draft requests' {
    BeforeAll {
        $script:newFailoverRequestTestState = $null
        $script:newFailoverArtifactDirectory = $null
        if (-not (Get-Module Az.DocumentDB)) {
            throw 'Import the built Az.DocumentDB module before running the offline request tests.'
        }
        $newClusterCommands = @(Get-Command New-AzDocumentDBMongoCluster -Module Az.DocumentDB `
            -ListImported -ErrorAction Stop)
        if ($newClusterCommands.Count -ne 1) {
            throw 'Exactly one loaded public New-AzDocumentDBMongoCluster command is required.'
        }
        $newClusterCommand = $newClusterCommands[0]

        if ($ArtifactDirectory) {
            $artifactRoot = Get-Item -LiteralPath $ArtifactDirectory -ErrorAction Stop
        }
        else {
            $testDrive = Get-PSDrive -Name TestDrive -ErrorAction Stop
            if ($testDrive.Provider.Name -ne 'FileSystem' -or
                [string]::IsNullOrWhiteSpace($testDrive.Root)) {
                throw 'Normal discovery requires an active filesystem TestDrive.'
            }
            $artifactRoot = Get-Item -LiteralPath $testDrive.Root -ErrorAction Stop
        }
        if (-not $artifactRoot.PSIsContainer -or $artifactRoot.PSProvider.Name -ne 'FileSystem') {
            throw 'ArtifactDirectory or the active TestDrive root must be an existing filesystem directory.'
        }

        $sentinel = Join-Path $PSScriptRoot 'DocumentDB.RequestTest.must-not-read.Recording.json'
        if (Test-Path -LiteralPath $sentinel) {
            throw 'The offline request-test sentinel must not exist. Do not read a recording.'
        }
        $childName = 'documentdb-new-failover-{0}' -f [System.Guid]::NewGuid().ToString('N')
        $script:newFailoverArtifactDirectory = New-Item -Path $artifactRoot.FullName `
            -Name $childName -ItemType Directory -ErrorAction Stop
        . (Join-Path $PSScriptRoot 'DocumentDB.RequestTestHelpers.ps1')
        $script:newFailoverRequestTestState = Initialize-DocumentDBRequestTest

        $subscriptionId = '00000000-0000-0000-0000-000000000000'
        $resourceGroupName = 'wire-failover-rg'
        $clusterName = 'wire-failover-cluster'
        $clusterId = "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/" +
            "providers/Microsoft.DocumentDB/mongoClusters/$clusterName"
        $syntheticResponse = @{
            id = $clusterId
            name = $clusterName
            type = 'Microsoft.DocumentDB/mongoClusters'
            location = 'eastus'
            properties = @{ provisioningState = 'Succeeded' }
        } | ConvertTo-Json -Depth 5

        function Assert-DocumentDBNewFailoverRequest {
            param($Capture)

            $Capture.Requests.Count | Should -Be 1
            $request = $Capture.Requests[0]
            $request.Method | Should -BeExactly 'PUT'
            $uri = [System.Uri]$request.RequestUri
            $uri.AbsolutePath | Should -BeExactly $clusterId
            $request.ContentType | Should -Match '^application/json'
            $request.Content | Should -Not -BeNullOrEmpty
            $uri.Query | Should -BeExactly '?api-version=2026-10-15-preview'
        }

        function Assert-DocumentDBNewFailoverParameter {
            $newClusterCommand.Parameters.ContainsKey('ServiceManagedFailoverMode') |
                Should -Be $true -Because (
                    'Accepted October generation declares ServiceManagedFailoverMode. ' +
                    'A missing parameter is a failure, not a reason to skip or drop the input.')
        }

        function Assert-DocumentDBNewFailoverBody {
            param($Body, $Mode)

            $Body.PSObject.Properties.Name | Should -Contain 'properties'
            $Body.PSObject.Properties.Name | Should -Not -Contain 'serviceManagedFailover'
            $Body.properties.PSObject.Properties.Name |
                Should -Not -Contain 'serviceManagedFailoverMode'
            if ($null -eq $Mode) {
                # Null, {}, and { mode: Disabled } all fail: the optional property is absent.
                $Body.properties.PSObject.Properties.Name |
                    Should -Not -Contain 'serviceManagedFailover'
            }
            else {
                $Body.properties.PSObject.Properties.Name | Should -Contain 'serviceManagedFailover'
                $failover = $Body.properties.serviceManagedFailover
                $failover.PSObject.Properties.Name | Should -Contain 'mode'
                $failover.mode | Should -BeExactly $Mode
            }
        }
    }

    AfterAll {
        try {
            if ($script:newFailoverRequestTestState) {
                Restore-DocumentDBRequestTest -State $script:newFailoverRequestTestState
            }
        }
        finally {
            if ($script:newFailoverArtifactDirectory -and
                (Test-Path -LiteralPath $script:newFailoverArtifactDirectory.FullName)) {
                Remove-Item -LiteralPath $script:newFailoverArtifactDirectory.FullName `
                    -Recurse -ErrorAction Stop
            }
        }
    }

    BeforeEach {
        $securePassword = [System.Security.SecureString]::new()
        foreach ($character in ('A1!{0}' -f [System.Guid]::NewGuid().ToString('N')).ToCharArray()) {
            $securePassword.AppendChar($character)
        }
        $securePassword.MakeReadOnly()
        $capture = New-DocumentDBRequestCapture -Responses @(
            @{ Method = 'PUT'; StatusCode = 200; Body = $syntheticResponse }
        )
        $parameters = @{
            Name = $clusterName
            ResourceGroupName = $resourceGroupName
            SubscriptionId = $subscriptionId
            Location = 'eastus'
            AdministratorUserName = 'synthetic-admin'
            AdministratorPassword = $securePassword
            ComputeTier = 'M30'
            StorageSizeGb = 128
            ShardingShardCount = 1
            HttpPipelinePrepend = $capture.Pipeline
            NoWait = $true
            Confirm = $false
            ErrorAction = 'Stop'
        }
    }

    AfterEach {
        if ($null -ne $securePassword) {
            $securePassword.Dispose()
        }
    }

    It 'requires the expected optional public parameter on CreateExpanded' {
        Assert-DocumentDBNewFailoverParameter
        $createSet = @($newClusterCommand.ParameterSets |
            Where-Object { $_.Name -eq 'CreateExpanded' })
        $createSet.Count | Should -Be 1
        $modeParameter = @($createSet[0].Parameters |
            Where-Object { $_.Name -eq 'ServiceManagedFailoverMode' })
        $modeParameter.Count | Should -Be 1
        $modeParameter[0].IsMandatory | Should -Be $false
    }

    It 'serializes explicit automatic failover <Mode> in the captured create request' -TestCases @(
        @{ Mode = 'Enabled' }
        @{ Mode = 'Disabled' }
    ) {
        param($Mode)

        Assert-DocumentDBNewFailoverParameter
        $parameters.ServiceManagedFailoverMode = $Mode
        New-AzDocumentDBMongoCluster @parameters | Out-Null

        Assert-DocumentDBNewFailoverRequest -Capture $capture
        $body = $capture.Requests[0].Content | ConvertFrom-Json
        Assert-DocumentDBNewFailoverBody -Body $body -Mode $Mode
    }

    It 'truly omits automatic failover when unbound rather than inventing Disabled' {
        $parameters.ContainsKey('ServiceManagedFailoverMode') | Should -Be $false
        New-AzDocumentDBMongoCluster @parameters | Out-Null

        $capture.Requests.Count | Should -Be 1
        $body = $capture.Requests[0].Content | ConvertFrom-Json
        Assert-DocumentDBNewFailoverBody -Body $body -Mode $null
        Assert-DocumentDBNewFailoverRequest -Capture $capture
    }

    It 'serializes automatic failover <CaseName> from <InputKind>' -TestCases @(
        @{ InputKind = 'JsonString'; CaseName = 'Enabled'; Mode = 'Enabled' }
        @{ InputKind = 'JsonString'; CaseName = 'Disabled'; Mode = 'Disabled' }
        @{ InputKind = 'JsonString'; CaseName = 'omitted'; Mode = $null }
        @{ InputKind = 'JsonFilePath'; CaseName = 'Enabled'; Mode = 'Enabled' }
        @{ InputKind = 'JsonFilePath'; CaseName = 'Disabled'; Mode = 'Disabled' }
        @{ InputKind = 'JsonFilePath'; CaseName = 'omitted'; Mode = $null }
    ) {
        param($InputKind, $CaseName, $Mode)

        $payload = @{
            location = 'eastus'
            properties = @{
                compute = @{ tier = 'M30' }
                storage = @{ sizeGb = 128 }
                sharding = @{ shardCount = 1 }
            }
        }
        if ($null -ne $Mode) {
            $payload.properties.serviceManagedFailover = @{ mode = $Mode }
        }
        $json = $payload | ConvertTo-Json -Depth 5
        $jsonParameters = @{
            Name = $clusterName
            ResourceGroupName = $resourceGroupName
            SubscriptionId = $subscriptionId
            HttpPipelinePrepend = $capture.Pipeline
            NoWait = $true
            Confirm = $false
            ErrorAction = 'Stop'
        }
        $jsonPath = $null
        $jsonFileCreated = $false
        try {
            if ($InputKind -eq 'JsonFilePath') {
                $jsonPath = Join-Path $script:newFailoverArtifactDirectory.FullName (
                    'documentdb-new-failover-{0}.json' -f [System.Guid]::NewGuid().ToString('N'))
                $stream = [System.IO.File]::Open(
                    $jsonPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
                $jsonFileCreated = $true
                try {
                    $bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($json)
                    $stream.Write($bytes, 0, $bytes.Length)
                }
                finally {
                    $stream.Dispose()
                }
                $jsonParameters.JsonFilePath = $jsonPath
            }
            else {
                $jsonParameters.JsonString = $json
            }

            New-AzDocumentDBMongoCluster @jsonParameters | Out-Null
        }
        finally {
            if ($jsonFileCreated -and (Test-Path -LiteralPath $jsonPath)) {
                Remove-Item -LiteralPath $jsonPath -ErrorAction Stop
            }
        }
        Assert-DocumentDBNewFailoverRequest -Capture $capture
        $body = $capture.Requests[0].Content | ConvertFrom-Json
        Assert-DocumentDBNewFailoverBody -Body $body -Mode $Mode
    }

    It 'fails closed when the terminal capture is removed from the pipeline' {
        # Keep Playback recognition for context-free binding, but remove the terminal responder.
        # The unchanged helper's nonexistent sentinel must reject before any real transport.
        $parameters.HttpPipelinePrepend = @($capture.Pipeline[0])
        $caught = $null
        try {
            New-AzDocumentDBMongoCluster @parameters | Out-Null
        }
        catch {
            $caught = $_
        }

        $caught | Should -Not -BeNullOrEmpty
        $caught.Exception.GetType().FullName | Should -BeExactly 'System.ArgumentException'
        $caught.Exception.Message |
            Should -BeLike "Missing recording file: '*DocumentDB.RequestTest.must-not-read.Recording.json'*"
        $capture.Requests.Count | Should -Be 0
    }
}
