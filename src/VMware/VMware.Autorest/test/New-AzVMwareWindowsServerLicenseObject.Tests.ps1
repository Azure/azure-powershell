if(($null -eq $TestName) -or ($TestName -contains 'New-AzVMwareWindowsServerLicenseObject'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'New-AzVMwareWindowsServerLicenseObject.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'New-AzVMwareWindowsServerLicenseObject' {
    It 'creates a WindowsServerLicense object with the WindowsServer kind' {
        $license = New-AzVMwareWindowsServerLicenseObject
        $license | Should -BeOfType 'Microsoft.Azure.PowerShell.Cmdlets.VMware.Models.WindowsServerLicense'
        $license.Kind | Should -Be 'WindowsServer'
    }
}
