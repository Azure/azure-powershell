## Upcoming Release
* Updated Sovereign View lifecycle tests to use `New-AzSovereignView` with dedicated baseline data residency policy assignments.
* Fixed `Invoke-AzSovereignRemediateSovereignViewOperation` returning an empty remediation ID when the completed operation response nests the ID under properties.
* Fixed `New-AzSovereignView` returning before creation completes when `NoWait` is omitted or explicitly false.
* Fixed policy assignment version references and duplicate confirmation prompts when creating a Sovereign View with dedicated assignments.
* Added `New-AzSovereignView` to register the resource provider, create dedicated non-enforcing policy assignments, and create a Sovereign View at selected subscription and management group scopes.
