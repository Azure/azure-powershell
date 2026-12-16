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
* Onboarded the `Az.AppNetwork` module for the `Microsoft.AppLink` resource provider using the stable `2026-11-01` API.
    - Added Application Network cmdlets: `Get/New/Set/Update/Remove-AzAppNetwork`.
    - Added Application Network member cmdlets: `Get/New/Set/Update/Remove-AzAppNetworkMember`.
    - Added `Get-AzAppNetworkAvailableVersion` and `Get-AzAppNetworkMemberUpgradeHistory`.
    - Added `-ConnectivityProfileNetwork` to `New/Set/Update-AzAppNetworkMember`.
    - Exposed the managed control plane hostname as the read-only `ConnectivityProfileControlPlaneFqdn` member property once its DNS record is assigned.

## Version 0.1.0
* First preview release for module Az.AppNetwork
