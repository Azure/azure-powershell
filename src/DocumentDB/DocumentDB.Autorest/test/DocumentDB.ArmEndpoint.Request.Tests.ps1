# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------

# Tests request composition with the real Accounts adapter, not authentication, token
# audiences or context selection. Synthetic contexts hold only an environment descriptor.
$endpointCases = foreach ($cloud in @(
    @{ Name = 'Public'; EnvironmentName = 'AzureCloud'; BaseUri = 'https://management.azure.com/' }
    @{ Name = 'USGovernment'; EnvironmentName = 'AzureUSGovernment';
        BaseUri = 'https://management.usgovcloudapi.net/' }
    @{ Name = 'China'; EnvironmentName = 'AzureChinaCloud'; BaseUri = 'https://management.chinacloudapi.cn/' }
    @{ Name = 'Custom'; EnvironmentName = 'DocumentDBSyntheticArmOnly';
        BaseUri = 'https://arm.endpoint-test.invalid:8443/' }
)) {
    foreach ($operation in @('ClusterGet', 'ClusterCreateJson', 'ClusterUpdate', 'FirewallGet')) {
        @{
            CloudName = $cloud.Name
            EnvironmentName = $cloud.EnvironmentName
            ExpectedBase = $cloud.BaseUri
            Operation = $operation
        }
    }
}

