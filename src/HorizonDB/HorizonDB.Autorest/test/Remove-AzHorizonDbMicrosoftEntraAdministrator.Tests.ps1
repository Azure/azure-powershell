if(($null -eq $TestName) -or ($TestName -contains 'Remove-AzHorizonDbMicrosoftEntraAdministrator'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Remove-AzHorizonDbMicrosoftEntraAdministrator.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Remove-AzHorizonDbMicrosoftEntraAdministrator' {
    BeforeEach {
        $script:removeAdministrator = $null
        $script:administratorDeleted = $false
        $script:removeAdministrator = New-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ObjectId $env.removeAdminObjectId -PrincipalName $env.removeAdminIdentityName -PrincipalType 'ServicePrincipal' -TenantId $env.removeAdminTenantId -ErrorAction Stop
        $script:removeAdministrator.ObjectId | Should -Be $env.removeAdminObjectId
        $script:removeAdministrator.Id | Should -Not -BeNullOrEmpty
        $script:removeAdministrator.ProvisioningState | Should -Be 'Succeeded'
    }

    AfterEach {
        if ($null -ne $script:removeAdministrator -and -not $script:administratorDeleted) {
            $null = Remove-AzHorizonDbMicrosoftEntraAdministrator -InputObject @{ Id = $script:removeAdministrator.Id } -Confirm:$false -ErrorAction Stop
        }
    }

    function Assert-AdministratorDeleted {
        param($Result)

        $Result | Should -Be $true
        $script:administratorDeleted = $true
        $administrators = @(Get-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($administrators | Where-Object { $_.ObjectId -eq $env.removeAdminObjectId }).Count | Should -Be 0
    }

    It 'Delete' {
        $removed = Remove-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -ObjectId $env.removeAdminObjectId -SubscriptionId $env.SubscriptionId -PassThru -Confirm:$false -ErrorAction Stop

        Assert-AdministratorDeleted $removed
    }

    It 'DeleteViaIdentityCluster' {
        $clusterId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)"
        $removed = Remove-AzHorizonDbMicrosoftEntraAdministrator -ClusterInputObject @{ Id = $clusterId } -ObjectId $env.removeAdminObjectId -PassThru -Confirm:$false -ErrorAction Stop

        Assert-AdministratorDeleted $removed
    }

    It 'DeleteViaIdentity' {
        $removed = Remove-AzHorizonDbMicrosoftEntraAdministrator -InputObject @{ Id = $script:removeAdministrator.Id } -PassThru -Confirm:$false -ErrorAction Stop

        Assert-AdministratorDeleted $removed
    }
}
