if(($null -eq $TestName) -or ($TestName -contains 'Update-AzHorizonDbPasswordAuthentication'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Update-AzHorizonDbPasswordAuthentication.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Update-AzHorizonDbPasswordAuthentication' {
    It 'UpdateExpanded' {
        $password = New-HorizonDbTestPassword
        try {
            $authentication = Update-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -AdministratorLoginPassword $password -Confirm:$false -ErrorAction Stop
            $authentication.State | Should -Be 'Enabled'
            $authentication.AdministratorLogin | Should -Be 'adminlogin1'

            $authentication = Update-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -State 'Disabled' -Confirm:$false -ErrorAction Stop
            $authentication.State | Should -Be 'Disabled'
            $saved = Get-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
            $saved.State | Should -Be 'Disabled'
            $saved.AdministratorLogin | Should -Be 'adminlogin1'

            $authentication = Update-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -State 'Enabled' -AdministratorLoginPassword $password -Confirm:$false -ErrorAction Stop
            $authentication.State | Should -Be 'Enabled'
            $saved = Get-AzHorizonDbPasswordAuthentication -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
            $saved.Name | Should -Be 'passwordMethod'
            $saved.State | Should -Be 'Enabled'
            $saved.AdministratorLogin | Should -Be 'adminlogin1'
        }
        finally {
            $password.Dispose()
            if ($TestMode -eq 'record' -and (Test-Path -LiteralPath $TestRecordingFile)) {
                Protect-HorizonDbPasswordRecording -Path $TestRecordingFile
            }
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
