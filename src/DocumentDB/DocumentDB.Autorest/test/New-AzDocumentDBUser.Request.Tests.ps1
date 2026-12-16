# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------

Describe 'New-AzDocumentDBUser offline requests' {
    BeforeAll {
        if (-not (Get-Module Az.DocumentDB)) {
            throw 'Import the built Az.DocumentDB module in the guarded offline runner before running request tests.'
        }
        . (Join-Path $PSScriptRoot 'DocumentDB.RequestTestHelpers.ps1')
        $script:userRequestTestState = Initialize-DocumentDBRequestTest
        $script:userSubscription = '00000000-0000-0000-0000-000000000000'
        $script:userResourceGroup = 'wire-test-rg'
        $script:userCluster = 'wire-test-cluster'
        $script:userObjectId = '11111111-1111-1111-1111-111111111111'
        $script:userPath = "/subscriptions/$script:userSubscription/resourceGroups/$script:userResourceGroup/" +
            "providers/Microsoft.DocumentDB/mongoClusters/$script:userCluster/users/$script:userObjectId"
    }

    AfterAll {
        if ($script:userRequestTestState) {
            Restore-DocumentDBRequestTest -State $script:userRequestTestState
        }
    }

    It 'retains the custom user surface without exposing raw or removed operations' {
        $command = Get-Command 'Az.DocumentDB\New-AzDocumentDBUser'
        $command.CommandType | Should -Be 'Function'
        $command.ParameterSets.Count | Should -Be 1
        foreach ($name in @('Name', 'MongoClusterName', 'ResourceGroupName', 'Type')) {
            $parameter = @($command.ParameterSets[0].Parameters | Where-Object Name -EQ $name)
            $parameter.Count | Should -Be 1
            $parameter[0].IsMandatory | Should -Be $true
        }
        $command.Parameters['Name'].Aliases | Should -Contain 'UserName'
        $command.Parameters['Role'].ParameterType | Should -Be ([hashtable[]])
        foreach ($name in @('JsonString', 'JsonFilePath', 'IdentityProviderType', 'PrincipalType')) {
            $command.Parameters.ContainsKey($name) | Should -Be $false
        }
        $publicCommands = @(Get-Command -Module Az.DocumentDB | ForEach-Object Name)
        foreach ($name in @('Invoke-AzDocumentDBPromoteMongoCluster', 'Update-AzDocumentDBUser',
            'Set-AzDocumentDBUser', 'Set-AzDocumentDBMongoCluster', 'Set-AzDocumentDBFirewallRule')) {
            $publicCommands | Should -Not -Contain $name
        }
        @($publicCommands | Where-Object { $_ -match 'PrivateEndpointConnection|PrivateLink|Operation$' }).Count |
            Should -Be 0
    }

    It 'serializes the Entra object ID and principal for <CaseName>' -TestCases @(
        @{ CaseName = 'User-one-role'; Type = 'User'; Wire = 'user'; RoleMode = 'One'; UseAlias = $false }
        @{ CaseName = 'ServicePrincipal-alias-two-roles'; Type = 'ServicePrincipal';
            Wire = 'servicePrincipal'; RoleMode = 'Two'; UseAlias = $true }
        @{ CaseName = 'future-principal-type'; Type = 'FuturePrincipal';
            Wire = 'FuturePrincipal'; RoleMode = 'Omitted'; UseAlias = $false }
        @{ CaseName = 'User-empty-roles'; Type = 'User'; Wire = 'user'; RoleMode = 'Empty'; UseAlias = $false }
        @{ CaseName = 'ServicePrincipal-null-roles'; Type = 'ServicePrincipal';
            Wire = 'servicePrincipal'; RoleMode = 'Null'; UseAlias = $false }
        @{ CaseName = 'User-omitted-roles'; Type = 'User'; Wire = 'user'; RoleMode = 'Omitted'; UseAlias = $false }
        @{ CaseName = 'case-insensitive-principal'; Type = 'serviceprincipal';
            Wire = 'servicePrincipal'; RoleMode = 'Omitted'; UseAlias = $false }
    ) {
        param($Type, $Wire, $RoleMode, $UseAlias)

        $response = @{
            id = $script:userPath
            name = $script:userObjectId
            type = 'Microsoft.DocumentDB/mongoClusters/users'
            properties = @{
                provisioningState = 'Succeeded'
                identityProvider = @{ type = 'MicrosoftEntraID'; properties = @{ principalType = $Wire } }
            }
        } | ConvertTo-Json -Depth 10
        $capture = New-DocumentDBRequestCapture -Responses @(@{ Method = 'PUT'; Body = $response })
        $parameters = @{
            MongoClusterName = $script:userCluster
            ResourceGroupName = $script:userResourceGroup
            SubscriptionId = $script:userSubscription
            Type = $Type
            HttpPipelinePrepend = $capture.Pipeline
            NoWait = $true
            Confirm = $false
            ErrorAction = 'Stop'
        }
        if ($UseAlias) { $parameters.UserName = $script:userObjectId }
        else { $parameters.Name = $script:userObjectId }
        $roles = @(@{ Db = 'admin'; Role = 'root' })
        if ($RoleMode -eq 'Two') { $roles += @{ Db = 'sample'; Role = 'read' } }
        switch ($RoleMode) {
            'One' { $parameters.Role = $roles }
            'Two' { $parameters.Role = $roles }
            'Empty' { $parameters.Role = @() }
            'Null' { $parameters.Role = $null }
        }

        New-AzDocumentDBUser @parameters | Out-Null

        $capture.Requests.Count | Should -Be 1
        $request = $capture.Requests[0]
        $request.Method | Should -Be 'PUT'
        ([uri]$request.RequestUri).AbsolutePath | Should -BeExactly $script:userPath
        ([uri]$request.RequestUri).Query | Should -BeExactly '?api-version=2026-10-15-preview'
        $request.ContentType | Should -Match '^application/json'
        $body = $request.Content | ConvertFrom-Json
        @($body.PSObject.Properties.Name) -join ',' | Should -BeExactly 'properties'
        $provider = $body.properties.identityProvider
        (@($provider.PSObject.Properties.Name | Sort-Object) -join ',') | Should -BeExactly 'properties,type'
        $provider.type | Should -BeExactly 'MicrosoftEntraID'
        (@($provider.properties.PSObject.Properties.Name) -join ',') | Should -BeExactly 'principalType'
        $provider.properties.principalType | Should -BeExactly $Wire
        if ($RoleMode -in @('One', 'Two')) {
            (@($body.properties.PSObject.Properties.Name | Sort-Object) -join ',') |
                Should -BeExactly 'identityProvider,roles'
            ($body.properties.roles -is [array]) | Should -Be $true
            $body.properties.roles.Count | Should -Be $roles.Count
            for ($index = 0; $index -lt $roles.Count; $index++) {
                (@($body.properties.roles[$index].PSObject.Properties.Name | Sort-Object) -join ',') |
                    Should -BeExactly 'db,role'
                $body.properties.roles[$index].db | Should -BeExactly $roles[$index].Db
                $body.properties.roles[$index].role | Should -BeExactly $roles[$index].Role
            }
        }
        else {
            (@($body.properties.PSObject.Properties.Name) -join ',') | Should -BeExactly 'identityProvider'
        }
    }

    It 'does not send a request or emit a result under WhatIf' {
        $capture = New-DocumentDBRequestCapture -Responses @(@{ Method = 'PUT'; Body = '{}' })
        $result = @(New-AzDocumentDBUser -Name $script:userObjectId -MongoClusterName $script:userCluster `
            -ResourceGroupName $script:userResourceGroup -SubscriptionId $script:userSubscription `
            -Type User -HttpPipelinePrepend $capture.Pipeline -WhatIf -Confirm:$false -ErrorAction Stop)
        $capture.Requests.Count | Should -Be 0
        $result.Count | Should -Be 0
    }

    It 'fails closed when the terminal capture is missing' {
        $sentinel = Join-Path $PSScriptRoot 'DocumentDB.RequestTest.must-not-read.Recording.json'
        Test-Path -LiteralPath $sentinel | Should -Be $false
        $capture = New-DocumentDBRequestCapture -Responses @(@{ Method = 'PUT'; Body = '{}' })
        {
            New-AzDocumentDBUser -Name $script:userObjectId -MongoClusterName $script:userCluster `
                -ResourceGroupName $script:userResourceGroup -SubscriptionId $script:userSubscription `
                -Type User -HttpPipelinePrepend @($capture.Pipeline[0]) -NoWait -Confirm:$false -ErrorAction Stop |
                Out-Null
        } | Should -Throw 'Missing recording file:'
        $capture.Requests.Count | Should -Be 0
    }
}
