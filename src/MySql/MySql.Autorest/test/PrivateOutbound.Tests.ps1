# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the Apache License, Version 2.0.

# These contract tests use an in-memory transport and require no Azure resources.
if (-not ('PrivateOutboundTestTransport' -as [type])) {
    $assembly = [Microsoft.Azure.PowerShell.Cmdlets.MySql.PrivateOutbound].Assembly.Location
    $references = @($assembly, [System.Net.Http.HttpRequestMessage].Assembly.Location)
    if (Test-Path (Join-Path $PSHOME 'ref')) {
        $references += (Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll').FullName
    } else {
        $references += [System.Reflection.Assembly]::Load('netstandard, Version=2.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51').Location
    }
    # AutoRest compiles standalone test .cs files into the module during source generation.
    Add-Type -ReferencedAssemblies $references -TypeDefinition @'
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Azure.PowerShell.Cmdlets.MySql.Runtime;

public sealed class PrivateOutboundTestTransport : ISendAsync
{
    public int Calls { get; private set; }
    public HttpRequestMessage LastRequest { get; private set; }
    public string RequestBody { get; private set; }
    public System.Uri WriteRequestUri { get; private set; }

    public SendAsyncStep CreateStep()
    {
        return (request, listener, next) => SendAsync(request, listener);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, IEventListener listener)
    {
        Calls++;
        LastRequest = request;
        if (request.Content != null)
        {
            RequestBody = await request.Content.ReadAsStringAsync();
            WriteRequestUri = request.RequestUri;
        }
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = new StringContent("{\"name\":\"mysql\",\"properties\":{\"state\":\"Ready\"}}")
        };
    }
}
'@
}

