function RandomString([bool]$allChars, [int32]$len) {
    if ($allChars) {
        return -join ((33..126) | Get-Random -Count $len | % {[char]$_})
    } else {
        return -join ((48..57) + (97..122) | Get-Random -Count $len | % {[char]$_})
    }
}
function Start-TestSleep {
    [CmdletBinding(DefaultParameterSetName = 'SleepBySeconds')]
    param(
        [parameter(Mandatory = $true, Position = 0, ParameterSetName = 'SleepBySeconds')]
        [ValidateRange(0.0, 2147483.0)]
        [double] $Seconds,

        [parameter(Mandatory = $true, ParameterSetName = 'SleepByMilliseconds')]
        [ValidateRange(0, 2147483647)]
        [Alias('ms')]
        [int] $Milliseconds
    )

    if ($TestMode -ne 'playback') {
        switch ($PSCmdlet.ParameterSetName) {
            'SleepBySeconds' {
                Start-Sleep -Seconds $Seconds
            }
            'SleepByMilliseconds' {
                Start-Sleep -Milliseconds $Milliseconds
            }
        }
    }
}

$env = @{}
if ($UsePreviousConfigForRecord) {
    $previousEnv = Get-Content (Join-Path $PSScriptRoot 'env.json') | ConvertFrom-Json
    $previousEnv.psobject.properties | Foreach-Object { $env[$_.Name] = $_.Value }
}
# Add script method called AddWithCache to $env, when useCache is set true, it will try to get the value from the $env first.
# example: $val = $env.AddWithCache('key', $val, $true)
$env | Add-Member -Type ScriptMethod -Value { param( [string]$key, [object]$val, [bool]$useCache) if ($this.Contains($key) -and $useCache) { return $this[$key] } else { $this[$key] = $val; return $val } } -Name 'AddWithCache'
$script:fixtureResourceGroups = [System.Collections.Generic.List[hashtable]]::new()
function Protect-HorizonDbPasswordRecording {
    param(
        [Parameter(Mandatory)]
        [string]$Path
    )

    $recording = Get-Content -LiteralPath $Path -Raw -ErrorAction Stop | ConvertFrom-Json
    foreach ($entry in $recording.psobject.Properties) {
        $request = $entry.Value.Request
        if ($request.RequestUri -like '*/authentications/passwordMethod*' -and $request.Content) {
            $body = $request.Content | ConvertFrom-Json
            if ($null -ne $body.properties.administratorLoginPassword) {
                $body.properties.administratorLoginPassword = '[REDACTED]'
                $request.Content = $body | ConvertTo-Json -Depth 100 -Compress
            }
        }
    }
    Set-Content -LiteralPath $Path -Value ($recording | ConvertTo-Json -Depth 100) -ErrorAction Stop
}

function Get-HorizonDbTestParameter {
    @(
        @{ Name = 'application_name'; Value = 'horizondb-production' }
        @{ Name = 'autovacuum'; Value = 'off' }
        @{ Name = 'work_mem'; Value = '8192' }
        @{ Name = 'xmlbinary'; Value = 'base64' }
    )
}

function New-HorizonDbTestPassword {
    $password = [System.Security.SecureString]::new()
    foreach ($character in ('Aa1!' + [guid]::NewGuid().ToString('N')).ToCharArray()) {
        $password.AppendChar($character)
    }
    $password.MakeReadOnly()
    return $password
}

