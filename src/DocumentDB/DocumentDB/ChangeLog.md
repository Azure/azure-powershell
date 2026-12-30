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

## Version 0.1.1
* Clarified cluster creation and update help.
    - Use `Update-AzDocumentDBMongoCluster` to change selected cluster settings.
    - Cluster updates read the current resource and send the modified typed resource using PUT.
    - Distinguished automatic regional failover from high availability and manual promotion.
* Updated DocumentDB cmdlets from service API `2026-06-01` to Preview service API
  `2026-10-15-preview` using TypeSpec.
    - The service API selection does not change the module package version or release channel.
* Added optional automatic regional failover configuration to
  `New-AzDocumentDBMongoCluster` and `Update-AzDocumentDBMongoCluster`.
    - Use `ServiceManagedFailoverMode` with `Enabled` or `Disabled`; no default is declared.
    - Unrelated updates retain the mode returned by their initial read of the cluster.
    - `Get-AzDocumentDBMongoCluster` exposes the configured mode when returned by the service.
    - Automatic regional failover can lose writes that have not yet replicated.
    - High availability and manual Planned or Forced promotion remain separate features.
* Added `Planned` promotion support to `Switch-AzDocumentDBMongoCluster`.
    - Planned promotion waits for the replica to catch up with the primary before switching roles.
    - Forced promotion remains available for disaster recovery and can result in data loss.
* Corrected output metadata and help for `Switch-AzDocumentDBMongoCluster`.
    - No output is returned by default; `PassThru` returns Boolean true on success.
    - Aligned promotion examples and safety guidance for Planned and Forced.
* Clarified that `New-AzDocumentDBUser` requires a Microsoft Entra principal object ID,
  not an application (client) ID.

## Version 0.1.0
* First preview release for module Az.DocumentDB

