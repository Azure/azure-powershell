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
* Upgraded API version to 2026-06-02
    - Made `DevCenterProjectResourceId` optional: `New-AzMdpPool` no longer fails when it is omitted
    - Fixed `Get-AzMdpPool` and `Update-AzMdpPool` failing for pools without a Dev Center project
    - Added parameter `RuntimeConfigurationWorkFolder` to `New-AzMdpPool` and `Update-AzMdpPool`
* Migrated code generation from Swagger (AutoRest) to TypeSpec (TSP)

## Version 0.1.2
* Fixed module name in module metadata

## Version 0.1.1
* Upgraded nuget package to signed package.

## Version 0.1.0
* First preview release for module Az.Mdp

