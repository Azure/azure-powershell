if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbDefaultParameterGroup'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbDefaultParameterGroup.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbDefaultParameterGroup' {
    It 'List' {
        $groups = @(Get-AzHorizonDbDefaultParameterGroup -Location $env.location -SubscriptionId $env.SubscriptionId -ErrorAction Stop)
        $matching = @($groups | Where-Object { $_.Name -eq 'default_pg17' })
        $matching.Count | Should -Be 1
        $matching[0].PostgreSqlVersion | Should -Be '17'
        @($matching[0].Parameter).Count | Should -BeGreaterThan 0
    }

    It 'Get' {
        $group = Get-AzHorizonDbDefaultParameterGroup -Location $env.location -Name 'default_pg17' -SubscriptionId $env.SubscriptionId -ErrorAction Stop
        $group.Name | Should -Be 'default_pg17'
        $group.PostgreSqlVersion | Should -Be '17'
        $group.Id | Should -Be "/subscriptions/$($env.SubscriptionId)/providers/Microsoft.HorizonDb/locations/$($env.location)/parameterGroups/default_pg17"
        $workMem = @($group.Parameter | Where-Object { $_.Name -eq 'work_mem' })
        $workMem.Count | Should -Be 1
        $workMem[0].Value | Should -Be $workMem[0].DefaultValue
        $workMem[0].ValueSource | Should -Be 'SystemDefault'
    }

    It 'GetViaIdentityLocation' {
        $group = Get-AzHorizonDbDefaultParameterGroup -LocationInputObject @{ SubscriptionId = $env.SubscriptionId; Location = $env.location } -Name 'default_pg17' -ErrorAction Stop
        $group.Name | Should -Be 'default_pg17'
        $group.PostgreSqlVersion | Should -Be '17'
    }

    It 'GetViaIdentity' {
        $id = "/subscriptions/$($env.SubscriptionId)/providers/Microsoft.HorizonDb/locations/$($env.location)/parameterGroups/default_pg17"
        $group = Get-AzHorizonDbDefaultParameterGroup -InputObject @{ Id = $id } -ErrorAction Stop
        $group.Id | Should -Be $id
        $group.PostgreSqlVersion | Should -Be '17'
    }
}
