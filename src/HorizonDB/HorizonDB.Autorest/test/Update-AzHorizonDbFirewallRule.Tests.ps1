if(($null -eq $TestName) -or ($TestName -contains 'Update-AzHorizonDbFirewallRule'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Update-AzHorizonDbFirewallRule.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Update-AzHorizonDbFirewallRule' {
    BeforeEach {
        $script:updateFirewallRule = $null
        $script:updateFirewallRule = New-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name 'update-firewall-rule-01' -SubscriptionId $env.SubscriptionId -StartIPAddress '10.0.0.1' -EndIPAddress '10.0.0.10' -Description 'Initial firewall rule' -ErrorAction Stop
    }

    AfterEach {
        if ($null -ne $script:updateFirewallRule) {
            $null = Remove-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name $script:updateFirewallRule.Name -SubscriptionId $env.SubscriptionId -Confirm:$false -ErrorAction Stop
        }
    }

    function Assert-UpdatedFirewallRule {
        param($Rule)

        $persisted = Get-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name $script:updateFirewallRule.Name -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        foreach ($actual in @($Rule, $persisted)) {
            $actual.Name | Should -Be $script:updateFirewallRule.Name
            $actual.Id | Should -Be $script:updateFirewallRule.Id
            $actual.ResourceGroupName | Should -Be $env.sharedResourceGroup
            $actual.StartIPAddress | Should -Be '10.0.1.1'
            $actual.EndIPAddress | Should -Be '10.0.1.20'
        }
        $persisted.Description | Should -Be $Rule.Description
        $persisted.ProvisioningState | Should -Be 'Succeeded'
    }

    It 'UpdateExpanded' {
        $rule = Update-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name $script:updateFirewallRule.Name -SubscriptionId $env.SubscriptionId -StartIPAddress '10.0.1.1' -EndIPAddress '10.0.1.20' -Description 'Updated firewall rule' -Confirm:$false -ErrorAction Stop

        Assert-UpdatedFirewallRule $rule
    }

    It 'UpdateViaIdentityPoolExpanded' {
        $poolId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/pools/$($env.sharedPoolName)"
        $rule = Update-AzHorizonDbFirewallRule -PoolInputObject @{ Id = $poolId } -Name $script:updateFirewallRule.Name -StartIPAddress '10.0.1.1' -EndIPAddress '10.0.1.20' -Description 'Updated firewall rule' -Confirm:$false -ErrorAction Stop

        Assert-UpdatedFirewallRule $rule
    }

    It 'UpdateViaIdentityClusterExpanded' {
        $clusterId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)"
        $rule = Update-AzHorizonDbFirewallRule -ClusterInputObject @{ Id = $clusterId } -PoolName $env.sharedPoolName -Name $script:updateFirewallRule.Name -StartIPAddress '10.0.1.1' -EndIPAddress '10.0.1.20' -Description 'Updated firewall rule' -Confirm:$false -ErrorAction Stop

        Assert-UpdatedFirewallRule $rule
    }

    It 'UpdateViaIdentityExpanded' {
        $rule = Update-AzHorizonDbFirewallRule -InputObject @{ Id = $script:updateFirewallRule.Id } -StartIPAddress '10.0.1.1' -EndIPAddress '10.0.1.20' -Description 'Updated firewall rule' -Confirm:$false -ErrorAction Stop

        Assert-UpdatedFirewallRule $rule
    }
}
