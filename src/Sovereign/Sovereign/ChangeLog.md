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

## Version 0.1.0
* First preview release for module Az.Sovereign
* Updated Sovereign View lifecycle tests to use `New-AzSovereignView` with dedicated baseline data residency policy assignments.
* Fixed `Invoke-AzSovereignRemediateSovereignViewOperation` returning an empty remediation ID when the completed operation response nests the ID under properties.
* Fixed `New-AzSovereignView` returning before creation completes when `NoWait` is omitted or explicitly false.
* Fixed policy assignment version references and duplicate confirmation prompts when creating a Sovereign View with dedicated assignments.
* Added `New-AzSovereignView` to register the resource provider, create dedicated non-enforcing policy assignments, and create a Sovereign View at selected subscription and management group scopes.
