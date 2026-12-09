if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbParameterGroupConnection'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbParameterGroupConnection.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbParameterGroupConnection' {
    It 'List' {
        $connections = @(Get-AzHorizonDbParameterGroupConnection -ResourceGroupName $env.sharedResourceGroup -ParameterGroupName $env.sharedParameterGroupName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        $poolId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/pools/$($env.sharedPoolName)"
        @($connections | Where-Object { $_.PoolResourceId -eq $poolId }).Count | Should -Be 1
    }
}
