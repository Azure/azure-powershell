if(($null -eq $TestName) -or ($TestName -contains 'Get-AzHorizonDbCapability'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzHorizonDbCapability.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzHorizonDbCapability' {
    It 'Get' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'List' {
        # Both variants have identical public parameters; select List rather than the singleton default.
        $capabilities = @(& (Get-Module Az.HorizonDB) {
            param($Location, $SubscriptionId, $Pipeline)

            Get-AzHorizonDbCapability_List -Location $Location -SubscriptionId $SubscriptionId -HttpPipelinePrepend $Pipeline -ErrorAction Stop
        } $env.location $env.SubscriptionId $Mock)

        $capabilities.Count | Should -BeGreaterThan 0
        foreach ($capability in $capabilities) {
            $capability | Should -BeOfType ([Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.ICapability])
        }
    }

    It 'GetViaIdentity' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }
}
