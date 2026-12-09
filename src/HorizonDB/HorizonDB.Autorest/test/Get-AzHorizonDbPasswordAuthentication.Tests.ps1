if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbPasswordAuthentication'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbPasswordAuthentication.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbPasswordAuthentication' {
    It 'Get' {
        $authentication = Get-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $authentication.Name | Should -Be 'passwordMethod'
        $authentication.State | Should -Be 'Enabled'
        $authentication.AdministratorLogin | Should -Be 'adminlogin1'
        $authentication.Id | Should -Be "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/authentications/passwordMethod"
    }

    It 'GetViaIdentity' {
        $id = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/authentications/passwordMethod"
        $authentication = Get-AzHorizonDbPasswordAuthentication -InputObject @{ Id = $id } -ErrorAction Stop
        $authentication.Id | Should -Be $id
        $authentication.State | Should -Be 'Enabled'
        $authentication.AdministratorLogin | Should -Be 'adminlogin1'
    }
}