function setupEnv() {
    if ($TestMode -eq 'playback') {
        return
    }

    # Preload subscriptionId and tenant from context, which will be used in test
    # as default. You could change them if needed.
    $context = Get-AzContext
    $env.SubscriptionId = $context.Subscription.Id
    $env.Tenant = $context.Tenant.Id
    $env.location = 'indiasouthcentral'
    # Creation tests retain separate names so their cleanup cannot delete the shared fixture.
    $env.clusterResourceGroup = $env.AddWithCache('clusterResourceGroup', 'horizondb-test-rg-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.clusterName = $env.AddWithCache('clusterName', 'horizondb-test-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.newClusterName = $env.AddWithCache('newClusterName', 'horizondb-new-cluster-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.newPoolName = $env.AddWithCache('newPoolName', 'horizondb-new-pool-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.newClusterPoolName = $env.AddWithCache('newClusterPoolName', 'horizondb-new-pool-cluster-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.newParameterGroupName = $env.AddWithCache('newParameterGroupName', 'production-parameters-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.sharedParameterGroupName = $env.AddWithCache('sharedParameterGroupName', 'shared-parameters-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.sharedResourceGroup = $env.AddWithCache('sharedResourceGroup', 'horizondb-fixture-rg-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.sharedClusterName = $env.AddWithCache('sharedClusterName', 'horizondb-fixture-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $env.sharedPoolName = $env.AddWithCache('sharedPoolName', 'horizondb-pool-' + (RandomString $false 8), $UsePreviousConfigForRecord)
    $envFile = 'env.json'
    if ($TestMode -eq 'live') {
        $envFile = 'localEnv.json'
    }
    Set-Content -Path (Join-Path $PSScriptRoot $envFile) -Value (ConvertTo-Json $env) -ErrorAction Stop

    $null = Az.Resources\New-AzResourceGroup -Name $env.sharedResourceGroup -Location $env.location -DefaultProfile $context -ErrorAction Stop
    $script:fixtureResourceGroups.Add(@{
        Name = $env.sharedResourceGroup
        SubscriptionId = $env.SubscriptionId
        Context = $context
    })

    $parameters = @{
        location = $env.location
        clusterName = $env.sharedClusterName
        poolName = $env.sharedPoolName
    }
    $deployment = Az.Resources\New-AzResourceGroupDeployment -Name 'horizondb-shared-fixture' -ResourceGroupName $env.sharedResourceGroup -Mode Incremental -TemplateFile (Join-Path $PSScriptRoot 'prereqs.json') -TemplateParameterObject $parameters -DefaultProfile $context -ErrorAction Stop
    if ($deployment.ProvisioningState -ne 'Succeeded') {
        throw "Shared HorizonDB fixture deployment did not succeed. Provisioning state: '$($deployment.ProvisioningState)'."
    }

    $nodes = @(Get-AzHorizonDbNode -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
    if ($nodes.Count -ne 1 -or [string]::IsNullOrEmpty($nodes[0].Name) -or [string]::IsNullOrEmpty($nodes[0].Id)) {
        throw 'Expected the shared pool to contain exactly one node with a name and resource ID.'
    }
    $env.sharedNodeName = $nodes[0].Name
    $env.sharedNodeId = $nodes[0].Id
    if ($null -eq $TestName -or $TestName -contains 'Get-AzHorizonDbParameterGroup' -or $TestName -contains 'Update-AzHorizonDbParameterGroup' -or $TestName -contains 'Get-AzHorizonDbParameterGroupConnection' -or $TestName -contains 'HorizonDbPoolParameterGroup') {
        $parameterGroup = New-AzHorizonDbParameterGroup -ResourceGroupName $env.sharedResourceGroup -Name $env.sharedParameterGroupName -SubscriptionId $env.SubscriptionId -Location $env.location -PostgreSqlVersion '17' -Tag @{ environment = 'production' } -Description 'Parameters for production transactional workloads' -Parameter @(Get-HorizonDbTestParameter) -ErrorAction Stop
        if ($parameterGroup.Name -ne $env.sharedParameterGroupName -or [string]::IsNullOrEmpty($parameterGroup.Id)) {
            throw 'Shared HorizonDB parameter group creation did not return the expected name and resource ID.'
        }
    }
    if ($null -eq $TestName -or $TestName -contains 'Get-AzHorizonDbParameterGroupConnection') {
        $parameterGroupId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/parameterGroups/$($env.sharedParameterGroupName)"
        $null = Update-AzHorizonDbPool -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -Name $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ParameterGroupResourceId $parameterGroupId -ParameterGroupApplyMethod 'Immediate' -Confirm:$false -ErrorAction Stop
    }

    $authenticationTests = @(
        'Get-AzHorizonDbAuthentication'
        'Get-AzHorizonDbMicrosoftEntraAuthentication'
        'Get-AzHorizonDbPasswordAuthentication'
        'Update-AzHorizonDbMicrosoftEntraAuthentication'
        'Update-AzHorizonDbPasswordAuthentication'
        'Get-AzHorizonDbMicrosoftEntraAdministrator'
        'New-AzHorizonDbMicrosoftEntraAdministrator'
        'Remove-AzHorizonDbMicrosoftEntraAdministrator'
    )
    if ($null -eq $TestName -or @($TestName | Where-Object { $_ -in $authenticationTests }).Count -gt 0) {
        $null = New-AzHorizonDbMicrosoftEntraAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -State 'Enabled' -ErrorAction Stop
        $password = New-HorizonDbTestPassword
        try {
            $null = New-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -State 'Enabled' -AdministratorLogin 'adminlogin1' -AdministratorLoginPassword $password -ErrorAction Stop
        }
        finally {
            $password.Dispose()
        }
    }

    $administratorPurposes = @()
    if ($null -eq $TestName -or $TestName -contains 'Get-AzHorizonDbMicrosoftEntraAdministrator') {
        $administratorPurposes += 'sharedAdmin'
    }
    if ($null -eq $TestName -or $TestName -contains 'New-AzHorizonDbMicrosoftEntraAdministrator') {
        $administratorPurposes += 'newAdmin', 'deleteAdmin'
    }
    if ($null -eq $TestName -or $TestName -contains 'Remove-AzHorizonDbMicrosoftEntraAdministrator') {
        $administratorPurposes += 'removeAdmin'
    }
    foreach ($purpose in $administratorPurposes) {
        $identityName = $env.AddWithCache($purpose + 'IdentityName', 'identity' + (RandomString $false 24), $UsePreviousConfigForRecord)
        $identity = New-AzUserAssignedIdentity -ResourceGroupName $env.sharedResourceGroup -Name $identityName -SubscriptionId $env.SubscriptionId -Location $env.location -ErrorAction Stop
        if ([string]::IsNullOrEmpty($identity.PrincipalId) -or [string]::IsNullOrEmpty($identity.TenantId)) {
            throw "Managed identity '$identityName' did not return a principal ID and tenant ID."
        }
        $env[$purpose + 'ObjectId'] = $identity.PrincipalId
        $env[$purpose + 'TenantId'] = $identity.TenantId
    }
    if ($administratorPurposes.Count -gt 0) {
        # Allow newly created service principals to propagate before creating database roles.
        Start-TestSleep -Seconds 300
    }
    if ($administratorPurposes -contains 'sharedAdmin') {
        $null = New-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ObjectId $env.sharedAdminObjectId -PrincipalName $env.sharedAdminIdentityName -PrincipalType 'ServicePrincipal' -TenantId $env.sharedAdminTenantId -ErrorAction Stop
    }
    Set-Content -Path (Join-Path $PSScriptRoot $envFile) -Value (ConvertTo-Json $env) -ErrorAction Stop

    if ($null -eq $TestName -or $TestName -contains 'New-AzHorizonDbCluster' -or $TestName -contains 'New-AzHorizonDbPool' -or $TestName -contains 'New-AzHorizonDbFirewallRule' -or $TestName -contains 'New-AzHorizonDbMicrosoftEntraAuthentication' -or $TestName -contains 'New-AzHorizonDbPasswordAuthentication' -or $TestName -contains 'New-AzHorizonDbParameterGroup') {
        $null = Az.Resources\New-AzResourceGroup -Name $env.clusterResourceGroup -Location $env.location -DefaultProfile $context -ErrorAction Stop
        $script:fixtureResourceGroups.Add(@{
            Name = $env.clusterResourceGroup
            SubscriptionId = $env.SubscriptionId
            Context = $context
        })

        if ($null -eq $TestName -or $TestName -contains 'New-AzHorizonDbPool') {
            foreach ($clusterName in @($env.newClusterPoolName, ($env.newClusterPoolName + '-expanded'))) {
                $cluster = New-AzHorizonDbCluster -ResourceGroupName $env.clusterResourceGroup -Name $clusterName -SubscriptionId $env.SubscriptionId -Location $env.location -PostgreSqlVersion '17' -BackupGeoRedundancy 'Disabled' -NetworkPublicAccess 'Disabled' -ErrorAction Stop
                $deadline = [DateTime]::UtcNow.AddMinutes(30)
                while ($cluster.ProvisioningState -in @('Accepted', 'Provisioning', 'Updating') -and [DateTime]::UtcNow -lt $deadline) {
                    Start-TestSleep -Seconds 30
                    $cluster = Get-AzHorizonDbCluster -ResourceGroupName $env.clusterResourceGroup -Name $clusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
                }
                if ($cluster.ProvisioningState -ne 'Succeeded') {
                    throw "New-pool test cluster did not succeed. Provisioning state: '$($cluster.ProvisioningState)'."
                }
            }
        }

        if ($null -eq $TestName -or $TestName -contains 'New-AzHorizonDbFirewallRule') {
            $parameters = @{
                location = $env.location
                clusterName = $env.newClusterName
                poolName = $env.newPoolName
            }
            $deployment = Az.Resources\New-AzResourceGroupDeployment -Name 'horizondb-new-firewall-fixture' -ResourceGroupName $env.clusterResourceGroup -Mode Incremental -TemplateFile (Join-Path $PSScriptRoot 'prereqs.json') -TemplateParameterObject $parameters -DefaultProfile $context -ErrorAction Stop
            if ($deployment.ProvisioningState -ne 'Succeeded') {
                throw "New-firewall test fixture deployment did not succeed. Provisioning state: '$($deployment.ProvisioningState)'."
            }
        } elseif ($TestName -contains 'New-AzHorizonDbMicrosoftEntraAuthentication' -or $TestName -contains 'New-AzHorizonDbPasswordAuthentication') {
            $cluster = New-AzHorizonDbCluster -ResourceGroupName $env.clusterResourceGroup -Name $env.newClusterName -SubscriptionId $env.SubscriptionId -Location $env.location -PostgreSqlVersion '17' -BackupGeoRedundancy 'Disabled' -NetworkPublicAccess 'Disabled' -ErrorAction Stop
            if ($cluster.ProvisioningState -ne 'Succeeded') {
                throw "New-authentication test cluster did not succeed. Provisioning state: '$($cluster.ProvisioningState)'."
            }
        }
    }
}
function cleanupEnv() {
    if ($TestMode -eq 'playback') {
        return
    }

    $cleanupErrors = [System.Collections.Generic.List[System.Exception]]::new()
    foreach ($resourceGroup in $script:fixtureResourceGroups.ToArray()) {
        try {
            # Deletion uses the profile's subscription even when a resource group ID is supplied.
            $null = Az.Resources\Remove-AzResourceGroup -Id "/subscriptions/$($resourceGroup.SubscriptionId)/resourceGroups/$($resourceGroup.Name)" -DefaultProfile $resourceGroup.Context -Confirm:$false -ErrorAction Stop
            $null = $script:fixtureResourceGroups.Remove($resourceGroup)
        }
        catch {
            $cleanupErrors.Add($_.Exception)
        }
    }
    if ($cleanupErrors.Count -gt 0) {
        $message = 'Failed to clean up HorizonDB test resource groups: ' + (($cleanupErrors | ForEach-Object { $_.Message }) -join '; ')
        throw [System.AggregateException]::new($message, $cleanupErrors)
    }
}

