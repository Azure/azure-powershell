if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbMicrosoftEntraAuthentication'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbMicrosoftEntraAuthentication.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbMicrosoftEntraAuthentication' {
    It 'Get' {
        $authentication = Get-AzHorizonDbMicrosoftEntraAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $authentication.Name | Should -Be 'microsoftEntra'
        $authentication.State | Should -Be 'Enabled'
        $authentication.ProvisioningState | Should -Be 'Succeeded'
        $authentication.Id | Should -Be "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/authentications/microsoftEntra"
    }

    It 'GetViaIdentity' {
        $id = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/authentications/microsoftEntra"
        $authentication = Get-AzHorizonDbMicrosoftEntraAuthentication -InputObject @{ Id = $id } -ErrorAction Stop
        $authentication.Id | Should -Be $id
        $authentication.State | Should -Be 'Enabled'
    }
}
