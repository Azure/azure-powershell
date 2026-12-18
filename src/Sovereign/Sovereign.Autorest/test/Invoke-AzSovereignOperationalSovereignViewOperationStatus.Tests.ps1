if(($null -eq $TestName) -or ($TestName -contains 'Invoke-AzSovereignOperationalSovereignViewOperationStatus'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Invoke-AzSovereignOperationalSovereignViewOperationStatus.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Invoke-AzSovereignOperationalSovereignViewOperationStatus' {
    It 'OperationalExpanded' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'OperationalViaJsonString' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'OperationalViaJsonFilePath' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'Operational' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'OperationalViaIdentityExpanded' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'OperationalViaIdentity' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }
}
