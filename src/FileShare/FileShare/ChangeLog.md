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
* Updated `Az.FileShare` to API version `2026-09-01`.
* Added managed identity and customer-managed key encryption support when creating or updating file shares, including key rotation and key-rotation status.
* Added `-ScaleMode` and HDD (hard disk drive) media tier support to file share provisioning, and offer filters to `Get-AzFileShareLimit` and `Get-AzFileShareProvisioningRecommendation`.
* Added `Start-AzFileShareRedundancyConversion` and `Get-AzFileShareRedundancyConversionStatus`, and exposed migration state on file shares.
* Preserved JSON string and JSON file updates in `Update-AzFileShare`.

## Version 1.0.0
* General availability for module Az.FileShare

## Version 0.1.0
* First preview release for module Az.FileShare

