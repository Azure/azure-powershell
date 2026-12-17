if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbFirewallRule'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbFirewallRule.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbFirewallRule' {
    BeforeEach {
        $script:getFirewallRule = $null
        $script:getFirewallRule = New-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name 'get-firewall-rule-01' -SubscriptionId $env.SubscriptionId -StartIPAddress '10.0.0.1' -EndIPAddress '10.0.0.10' -Description 'Get firewall rule test' -ErrorAction Stop
    }

    AfterEach {
        if ($null -ne $script:getFirewallRule) {
            $null = Remove-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name $script:getFirewallRule.Name -SubscriptionId $env.SubscriptionId -Confirm:$false -ErrorAction Stop
        }
    }

    function Assert-TestFirewallRule {
        param($Rule)

        $Rule.Name | Should -Be $script:getFirewallRule.Name
        $Rule.Id | Should -Be $script:getFirewallRule.Id
        $Rule.ResourceGroupName | Should -Be $env.sharedResourceGroup
        $Rule.StartIPAddress | Should -Be '10.0.0.1'
        $Rule.EndIPAddress | Should -Be '10.0.0.10'
        $Rule.Description | Should -Be $script:getFirewallRule.Description
        $Rule.ProvisioningState | Should -Be 'Succeeded'
    }

    It 'List' {
        $rules = @(Get-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        $matching = @($rules | Where-Object { $_.Name -eq $script:getFirewallRule.Name })

        $matching.Count | Should -Be 1
        Assert-TestFirewallRule $matching[0]
    }

    It 'Get' {
        $rule = Get-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name $script:getFirewallRule.Name -SubscriptionId $env.SubscriptionId -ErrorAction Stop

        Assert-TestFirewallRule $rule
    }

    It 'GetViaIdentityPool' {
        $poolId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/pools/$($env.sharedPoolName)"
        $rule = Get-AzHorizonDbFirewallRule -PoolInputObject @{ Id = $poolId } -Name $script:getFirewallRule.Name -ErrorAction Stop

        Assert-TestFirewallRule $rule
    }

    It 'GetViaIdentityCluster' {
        $clusterId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)"
        $rule = Get-AzHorizonDbFirewallRule -ClusterInputObject @{ Id = $clusterId } -PoolName $env.sharedPoolName -Name $script:getFirewallRule.Name -ErrorAction Stop

        Assert-TestFirewallRule $rule
    }

    It 'GetViaIdentity' {
        $rule = Get-AzHorizonDbFirewallRule -InputObject @{ Id = $script:getFirewallRule.Id } -ErrorAction Stop

        Assert-TestFirewallRule $rule
    }
}
