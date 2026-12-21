if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbMicrosoftEntraAdministrator'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbMicrosoftEntraAdministrator.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbMicrosoftEntraAdministrator' {
    It 'List' {
        $administrators = @(Get-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        $matching = @($administrators | Where-Object { $_.ObjectId -eq $env.sharedAdminObjectId })
        $matching.Count | Should -Be 1
        $matching[0].PrincipalName | Should -Be $env.sharedAdminIdentityName
        $matching[0].PrincipalType | Should -Be 'ServicePrincipal'
        $matching[0].TenantId | Should -Be $env.sharedAdminTenantId
    }

    It 'Get' {
        $administrator = Get-AzHorizonDbMicrosoftEntraAdministrator -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -ObjectId $env.sharedAdminObjectId -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $administrator.ObjectId | Should -Be $env.sharedAdminObjectId
        $administrator.PrincipalName | Should -Be $env.sharedAdminIdentityName
        $administrator.PrincipalType | Should -Be 'ServicePrincipal'
        $administrator.TenantId | Should -Be $env.sharedAdminTenantId
        $administrator.ProvisioningState | Should -Be 'Succeeded'
    }

    It 'GetViaIdentityCluster' {
        $administrator = Get-AzHorizonDbMicrosoftEntraAdministrator -ClusterInputObject @{ SubscriptionId = $env.SubscriptionId; ResourceGroupName = $env.sharedResourceGroup; ClusterName = $env.sharedClusterName } -ObjectId $env.sharedAdminObjectId -ErrorAction Stop
        $administrator.ObjectId | Should -Be $env.sharedAdminObjectId
        $administrator.PrincipalName | Should -Be $env.sharedAdminIdentityName
    }

    It 'GetViaIdentity' {
        $id = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/microsoftEntraAdministrators/$($env.sharedAdminObjectId)"
        $administrator = Get-AzHorizonDbMicrosoftEntraAdministrator -InputObject @{ Id = $id } -ErrorAction Stop
        $administrator.Id | Should -Be $id
        $administrator.ObjectId | Should -Be $env.sharedAdminObjectId
        $administrator.PrincipalName | Should -Be $env.sharedAdminIdentityName
    }
}
