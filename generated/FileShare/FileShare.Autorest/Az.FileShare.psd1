@{
  GUID = '8288857f-1d58-40fb-a03e-772354a6c620'
  RootModule = './Az.FileShare.psm1'
  ModuleVersion = '1.0.0'
  CompatiblePSEditions = 'Core', 'Desktop'
  Author = 'Microsoft Corporation'
  CompanyName = 'Microsoft Corporation'
  Copyright = 'Microsoft Corporation. All rights reserved.'
  Description = 'Microsoft Azure PowerShell: FileShare cmdlets'
  PowerShellVersion = '5.1'
  DotNetFrameworkVersion = '4.7.2'
  RequiredAssemblies = './bin/Az.FileShare.private.dll'
  FormatsToProcess = './Az.FileShare.format.ps1xml'
  FunctionsToExport = 'Get-AzFileShare', 'Get-AzFileShareLimit', 'Get-AzFileShareProvisioningRecommendation', 'Get-AzFileShareRedundancyConversionStatus', 'Get-AzFileShareSnapshot', 'Get-AzFileShareUsageData', 'New-AzFileShare', 'New-AzFileShareSnapshot', 'Remove-AzFileShare', 'Remove-AzFileShareSnapshot', 'Start-AzFileShareRedundancyConversion', 'Test-AzFileShareNameAvailability', 'Update-AzFileShare', 'Update-AzFileShareSnapshot'
  PrivateData = @{
    PSData = @{
      Tags = 'Azure', 'ResourceManager', 'ARM', 'PSModule', 'FileShare'
      LicenseUri = 'https://aka.ms/azps-license'
      ProjectUri = 'https://github.com/Azure/azure-powershell'
      ReleaseNotes = ''
    }
  }
}