Describe 'DocumentDB configured ARM endpoint request composition' {
    BeforeAll {
        if (-not (Get-Module Az.DocumentDB)) {
            throw 'Import the built Az.DocumentDB module in the guarded offline runner before running request tests.'
        }
        . (Join-Path $PSScriptRoot 'DocumentDB.RequestTestHelpers.ps1')
        $script:endpointRequestState = Initialize-DocumentDBRequestTest
        $script:endpointAdapter = $script:endpointRequestState.OnNewRequest.Target
        if ($null -eq $script:endpointAdapter -or
            $script:endpointAdapter.GetType().FullName -cne 'Microsoft.Azure.Commands.Common.ContextAdapter' -or
            $script:endpointRequestState.OnNewRequest.Method.Name -cne 'OnNewRequest') {
            throw 'The Accounts request hook changed; review the endpoint composition harness.'
        }
        $script:endpointPatch = $script:endpointAdapter.GetType().GetMethod(
            'PatchRequestUri', [Reflection.BindingFlags]'Instance,NonPublic')
        if ($null -eq $script:endpointPatch) {
            throw 'The real Accounts endpoint adapter method is unavailable.'
        }
        $script:endpointSubscription = '00000000-0000-0000-0000-000000000000'
        $script:endpointGroup = 'endpoint-test-rg'
        $script:endpointCluster = 'endpoint-test-cluster'
        $script:endpointResourcePath = "/subscriptions/$script:endpointSubscription/" +
            "resourceGroups/$script:endpointGroup/providers/Microsoft.DocumentDB/mongoClusters/$script:endpointCluster"
        $script:endpointResponse = @{
            id = $script:endpointResourcePath
            name = $script:endpointCluster
            type = 'Microsoft.DocumentDB/mongoClusters'
            location = 'eastus'
            properties = @{ provisioningState = 'Succeeded'; serverVersion = '8.0' }
        } | ConvertTo-Json -Depth 5

        function New-DocumentDBConfiguredEndpointCapture {
            param($EnvironmentDescriptor, [hashtable[]] $Responses)

            $capture = New-DocumentDBRequestCapture -Responses $Responses
            $context = [Microsoft.Azure.Commands.Common.Authentication.Abstractions.AzureContext]::new()
            $context.Environment = $EnvironmentDescriptor
            $terminal = [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.SendAsyncStep]$capture.Pipeline[1]
            $patch = $script:endpointPatch
            $adapter = $script:endpointAdapter
            $adaptAndCapture = [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.SendAsyncStep]{
                param($request, $listener)

                $null = $patch.Invoke($adapter, [object[]]@($context, $request))
                # Only invoke the reviewed terminal responder, never the real transport.
                $terminal.Invoke($request, $listener, $null)
            }.GetNewClosure()
            [pscustomobject]@{
                Requests = $capture.Requests
                Pipeline = @($capture.Pipeline[0], $adaptAndCapture)
            }
        }
    }

    AfterAll {
        if ($script:endpointRequestState) {
            Restore-DocumentDBRequestTest -State $script:endpointRequestState
        }
    }

    It 'uses the exact configured <CloudName> ARM URI for <Operation>' -TestCases $endpointCases {
        param($EnvironmentName, $ExpectedBase, $Operation)

        if ($EnvironmentName -eq 'DocumentDBSyntheticArmOnly') {
            $descriptor = [Microsoft.Azure.Commands.Common.Authentication.Abstractions.AzureEnvironment]::new()
            $descriptor.Name = $EnvironmentName
            $descriptor.ResourceManagerUrl = $ExpectedBase
            $descriptor.ActiveDirectoryServiceEndpointResourceId = 'https://audience.endpoint-test.invalid/'
        }
        else {
            $descriptor = [Microsoft.Azure.Commands.Common.Authentication.Abstractions.AzureEnvironment]::PublicEnvironments[$EnvironmentName]
        }
        $path = $script:endpointResourcePath
        $responses = @(@{ Method = 'GET'; Body = $script:endpointResponse })
        if ($Operation -eq 'ClusterCreateJson') {
            $responses = @(@{ Method = 'PUT'; Body = $script:endpointResponse })
        }
        if ($Operation -eq 'ClusterUpdate') {
            $responses = @(
                @{ Method = 'GET'; Body = $script:endpointResponse }
                @{ Method = 'PUT'; Body = $script:endpointResponse }
            )
        }
        if ($Operation -eq 'FirewallGet') {
            $path += '/firewallRules/endpoint-rule'
            $responses = @(@{
                Method = 'GET'
                Body = '{"name":"endpoint-rule","properties":{"startIpAddress":"192.0.2.1","endIpAddress":"192.0.2.1"}}'
            })
        }
        $capture = New-DocumentDBConfiguredEndpointCapture -EnvironmentDescriptor $descriptor -Responses $responses
        $parameters = @{
            SubscriptionId = $script:endpointSubscription
            ResourceGroupName = $script:endpointGroup
            HttpPipelinePrepend = $capture.Pipeline
            ErrorAction = 'Stop'
        }
        switch ($Operation) {
            'ClusterGet' {
                Get-AzDocumentDBMongoCluster @parameters -Name $script:endpointCluster | Out-Null
            }
            'ClusterCreateJson' {
                New-AzDocumentDBMongoCluster @parameters -Name $script:endpointCluster `
                    -JsonString '{"location":"eastus","properties":{"serverVersion":"8.0"}}' `
                    -NoWait -Confirm:$false | Out-Null
            }
            'ClusterUpdate' {
                Update-AzDocumentDBMongoCluster @parameters -Name $script:endpointCluster `
                    -Tag @{ endpoint = 'synthetic-only' } -NoWait -Confirm:$false | Out-Null
            }
            'FirewallGet' {
                Get-AzDocumentDBFirewallRule @parameters -MongoClusterName $script:endpointCluster `
                    -Name 'endpoint-rule' | Out-Null
            }
        }

        $expectedUri = [Uri]::new([Uri]$ExpectedBase,
            ($path.TrimStart('/') + '?api-version=2026-10-15-preview')).AbsoluteUri
        $capture.Requests.Count | Should -Be $responses.Count
        for ($index = 0; $index -lt $responses.Count; $index++) {
            $capture.Requests[$index].Method | Should -BeExactly $responses[$index].Method
            $capture.Requests[$index].RequestUri | Should -BeExactly $expectedUri
        }
    }

    It 'rejects the unadapted public host when the expected endpoint is sovereign' {
        $capture = New-DocumentDBRequestCapture -Responses @(
            @{ Method = 'GET'; Body = $script:endpointResponse }
        )
        Get-AzDocumentDBMongoCluster -Name $script:endpointCluster -ResourceGroupName $script:endpointGroup `
            -SubscriptionId $script:endpointSubscription -HttpPipelinePrepend $capture.Pipeline `
            -ErrorAction Stop | Out-Null
        $expected = [Uri]::new([Uri]'https://management.usgovcloudapi.net/',
            ($script:endpointResourcePath.TrimStart('/') + '?api-version=2026-10-15-preview')).AbsoluteUri
        $capture.Requests.Count | Should -Be 1
        { $capture.Requests[0].RequestUri | Should -BeExactly $expected } | Should -Throw
    }

    It 'rejects a request beyond the terminal response queue' {
        $capture = New-DocumentDBRequestCapture -Responses @(
            @{ Method = 'GET'; Body = $script:endpointResponse }
        )
        Get-AzDocumentDBMongoCluster -Name $script:endpointCluster -ResourceGroupName $script:endpointGroup `
            -SubscriptionId $script:endpointSubscription -HttpPipelinePrepend $capture.Pipeline `
            -ErrorAction Stop | Out-Null
        $probe = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get,
            [Uri]'https://endpoint-test.invalid/terminal-control')
        try {
            $terminal = [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.SendAsyncStep]$capture.Pipeline[1]
            { $null = $terminal.Invoke($probe, $null, $null) } |
                Should -Throw 'Unexpected extra request in the bounded DocumentDB request test.'
        }
        finally {
            $probe.Dispose()
        }
    }

    It 'terminates at the installed module guard when no capture is supplied' {
        $probe = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get,
            [Uri]'https://endpoint-test.invalid/missing-capture-control')
        try {
            $pipeline = $script:endpointRequestState.Module.CreatePipeline($MyInvocation, 'synthetic', 'synthetic')
            $listener = [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.EventListener]::new()
            { $null = $pipeline.SendAsync($probe, $listener).GetAwaiter().GetResult() } |
                Should -Throw 'Network is disabled in DocumentDB request tests: no terminal capture handled the request.'
        }
        finally {
            $probe.Dispose()
        }
    }
}
