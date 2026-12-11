if(($null -eq $TestName) -or ($TestName -contains 'New-AzHorizonDbMicrosoftEntraAdministrator'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'New-AzHorizonDbMicrosoftEntraAdministrator.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'New-AzHorizonDbMicrosoftEntraAdministrator' {
    It 'CreateExpanded' {
        $administrator = New-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ObjectId $env.newAdminObjectId -PrincipalName $env.newAdminIdentityName -PrincipalType 'ServicePrincipal' -TenantId $env.newAdminTenantId -ErrorAction Stop
        $administrator.Name | Should -Be $env.newAdminObjectId
        $administrator.ObjectId | Should -Be $env.newAdminObjectId
        $administrator.PrincipalName | Should -Be $env.newAdminIdentityName
        $administrator.PrincipalType | Should -Be 'ServicePrincipal'
        $administrator.TenantId | Should -Be $env.newAdminTenantId
        $administrator.ProvisioningState | Should -Be 'Succeeded'
    }

    It 'Delete' {
        $administrator = New-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ObjectId $env.deleteAdminObjectId -PrincipalName $env.deleteAdminIdentityName -PrincipalType 'ServicePrincipal' -TenantId $env.deleteAdminTenantId -ErrorAction Stop
        $administrator.ObjectId | Should -Be $env.deleteAdminObjectId
        Remove-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -ObjectId $env.deleteAdminObjectId -SubscriptionId $env.SubscriptionId -PassThru -Confirm:$false -ErrorAction Stop | Should -Be $true
        $administrators = @(Get-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($administrators | Where-Object { $_.ObjectId -eq $env.deleteAdminObjectId }).Count | Should -Be 0
    }

    It 'CreateViaJsonString' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'CreateViaJsonFilePath' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'CreateViaIdentityClusterExpanded' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }
}
