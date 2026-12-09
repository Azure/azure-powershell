if(($null -eq $TestName) -or ($TestName -contains 'Update-AzHorizonDbMicrosoftEntraAuthentication'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Update-AzHorizonDbMicrosoftEntraAuthentication.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Update-AzHorizonDbMicrosoftEntraAuthentication' {
    It 'UpdateExpanded' {
        foreach ($state in @('Disabled', 'Enabled')) {
            $authentication = Update-AzHorizonDbMicrosoftEntraAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -State $state -Confirm:$false -ErrorAction Stop
            $authentication.Name | Should -Be 'microsoftEntra'
            $authentication.State | Should -Be $state
            $authentication.ProvisioningState | Should -Be 'Succeeded'
            $saved = Get-AzHorizonDbMicrosoftEntraAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
            $saved.State | Should -Be $state
        }
    }

    It 'UpdateViaJsonString' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'UpdateViaJsonFilePath' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'UpdateViaIdentityExpanded' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }
}
