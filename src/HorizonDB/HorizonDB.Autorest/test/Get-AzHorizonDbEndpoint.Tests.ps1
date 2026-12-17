if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbEndpoint'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbEndpoint.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbEndpoint' {
    function Assert-ClusterEndpoint {
        param($Endpoint)

        $clusterId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)"
        $Endpoint.Name | Should -Be $env.sharedClusterName
        $Endpoint.Id | Should -Be "$clusterId/endpoints/$($env.sharedClusterName)"
        $Endpoint.ResourceGroupName | Should -Be $env.sharedResourceGroup
        $Endpoint.Scope | Should -Be 'Cluster'
        $Endpoint.Role | Should -Be 'ReadWrite'
        $Endpoint.FullyQualifiedDomainName | Should -Not -BeNullOrEmpty
    }

    It 'List' {
        $endpoints = @(Get-AzHorizonDbEndpoint -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        $matching = @($endpoints | Where-Object { $_.Name -eq $env.sharedClusterName })

        $matching.Count | Should -Be 1
        Assert-ClusterEndpoint $matching[0]
    }

    It 'Get' {
        $endpoint = Get-AzHorizonDbEndpoint -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -Name $env.sharedClusterName -SubscriptionId $env.SubscriptionId -ErrorAction Stop

        Assert-ClusterEndpoint $endpoint
    }

    It 'GetViaIdentityCluster' {
        $clusterId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)"
        $endpoint = Get-AzHorizonDbEndpoint -ClusterInputObject @{ Id = $clusterId } -Name $env.sharedClusterName -ErrorAction Stop

        Assert-ClusterEndpoint $endpoint
    }

    It 'GetViaIdentity' {
        $endpointId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/endpoints/$($env.sharedClusterName)"
        $endpoint = Get-AzHorizonDbEndpoint -InputObject @{ Id = $endpointId } -ErrorAction Stop

        Assert-ClusterEndpoint $endpoint
    }
}
