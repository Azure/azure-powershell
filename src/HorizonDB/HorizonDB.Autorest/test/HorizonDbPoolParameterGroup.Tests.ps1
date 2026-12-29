if (($null -eq $TestName) -or ($TestName -contains 'HorizonDbPoolParameterGroup')) {
    . (Join-Path $PSScriptRoot 'loadEnv.ps1')
    $TestRecordingFile = Join-Path $PSScriptRoot 'HorizonDbPoolParameterGroup.Recording.json'
    $currentPath = $PSScriptRoot
    while (-not $mockingPath) {
        $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
        $currentPath = Split-Path -Path $currentPath -Parent
    }
    . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'HorizonDbPoolParameterGroup' {
    It 'Associates a custom parameter group and restores the default' {
        $parameterGroupId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/parameterGroups/$($env.sharedParameterGroupName)"
        $poolId = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.sharedResourceGroup)/providers/Microsoft.HorizonDb/clusters/$($env.sharedClusterName)/pools/$($env.sharedPoolName)"
        $defaultGroup = Get-AzHorizonDbDefaultParameterGroup -Location $env.location -Name 'default_pg17' -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $defaultGroup.Id | Should -Not -BeNullOrEmpty

        $null = Update-AzHorizonDbPool -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -Name $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ParameterGroupResourceId $parameterGroupId -ParameterGroupApplyMethod 'Immediate' -Confirm:$false -ErrorAction Stop
        $pool = Get-AzHorizonDbPool -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -Name $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $pool.ParameterGroupResourceId | Should -Be $parameterGroupId
        $pool.ParameterGroupApplyMethod | Should -Be 'Immediate'
        $pool.ProvisioningState | Should -Be 'Succeeded'
        $connections = @(Get-AzHorizonDbParameterGroupConnection -ResourceGroupName $env.sharedResourceGroup -ParameterGroupName $env.sharedParameterGroupName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($connections | Where-Object { $_.PoolResourceId -eq $poolId }).Count | Should -Be 1

        $null = Update-AzHorizonDbPool -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -Name $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ParameterGroupResourceId $defaultGroup.Id -ParameterGroupApplyMethod 'Immediate' -Confirm:$false -ErrorAction Stop
        $saved = Get-AzHorizonDbPool -ResourceGroupName $env.sharedResourceGroup -ClusterName $env.sharedClusterName -Name $env.sharedPoolName -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $saved.ParameterGroupResourceId | Should -Be $defaultGroup.Id
        $saved.ProvisioningState | Should -Be 'Succeeded'
        $connections = @(Get-AzHorizonDbParameterGroupConnection -ResourceGroupName $env.sharedResourceGroup -ParameterGroupName $env.sharedParameterGroupName -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($connections | Where-Object { $_.PoolResourceId -eq $poolId }).Count | Should -Be 0
    }
}
