if(($null -eq $TestName) -or ($TestName -contains 'Remove-AzHorizonDbParameterGroup'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Remove-AzHorizonDbParameterGroup.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Remove-AzHorizonDbParameterGroup' {
    BeforeEach {
        $script:removeParameterGroup = $null
        $script:parameterGroupDeleted = $false
        $script:removeParameterGroup = New-AzHorizonDbParameterGroup -ResourceGroupName $env.sharedResourceGroup -Name 'remove-parameter-group-01' -SubscriptionId $env.SubscriptionId -Location $env.location -PostgreSqlVersion '17' -Parameter @(Get-HorizonDbTestParameter) -ErrorAction Stop
        $script:removeParameterGroup.Name | Should -Be 'remove-parameter-group-01'
        $script:removeParameterGroup.Id | Should -Not -BeNullOrEmpty
        $script:removeParameterGroup.ProvisioningState | Should -Be 'Succeeded'
    }

    AfterEach {
        if ($null -ne $script:removeParameterGroup -and -not $script:parameterGroupDeleted) {
            $null = Remove-AzHorizonDbParameterGroup -InputObject @{ Id = $script:removeParameterGroup.Id } -Confirm:$false -ErrorAction Stop
        }
    }

    function Assert-ParameterGroupDeleted {
        param($Result)

        $Result | Should -Be $true
        $script:parameterGroupDeleted = $true
        $parameterGroups = @(Get-AzHorizonDbParameterGroup -ResourceGroupName $env.sharedResourceGroup -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        @($parameterGroups | Where-Object { $_.Name -eq $script:removeParameterGroup.Name }).Count | Should -Be 0
    }

    It 'Delete' {
        $removed = Remove-AzHorizonDbParameterGroup -ResourceGroupName $env.sharedResourceGroup -Name $script:removeParameterGroup.Name -SubscriptionId $env.SubscriptionId -PassThru -Confirm:$false -ErrorAction Stop

        Assert-ParameterGroupDeleted $removed
    }

    It 'DeleteViaIdentity' {
        $removed = Remove-AzHorizonDbParameterGroup -InputObject @{ Id = $script:removeParameterGroup.Id } -PassThru -Confirm:$false -ErrorAction Stop

        Assert-ParameterGroupDeleted $removed
    }
}
