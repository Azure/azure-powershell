@{
  GUID = '3c51ed80-5f6c-4d6a-bdfd-996972887b46'
  RootModule = './Az.Alb.psm1'
  ModuleVersion = '0.1.4'
  CompatiblePSEditions = 'Core', 'Desktop'
  Author = 'Microsoft Corporation'
  CompanyName = 'Microsoft Corporation'
  Copyright = 'Microsoft Corporation. All rights reserved.'
  Description = 'Microsoft Azure PowerShell: Alb cmdlets'
  PowerShellVersion = '5.1'
  DotNetFrameworkVersion = '4.7.2'
  RequiredAssemblies = './bin/Az.Alb.private.dll'
  FormatsToProcess = './Az.Alb.format.ps1xml'
  FunctionsToExport = 'Get-AzAlb', 'Get-AzAlbAssociation', 'Get-AzAlbFrontend', 'Get-AzAlbPrivateEndpointConnection', 'Get-AzAlbPrivateLinkResource', 'Get-AzAlbSecurityPolicy', 'New-AzAlb', 'New-AzAlbAssociation', 'New-AzAlbFrontend', 'New-AzAlbSecurityPolicyWaf', 'Remove-AzAlb', 'Remove-AzAlbAssociation', 'Remove-AzAlbFrontend', 'Remove-AzAlbPrivateEndpointConnection', 'Remove-AzAlbSecurityPolicy', 'Update-AzAlb', 'Update-AzAlbAssociation', 'Update-AzAlbFrontend', 'Update-AzAlbPrivateEndpointConnection', 'Update-AzAlbSecurityPolicyWaf'
  PrivateData = @{
    PSData = @{
      Tags = 'Azure', 'ResourceManager', 'ARM', 'PSModule', 'Alb'
      LicenseUri = 'https://aka.ms/azps-license'
      ProjectUri = 'https://github.com/Azure/azure-powershell'
      ReleaseNotes = ''
    }
  }
}
