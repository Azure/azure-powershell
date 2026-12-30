<!--
    Please leave this section at the top of the change log.

    Changes for the upcoming release should go under the section titled "Upcoming Release", and should adhere to the following format:

    ## Upcoming Release
    * Documented that a cluster's only pool cannot currently be deleted and added a pool deletion example.
    * Updated HorizonDB TypeSpec generation settings to exclude an unrelated service directive.
    * Added shared cluster and pool fixtures for HorizonDB integration tests.
    * Added sample cmdlet output based on the first API example response.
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
* Corrected module overview metadata so HorizonDB reference documentation can be published.

## Version 0.1.0
* Fixed missing generated module files that prevented module import and cmdlet discovery.
* Fixed conflicting protocol definitions for Fabric change data capture destinations that prevented the module from building.
* Added recorded coverage for expanded pool creation, verifying persisted compute, node count, and high-availability settings.
* Added integration test coverage for default parameter groups, authentication, Microsoft Entra administrators, and pool parameter group associations.
* Added cmdlet examples for cluster, pool, and parameter group management based on API version 2026-10-01-preview.
