@{
  GUID = 'b66e8c17-0f3b-4a3e-950b-3f85baae89d8'
  RootModule = './Az.Sovereign.psm1'
  ModuleVersion = '0.1.0'
  CompatiblePSEditions = 'Core', 'Desktop'
  Author = 'Microsoft Corporation'
  CompanyName = 'Microsoft Corporation'
  Copyright = 'Microsoft Corporation. All rights reserved.'
  Description = 'Microsoft Azure PowerShell: Sovereign cmdlets'
  PowerShellVersion = '5.1'
  DotNetFrameworkVersion = '4.7.2'
  RequiredAssemblies = './bin/Az.Sovereign.private.dll'
  FormatsToProcess = './Az.Sovereign.format.ps1xml'
  FunctionsToExport = 'Get-AzSovereignView', 'Get-AzSovereignViewComplianceDetail', 'Get-AzSovereignViewComplianceSummary', 'Get-AzSovereignViewFilterValue', 'Get-AzSovereignViewOperationalStatus', 'Get-AzSovereignViewRemediationResult', 'Get-AzSovereignViewResourceComplianceDetail', 'Invoke-AzSovereignViewRemediation', 'New-AzSovereignView', 'Remove-AzSovereignView', 'Update-AzSovereignView'
  PrivateData = @{
    PSData = @{
      Tags = 'Azure', 'ResourceManager', 'ARM', 'PSModule', 'Sovereign'
      LicenseUri = 'https://aka.ms/azps-license'
      ProjectUri = 'https://github.com/Azure/azure-powershell'
      ReleaseNotes = ''
    }
  }
}
