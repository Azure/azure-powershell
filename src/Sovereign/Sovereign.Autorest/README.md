<!-- region Generated -->
# Az.Sovereign
This directory contains the PowerShell module for the Sovereign service.

---
## Info
- Modifiable: yes
- Generated: all
- Committed: yes
- Packaged: yes

---
## Detail
This module was primarily generated via [AutoRest](https://github.com/Azure/autorest) using the [PowerShell](https://github.com/Azure/autorest.powershell) extension.

## Module Requirements
- [Az.Accounts module](https://www.powershellgallery.com/packages/Az.Accounts/), version 2.7.5 or greater

## Authentication
AutoRest does not generate authentication code for the module. Authentication is handled via Az.Accounts by altering the HTTP payload before it is sent.

## Development
For information on how to develop for `Az.Sovereign`, see [how-to.md](how-to.md).
<!-- endregion -->

---
### AutoRest Configuration
> see https://aka.ms/autorest

```yaml

commit: 555a83a9c7dac909f7d15347990d0a9e61fb0513

require:
  - $(this-folder)/../../readme.azure.noprofile.md
  - $(repo)/specification/sovereign/resource-manager/Microsoft.Sovereign/Sovereign/readme.md

try-require:
  - $(repo)/specification/sovereign/resource-manager/Microsoft.Sovereign/Sovereign/readme.powershell.md

input-file:
  - $(repo)/specification/sovereign/resource-manager/Microsoft.Sovereign/Sovereign/preview/2026-10-31-preview/sovereign.json

module-version: 0.1.0

title: Sovereign
service-name: Sovereign
subject-prefix: $(service-name)

directive:

  # Keep the low-level create operation private so both assignment modes use the custom wrapper.
  - where:
      subject: ^SovereignViewOperation$
      verb: New
    hide: true

  # The public lifecycle commands act on a Sovereign View, not an operation.
  - where:
      subject: ^SovereignViewOperation$
      verb: ^(Get|Remove|Update)$
    set:
      subject: SovereignView

  # Use the resource name in all Sovereign View action cmdlets.
  - where:
      subject: ^ComplianceSovereignViewOperationDetail$
    set:
      subject: ComplianceSovereignViewDetail
  - where:
      subject: ^ComplianceSovereignViewOperationResourceDetail$
    set:
      subject: ComplianceSovereignViewResourceDetail
  - where:
      subject: ^ComplianceSovereignViewOperationSummary$
    set:
      subject: ComplianceSovereignViewSummary
  - where:
      subject: ^FilterSovereignViewOperationValue$
    set:
      subject: FilterSovereignViewValue
  - where:
      subject: ^OperationalSovereignViewOperationStatus$
    set:
      subject: OperationalSovereignViewStatus
  - where:
      subject: ^RemediateSovereignViewOperation$
    set:
      subject: RemediateSovereignView
  - where:
      subject: ^ResultSovereignViewOperationRemediation$
    set:
      subject: ResultSovereignViewRemediation

  # Match the CLI public surface: name availability is a preflight check in New-AzSovereignView.
  - where:
      subject: ^OperationNameAvailability(Local)?$
      verb: Test
    hide: true

  - where:
      variant: ^(Create|Update)(?!.*?(Expanded|JsonFilePath|JsonString))
    remove: true

  - where:
      variant: ^CreateViaIdentity$|^CreateViaIdentityExpanded$
    remove: true

  - where:
      verb: Set
    remove: true
```
