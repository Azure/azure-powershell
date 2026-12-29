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
* Upgraded API version to 2026-03-01
* Added cmdlets for private endpoint connections of Application Gateway for Containers
    - `Get-AzAlbPrivateEndpointConnection`, `Update-AzAlbPrivateEndpointConnection` and `Remove-AzAlbPrivateEndpointConnection`
    - Connections are created from the consumer side, for example with `New-AzPrivateEndpoint`
* Added `Get-AzAlbPrivateLinkResource` to list the private link resources of an Application Gateway for Containers resource
* Added parameters `-PublicNetworkAccess`, `-AssociationId` and `-WafSecurityPolicyId` to `New-AzAlbFrontend` and `Update-AzAlbFrontend`
    - Setting `-PublicNetworkAccess Disabled` creates a private frontend that is reachable only through private endpoints
* Migrated module generation from AutoRest to TypeSpec
* [Breaking Change] Removed parameter `-Property` from `Update-AzAlb`
    - Use `-WafSecurityPolicyId` to set the Web Application Firewall (WAF) security policy instead

## Version 0.1.4
* Upgraded nuget package to signed package.

## Version 0.1.3
* Introduced secrets detection feature to safeguard sensitive data.

## Version 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

## Version 0.1.1
* Upgraded API version to 2023-11-01

## Version 0.1.0
* First preview release for module Az.Alb

