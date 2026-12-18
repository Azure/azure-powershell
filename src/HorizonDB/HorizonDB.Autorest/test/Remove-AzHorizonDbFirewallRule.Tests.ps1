if(($null -eq $TestName) -or ($TestName -contains 'Remove-AzHorizonDbFirewallRule'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Remove-AzHorizonDbFirewallRule.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Remove-AzHorizonDbFirewallRule' {
    BeforeEach {
        $script:removeFirewallRule = $null
        $script:firewallRuleDeleted = $false
        $script:removeFirewallRule = New-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name 'remove-firewall-rule-01' -SubscriptionId $env.SubscriptionId -StartIPAddress '10.0.2.1' -EndIPAddress '10.0.2.10' -ErrorAction Stop
        $script:removeFirewallRule.Name | Should -Be 'remove-firewall-rule-01'
        $script:removeFirewallRule.Id | Should -Not -BeNullOrEmpty
        $script:removeFirewallRule.ProvisioningState | Should -Be 'Succeeded'
    }

    AfterEach {
        if ($null -ne $script:removeFirewallRule -and -not $script:firewallRuleDeleted) {
            $null = Remove-AzHorizonDbFirewallRule -InputObject @{ Id = $script:removeFirewallRule.Id } -Confirm:$false -ErrorAction Stop
        }
    }

    function Assert-FirewallRuleDeleted {
        param($Result)

        $Result | Should -Be $true
        $script:firewallRuleDeleted = $true
        $rules = @(Get-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($rules | Where-Object { $_.Name -eq $script:removeFirewallRule.Name }).Count | Should -Be 0
    }

    It 'Delete' {
        $removed = Remove-AzHorizonDbFirewallRule -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -PoolName $env.sharedPoolName -Name $script:removeFirewallRule.Name -SubscriptionId $env.SubscriptionId -PassThru -Confirm:$false -ErrorAction Stop

        Assert-FirewallRuleDeleted $removed
    }

    It 'DeleteViaIdentityPool' {
        $poolId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/pools/$($env.sharedPoolName)"
        $removed = Remove-AzHorizonDbFirewallRule -PoolInputObject @{ Id = $poolId } -Name $script:removeFirewallRule.Name -PassThru -Confirm:$false -ErrorAction Stop

        Assert-FirewallRuleDeleted $removed
    }

    It 'DeleteViaIdentityCluster' {
        $clusterId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)"
        $removed = Remove-AzHorizonDbFirewallRule -ClusterInputObject @{ Id = $clusterId } -PoolName $env.sharedPoolName -Name $script:removeFirewallRule.Name -PassThru -Confirm:$false -ErrorAction Stop

        Assert-FirewallRuleDeleted $removed
    }

    It 'DeleteViaIdentity' {
        $removed = Remove-AzHorizonDbFirewallRule -InputObject @{ Id = $script:removeFirewallRule.Id } -PassThru -Confirm:$false -ErrorAction Stop

        Assert-FirewallRuleDeleted $removed
    }
}
