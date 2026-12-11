if(($null -eq $TestName) -or ($TestName -contains 'Update-AzDocumentDbMongoCluster'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Update-AzDocumentDbMongoCluster.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Update-AzDocumentDBMongoCluster' {
    BeforeAll {
        $rg = $env.crudRg + '-props'
        $cluster = $env.crudCluster + 'p'
        $loc = $env.location
        if ($TestMode -ne 'playback') { New-AzResourceGroup -Name $rg -Location $loc | Out-Null }
    }
    AfterAll {
        if ($TestMode -ne 'playback') { Remove-AzResourceGroup -Name $rg -ErrorAction SilentlyContinue | Out-Null }
    }

    It 'MongoCluster additional properties create + update coverage' {
        # Create a cluster exercising additional create-time properties: server version,
        # public network access, tags, allowed authentication modes, and preview features.
        $password = Get-DocumentDBTestPassword
        $created = New-AzDocumentDBMongoCluster -Name $cluster -ResourceGroupName $rg -Location $loc `
            -AdministratorUserName $env.adminUser -AdministratorPassword $password `
            -ComputeTier M30 -StorageSizeGb 128 -StorageType PremiumSSD `
            -ShardingShardCount 1 -HighAvailabilityTargetMode Disabled `
            -ServerVersion 7.0 -PublicNetworkAccess Enabled `
            -AuthConfigAllowedMode NativeAuth, MicrosoftEntraID `
            -PreviewFeature GeoReplicas -ServiceManagedFailoverMode Disabled `
            -Tag @{ env = 'prod'; team = 'cli' }
        $created.ProvisioningState | Should -Be 'Succeeded'
        $created.ServerVersion | Should -Be '7.0'
        $created.PublicNetworkAccess | Should -Be 'Enabled'
        $created.ServiceManagedFailoverMode | Should -Be 'Disabled'

        $show = Get-AzDocumentDBMongoCluster -Name $cluster -ResourceGroupName $rg -SubscriptionId $env.SubscriptionId
        $show.ServiceManagedFailoverMode | Should -Be 'Disabled'
        $listed = @(Get-AzDocumentDBMongoCluster -ResourceGroupName $rg -SubscriptionId $env.SubscriptionId |
            Where-Object { $_.Name -eq $cluster })
        $listed.Count | Should -Be 1
        $listed[0].ServiceManagedFailoverMode | Should -Be 'Disabled'

        # Enable the Mongo data API (only permitted once the cluster is provisioned and
        # while public network access is enabled). Mutations are wrapped in a conflict retry.
        $enabled = Invoke-DocumentDBMutation { Update-AzDocumentDBMongoCluster -Name $cluster -ResourceGroupName $rg -DataApiMode Enabled }
        $enabled.DataApiMode | Should -Be 'Enabled'
        $enabled.ServiceManagedFailoverMode | Should -Be 'Disabled'
        $show = Wait-DocumentDBClusterSucceeded -ResourceGroupName $rg -Name $cluster
        $show.ProvisioningState | Should -Be 'Succeeded'
        $show.ServiceManagedFailoverMode | Should -Be 'Disabled'

        # Disable the data API and public network access.
        $disabled = Invoke-DocumentDBMutation { Update-AzDocumentDBMongoCluster -Name $cluster -ResourceGroupName $rg -DataApiMode Disabled -PublicNetworkAccess Disabled }
        $disabled.DataApiMode | Should -Be 'Disabled'
        $disabled.PublicNetworkAccess | Should -Be 'Disabled'
        $disabled.ServiceManagedFailoverMode | Should -Be 'Disabled'
        $show = Wait-DocumentDBClusterSucceeded -ResourceGroupName $rg -Name $cluster
        $show.ProvisioningState | Should -Be 'Succeeded'
        $show.ServiceManagedFailoverMode | Should -Be 'Disabled'

        # Restrict authentication to Microsoft Entra ID only.
        $entraOnly = Invoke-DocumentDBMutation { Update-AzDocumentDBMongoCluster -Name $cluster -ResourceGroupName $rg -AuthConfigAllowedMode MicrosoftEntraID }
        $entraOnly | Should -Not -BeNullOrEmpty
        $entraOnly.ServiceManagedFailoverMode | Should -Be 'Disabled'
        $show = Wait-DocumentDBClusterSucceeded -ResourceGroupName $rg -Name $cluster
        $show.ProvisioningState | Should -Be 'Succeeded'
        $show.ServiceManagedFailoverMode | Should -Be 'Disabled'
    }
}