Describe 'MySQL private outbound request contract' {
    BeforeEach {
        $subnet = '/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/network/providers/Microsoft.Network/virtualNetworks/vnet/subnets/outbound'
        $uri = 'https://management.azure.com/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/servers/providers/Microsoft.DBforMySQL/flexibleServers/mysql?api-version=2021-05-01&extra=value'
        $step = [Microsoft.Azure.PowerShell.Cmdlets.MySql.PrivateOutbound]::CreateStep($subnet)
        $transport = New-Object PrivateOutboundTestTransport
    }

    It 'keeps the in-memory test transport out of the generated module assembly' {
        [PrivateOutboundTestTransport].Assembly |
            Should -Not -Be ([Microsoft.Azure.PowerShell.Cmdlets.MySql.PrivateOutbound].Assembly)
    }

    Describe 'MySQL private outbound argument validation' {
        It 'exposes the optional parameter on both public commands and both update parameter sets' {
            foreach ($name in 'New-AzMySqlFlexibleServer', 'Update-AzMySqlFlexibleServer') {
                (Get-Command $name).Parameters.ContainsKey('PrivateOutboundSubnetResourceId') | Should -Be $true
            }
            foreach ($set in (Get-Command Update-AzMySqlFlexibleServer).ParameterSets) {
                $set.Parameters.Name | Should -Contain 'PrivateOutboundSubnetResourceId'
            }
        }

    }

    InModuleScope Az.MySql.custom {
        function Get-AzResourceGroup { param($Name) }

        $module = [Microsoft.Azure.PowerShell.Cmdlets.MySql.Module]::Instance
        $onNewRequest = $module.OnNewRequest
        try {
        # Account-context resolution precedes the terminal HTTP transport.
        $module.OnNewRequest = $null
        Describe 'MySQL private outbound subnet binding' {
            BeforeEach {
                Mock Import-Module { throw 'Parameter binding must fail before importing resource dependencies.' }
                Mock Get-AzMySqlFlexibleServer { throw 'Parameter binding must fail before looking up the server.' }
            }

            It 'rejects malformed and empty subnet IDs in the custom <CommandName> wrapper' -TestCases @(
                @{ CommandName = 'New-AzMySqlFlexibleServer' }
                @{ CommandName = 'Update-AzMySqlFlexibleServer' }
            ) {
                param($CommandName)

                foreach ($id in '', 'outbound', '/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet',
                    '/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/outbound/providers/Other/type/name') {
                    $transport = New-Object PrivateOutboundTestTransport
                    {
                        & $CommandName -Name mysql -ResourceGroupName rg -SubscriptionId '00000000-0000-0000-0000-000000000001' `
                            -PrivateOutboundSubnetResourceId $id -HttpPipelineAppend $transport.CreateStep() -ErrorAction Stop
                    } | Should -Throw -ExceptionType ([System.Management.Automation.ParameterBindingException]) `
                        -ExpectedMessage 'PrivateOutboundSubnetResourceId' -ErrorId 'ParameterArgumentValidation'
                    $transport.Calls | Should -Be 0
                }
                Assert-MockCalled Import-Module -Times 0 -Exactly -Scope It
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 0 -Exactly -Scope It
            }
        }

        Describe 'MySQL private outbound validation before side effects' {
            BeforeEach {
                $subnet = '/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet/subnets/outbound'
                Mock Get-AzMySqlFlexibleServer { [pscustomobject]@{ NetworkDelegatedSubnetResourceId = $null } }
                Mock Import-Module {}
                Mock Get-AzResourceGroup {}
                Mock New-AzMySqlFlexibleServerDatabase {}
                Mock CreateNetworkResource { throw 'Inbound networking must not be provisioned.' }
            }

            It 'rejects each inbound network argument before creating resources' {
                foreach ($key in 'Subnet', 'Vnet', 'SubnetPrefix', 'VnetPrefix', 'PrivateDnsZone') {
                    $arguments = @{ PrivateOutboundSubnetResourceId = $subnet; ErrorAction = 'Stop' }
                    $arguments[$key] = 'invalid'
                    { New-AzMySqlFlexibleServer @arguments } | Should -Throw 'cannot be combined'
                }
                Assert-MockCalled Import-Module -Times 0 -Exactly -Scope It
            }

            It 'rejects maintenance conflicts before looking up the server' {
                { Update-AzMySqlFlexibleServer -Name missing -ResourceGroupName missing -PrivateOutboundSubnetResourceId $subnet -MaintenanceWindow Disabled -ErrorAction Stop } | Should -Throw 'cannot be combined'
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 0 -Exactly -Scope It
            }

            It 'rejects a VNet-integrated server after its state is read' {
                Mock Get-AzMySqlFlexibleServer { [pscustomobject]@{ NetworkDelegatedSubnetResourceId = '/inbound/subnet' } }
                { Update-AzMySqlFlexibleServer -Name mysql -ResourceGroupName rg -PrivateOutboundSubnetResourceId $subnet -ErrorAction Stop } | Should -Throw 'VNet-integrated'
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 1 -Exactly -Scope It
            }

            It 'does not update when the required server lookup fails' {
                Mock Get-AzMySqlFlexibleServer { Write-Error 'Server lookup failed.' }
                $transport = New-Object PrivateOutboundTestTransport
                { Update-AzMySqlFlexibleServer -Name mysql -ResourceGroupName rg -PrivateOutboundSubnetResourceId $subnet -HttpPipelineAppend $transport.CreateStep() } | Should -Throw 'Server lookup failed'
                $transport.Calls | Should -Be 0
            }

            It 'forwards outbound through the request pipeline and preserves user steps for named updates' {
                $transport = New-Object PrivateOutboundTestTransport
                $null = Update-AzMySqlFlexibleServer -Name mysql -ResourceGroupName rg -SubscriptionId '00000000-0000-0000-0000-000000000001' -PrivateOutboundSubnetResourceId $subnet -HttpPipelineAppend $transport.CreateStep()
                $transport.Calls | Should -Be 1
                $transport.LastRequest.RequestUri.Query | Should -Be '?api-version=2025-12-01-preview'
                ($transport.RequestBody | ConvertFrom-Json).properties.privateOutboundSubnetResourceId | Should -Be $subnet
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 1 -Exactly -Scope It -ParameterFilter { $Name -eq 'mysql' -and $ResourceGroupName -eq 'rg' }
            }

            It 'does not add a pipeline step or server lookup when outbound is omitted' {
                $transport = New-Object PrivateOutboundTestTransport
                $null = Update-AzMySqlFlexibleServer -Name mysql -ResourceGroupName rg -SubscriptionId '00000000-0000-0000-0000-000000000001' -BackupRetentionDay 12 -HttpPipelineAppend $transport.CreateStep()
                $transport.Calls | Should -Be 1
                $transport.LastRequest.RequestUri.Query | Should -Be '?api-version=2021-05-01'
                $body = $transport.RequestBody | ConvertFrom-Json
                $body.properties.backup.backupRetentionDays | Should -Be 12
                $body.properties.privateOutboundSubnetResourceId | Should -BeNullOrEmpty
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 0 -Exactly -Scope It
            }

            It 'preserves other requested changes alongside outbound' {
                $transport = New-Object PrivateOutboundTestTransport
                $null = Update-AzMySqlFlexibleServer -Name mysql -ResourceGroupName rg -SubscriptionId '00000000-0000-0000-0000-000000000001' -PrivateOutboundSubnetResourceId $subnet -BackupRetentionDay 12 -Tag @{ owner = 'test' } -HttpPipelineAppend $transport.CreateStep()
                $body = $transport.RequestBody | ConvertFrom-Json
                $body.properties.privateOutboundSubnetResourceId | Should -Be $subnet
                $body.properties.backup.backupRetentionDays | Should -Be 12
                $body.tags.owner | Should -Be 'test'
            }

            It 'supports update by identity through the same request pipeline' {
                $transport = New-Object PrivateOutboundTestTransport
                $identity = @{ Id = '/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.DBforMySQL/flexibleServers/mysql' }
                $null = Update-AzMySqlFlexibleServer -InputObject $identity -PrivateOutboundSubnetResourceId $subnet -HttpPipelineAppend $transport.CreateStep()
                $transport.Calls | Should -Be 1
                $transport.LastRequest.RequestUri.Query | Should -Be '?api-version=2025-12-01-preview'
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 1 -Exactly -Scope It -ParameterFilter { $InputObject.Id -eq $identity.Id }
            }

            It 'checks and updates every piped identity' {
                $transport = New-Object PrivateOutboundTestTransport
                $identities = foreach ($name in 'mysql1', 'mysql2') {
                    [Microsoft.Azure.PowerShell.Cmdlets.MySql.Models.IMySqlIdentity]@{ Id = "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.DBforMySQL/flexibleServers/$name" }
                }
                $null = $identities | Update-AzMySqlFlexibleServer -PrivateOutboundSubnetResourceId $subnet -HttpPipelineAppend $transport.CreateStep()
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 2 -Exactly -Scope It
                $transport.Calls | Should -Be 2
                $transport.LastRequest.RequestUri.AbsolutePath | Should -Match '/mysql2$'
                ($transport.RequestBody | ConvertFrom-Json).properties.privateOutboundSubnetResourceId | Should -Be $subnet
            }

            It 'rejects a VNet-integrated second piped identity before its outbound PATCH' {
                Mock Get-AzMySqlFlexibleServer {
                    [pscustomobject]@{ NetworkDelegatedSubnetResourceId = '/inbound/subnet' }
                } -ParameterFilter { $InputObject.Id -like '*/mysql2' }
                $transport = New-Object PrivateOutboundTestTransport
                $identities = foreach ($name in 'mysql1', 'mysql2') {
                    [Microsoft.Azure.PowerShell.Cmdlets.MySql.Models.IMySqlIdentity]@{ Id = "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.DBforMySQL/flexibleServers/$name" }
                }
                { $identities | Update-AzMySqlFlexibleServer -PrivateOutboundSubnetResourceId $subnet -HttpPipelineAppend $transport.CreateStep() } | Should -Throw 'VNet-integrated'
                Assert-MockCalled Get-AzMySqlFlexibleServer -Times 2 -Exactly -Scope It
                $transport.Calls | Should -Be 1
                $transport.LastRequest.RequestUri.AbsolutePath | Should -Match '/mysql1$'
            }

            It 'creates through the generated command without provisioning inbound networking' {
                $transport = New-Object PrivateOutboundTestTransport
                $password = New-Object System.Security.SecureString
                'TestPassword123!'.ToCharArray() | ForEach-Object { $password.AppendChar($_) }
                $server = New-AzMySqlFlexibleServer -Name mysql -ResourceGroupName rg -SubscriptionId '00000000-0000-0000-0000-000000000001' -Location westus2 -AdministratorUserName mysqladmin -AdministratorLoginPassword $password -PublicAccess None -PrivateOutboundSubnetResourceId $subnet -HttpPipelineAppend $transport.CreateStep()
                $transport.Calls | Should -Be 2
                $transport.WriteRequestUri.Query | Should -Be '?api-version=2025-12-01-preview'
                $transport.LastRequest.RequestUri.Query | Should -Be '?api-version=2025-12-01-preview'
                $body = $transport.RequestBody | ConvertFrom-Json
                $body.properties.privateOutboundSubnetResourceId | Should -Be $subnet
                $body.properties.administratorLogin | Should -Be 'mysqladmin'
                $server.DatabaseName | Should -Be 'flexibleserverdb'
                Assert-MockCalled CreateNetworkResource -Times 0 -Exactly -Scope It
                Assert-MockCalled New-AzMySqlFlexibleServerDatabase -Times 1 -Exactly -Scope It
            }
        }
        } finally {
            $module.OnNewRequest = $onNewRequest
            Remove-Item Function:\Get-AzResourceGroup
        }
    }

    It 'serializes a separate outbound field on create and update without losing existing properties' {
        foreach ($method in 'PUT', 'PATCH') {
            $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), $uri)
            $request.Content = [System.Net.Http.StringContent]::new('{"tags":{"owner":"test"},"properties":{"storage":{"storageSizeGB":32},"network":{"publicNetworkAccess":"Enabled"}}}')
            $null = $step.Invoke($request, $null, $transport).GetAwaiter().GetResult()
            $body = $request.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            $body.properties.privateOutboundSubnetResourceId | Should -Be $subnet
            $body.properties.network.delegatedSubnetResourceId | Should -BeNullOrEmpty
            $body.properties.network.publicNetworkAccess | Should -Be 'Enabled'
            $body.properties.storage.storageSizeGB | Should -Be 32
            $body.tags.owner | Should -Be 'test'
            $request.RequestUri.Query | Should -Be '?api-version=2025-12-01-preview&extra=value'
            # A retry must not duplicate the property or lose the payload.
            $null = $step.Invoke($request, $null, $transport).GetAwaiter().GetResult()
            ($request.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json).properties.privateOutboundSubnetResourceId | Should -Be $subnet
        }
        $transport.Calls | Should -Be 4
    }

    It 'uses the preview API for the final server GET without adding a body' {
        $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get, $uri)
        $null = $step.Invoke($request, $null, $transport).GetAwaiter().GetResult()
        $request.RequestUri.Query | Should -Be '?api-version=2025-12-01-preview&extra=value'
        $request.Content | Should -BeNullOrEmpty
    }

    It 'leaves child resources and operation status polling unchanged' {
        foreach ($path in 'flexibleServers/mysql/databases/db', 'locations/westus2/operationResults/job') {
            $childUri = $uri -replace 'flexibleServers/mysql', $path
            $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get, $childUri)
            $null = $step.Invoke($request, $null, $transport).GetAwaiter().GetResult()
            $request.RequestUri.AbsoluteUri | Should -Be $childUri
        }
    }

    It 'returns the persisted outbound subnet on the server model' {
        $json = '{"name":"mysql","properties":{"privateOutboundSubnetResourceId":"' + $subnet + '"}}'
        $server = [Microsoft.Azure.PowerShell.Cmdlets.MySql.Models.Server]::FromJsonString($json)
        $server.PrivateOutboundSubnetResourceId | Should -Be $subnet
    }
}

Describe 'MySQL private outbound scenario mode validation' {
    BeforeEach {
        Mock New-Object { throw 'The recorder must not be initialized for an unsupported test mode.' } -ParameterFilter {
            $TypeName -eq 'Microsoft.Azure.PowerShell.Cmdlets.MySql.Runtime.PipelineMock'
        }
    }

    It 'rejects <ModeName> before initializing the recorder' -TestCases @(
        @{ ModeName = 'an unset mode'; Mode = $null }
        @{ ModeName = 'an empty mode'; Mode = '' }
        @{ ModeName = 'a misspelled mode'; Mode = 'playbak' }
    ) {
        param($ModeName, $Mode)

        $scenarioPath = Join-Path $PSScriptRoot 'AzMySqlFlexibleServerPrivateOutbound.Tests.ps1'
        {
            & {
                $TestMode = $Mode
                & $scenarioPath
            }
        } | Should -Throw 'Set TestMode to live, record, or playback'
        Assert-MockCalled New-Object -Times 0 -Exactly -Scope It -ParameterFilter {
            $TypeName -eq 'Microsoft.Azure.PowerShell.Cmdlets.MySql.Runtime.PipelineMock'
        }
    }
}
