<!--
    Please leave this section at the top of the change log.

    Changes for the upcoming release should go under the section titled "Upcoming Release", and should adhere to the following format:

    ## Upcoming Release
    * Overview of change #1
        - Additional information about change #1
    * Overview of change #2
        - Additional information about change #2
        - Additional information about change #2
    * Overview of change #3
    * Overview of change #4
        - Additional information about change #4

    ## YYYY.MM.DD - Version X.Y.Z (Previous Release)
    * Overview of change #1
        - Additional information about change #1
-->
## Upcoming Release
* Updated the AVS VMware cmdlets api version to `2026-03-01`.
* Added cmdlet:
    - `Update-AzVMwareHost` to assign or remove host licenses, such as Azure Hybrid Benefit for Windows Server
    - `New-AzVMwareWindowsServerLicenseObject` helper cmdlet to construct a Windows Server license object for use with `Update-AzVMwareHost -License`
* Added `License` to the output of `Get-AzVMwareHost`
* Added maintenance activities, group, relationships and scheduling recommendations to the output of `Get-AzVMwareMaintenance`, `Invoke-AzVMwareScheduleMaintenance` and `Invoke-AzVMwareRescheduleMaintenance`

## Version 0.10.0
* Fixed missing `New-AzVMwareVcf5LicenseObject` and `-VcfLicense` on `New-AzVMwarePrivateCloud` in package `0.9.1`; both are now generated and exported.

## Version 0.9.1
* Added `-VcfLicense` parameter to `New-AzVMwarePrivateCloud` to support setting a VMware Cloud Foundation (VCF) license during private cloud provisioning
    - Added `New-AzVMwareVcf5LicenseObject` helper cmdlet to construct a VCF 5.0 license object for use with `-VcfLicense`

## Version 0.9.0
* Updated the AVS VMware cmdlets api version to `2025-09-01`. 
* Added cmdlet:
    - `Get-AzVMwareLicense`
    - `Get-AzVMwareLicenseProperty`
    - `Get-AzVMwareMaintenance`
    - `Get-AzVMwarePrivateCloudVcfLicense`
    - `Invoke-AzVMwareInitiateMaintenanceCheck`
    - `Invoke-AzVMwareRescheduleMaintenance`
    - `Invoke-AzVMwareScheduleMaintenance`
    - `New-AzVMwareLicense`
    - `Remove-AzVMwareLicense`
    - `Update-AzVMwareLicense`
    - `Test-AzVMwareServiceComponentAvailability`

## Version 0.8.0
* Updated the AVS VMware cmdlets api version to `2024-09-01`. 
* Added cmdlet:
    - `Get-AzVMwareHost`
    - `Get-AzVMwareSku`
    - `Get-AzVMwareProvisionedNetwork`
    - `Get-AzVMwarePureStoragePolicy`
    - `New-AzVMwarePureStoragePolicy`
    - `Update-AzVMwarePureStoragePolicy`
    - `Remove-AzVMwarePureStoragePolicy`

## Version 0.7.2
* Upgraded nuget package to signed package.

## Version 0.7.1
* Fixed secrets exposure in example documentation.

## Version 0.7.0
* Updated the AVS VMware cmdlets api version to `2023-09-01`. 

## Version 0.6.2
* Introduced secrets detection feature to safeguard sensitive data.

## Version 0.6.1
* Introduced secrets detection feature to safeguard sensitive data.

## Version 0.6.0
* Updated api version to `2023-03-01`

## Version 0.5.0
* Added cmdlet:
    - `Get-AzVMwareDatastore`
    - `New-AzVMwareDatastore`
    - `Remove-AzVMwareDatastore`

## Version 0.4.0
* Upgrade API version to 2021-12-01
* Added cmdlet:
    - `Get-AzVMwareVirtualMachine`
    - `New-AzVMwarePlacementPolicy`
    - `Update-AzVMwarePlacementPolicy`
    - `Remove-AzVMwarePlacementPolicy`

## Version 0.3.0
* Updated api version to `2021-06-01`.
* Created some new cmdlets:
  * `New-AzVMwareAddon`, `Get-AzVMwareAddon`, `Remove-AzVMwareAddon`
  * `New-AzVMwareAddonSrmPropertiesObject`
  * `New-AzVMwareAddonVrPropertiesObject`
  * `New-AzVMwareCloudLink`, `Get-AzVMwareCloudLink`, `Remove-AzVMwareCloudLink`
  * `New-AzVMwareGlobalReachConnection`, `Get-AzVMwareGlobalReachConnection`, `Remove-AzVMwareGlobalReachConnection`
  * `New-AzVMwarePrivateCloudAdminCredential`
  * `New-AzVMwarePrivateCloudNsxtPassword`
  * `New-AzVMwarePrivateCloudVcenterPassword`
  * `New-AzVMwarePSCredentialExecutionParameterObject`
  * `New-AzVMwareScriptSecureStringExecutionParameterObject`

## Version 0.2.0
* [BreakingChange] Renamed module to Az.VMware
* Set confirmation prompt poped by default
* Displayed legal term and added parameter `AcceptEULA` for `New-AzVMwarePrivateCloud`

## Version 0.1.0
* First preview release for module Az.VMWare
