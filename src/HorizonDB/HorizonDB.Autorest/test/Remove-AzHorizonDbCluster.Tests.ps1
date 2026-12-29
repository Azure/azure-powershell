if(($null -eq $TestName) -or ($TestName -contains 'Remove-AzHorizonDbCluster'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Remove-AzHorizonDbCluster.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Remove-AzHorizonDbCluster' {
    BeforeEach {
        $script:removeCluster = $null
        $script:clusterDeleted = $false
        $name = $env.sharedClusterName + '-remove'
        $script:removeCluster = New-AzHorizonDbCluster -ResourceGroupName $env.sharedResourceGroup -Name $name -SubscriptionId $env.SubscriptionId -Location $env.location -PostgreSqlVersion '17' -BackupGeoRedundancy 'Disabled' -NetworkPublicAccess 'Disabled' -ErrorAction Stop
        $script:removeCluster.Name | Should -Be $name
        $script:removeCluster.Id | Should -Not -BeNullOrEmpty
        $script:removeCluster.ProvisioningState | Should -Be 'Succeeded'
    }

    AfterEach {
        if ($null -ne $script:removeCluster -and -not $script:clusterDeleted) {
            $null = Remove-AzHorizonDbCluster -InputObject @{ Id = $script:removeCluster.Id } -Confirm:$false -ErrorAction Stop
        }
    }

    function Assert-ClusterDeleted {
        param($Result)

        $Result | Should -Be $true
        $script:clusterDeleted = $true
        $clusters = @(Get-AzHorizonDbCluster -ResourceGroupName $env.sharedResourceGroup -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($clusters | Where-Object { $_.Name -eq $script:removeCluster.Name }).Count | Should -Be 0
    }

    It 'Delete' {
        $removed = Remove-AzHorizonDbCluster -ResourceGroupName $env.sharedResourceGroup -Name $script:removeCluster.Name -SubscriptionId $env.SubscriptionId -PassThru -Confirm:$false -ErrorAction Stop

        Assert-ClusterDeleted $removed
    }

    It 'DeleteViaIdentity' {
        $removed = Remove-AzHorizonDbCluster -InputObject @{ Id = $script:removeCluster.Id } -PassThru -Confirm:$false -ErrorAction Stop

        Assert-ClusterDeleted $removed
    }
}
