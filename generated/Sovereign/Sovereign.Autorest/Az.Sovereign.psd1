@{
  GUID = '90bcaac7-f87b-4ea7-8d20-dfb743290081'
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
  FunctionsToExport = 'Get-AzSovereignViewOperation', 'Invoke-AzSovereignComplianceSovereignViewOperationDetail', 'Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail', 'Invoke-AzSovereignComplianceSovereignViewOperationSummary', 'Invoke-AzSovereignFilterSovereignViewOperationValue', 'Invoke-AzSovereignOperationalSovereignViewOperationStatus', 'Invoke-AzSovereignRemediateSovereignViewOperation', 'Invoke-AzSovereignResultSovereignViewOperationRemediation', 'New-AzSovereignView', 'Remove-AzSovereignViewOperation', 'Update-AzSovereignViewOperation'
  PrivateData = @{
    PSData = @{
      Tags = 'Azure', 'ResourceManager', 'ARM', 'PSModule', 'Sovereign'
      LicenseUri = 'https://aka.ms/azps-license'
      ProjectUri = 'https://github.com/Azure/azure-powershell'
      ReleaseNotes = ''
    }
  }
}
