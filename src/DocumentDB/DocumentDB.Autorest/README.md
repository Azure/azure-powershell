<!-- region Generated -->
# Az.DocumentDB
This directory contains the PowerShell module for the DocumentDB service.

---
## Info
- Modifiable: yes
- Generated: all
- Committed: yes
- Packaged: yes

---
## Detail
This module is configured for generation from TypeSpec with the
`@azure-tools/typespec-powershell` emitter.

## Module Requirements
- [Az.Accounts module](https://www.powershellgallery.com/packages/Az.Accounts/),
  version 5.5.2 or greater

## Authentication
Authentication is handled by Az.Accounts through the existing Azure PowerShell HTTP
pipeline and configured Azure environment.

## Development
For information on how to develop for `Az.DocumentDB`, see [how-to.md](how-to.md).
<!-- endregion -->

## Public module compatibility

The public module requires Az.Accounts 5.5.2 or later, as declared by
[`../DocumentDB/Az.DocumentDB.psd1`](../DocumentDB/Az.DocumentDB.psd1). Generated
boilerplate does not override the public wrapper's requirement.

The standard build adaptation can raise the packaged minimum to the loaded Az.Accounts
version. Check the packaged module's manifest for the requirement of that artifact.

## TypeSpec configuration

[tsp-location.yaml](tsp-location.yaml) pins the unchanged specification source in
`Azure/azure-rest-api-specs` at commit `297111f73175df512b9ed916d0475912b7430608`.
[tspconfig.yaml](tspconfig.yaml) explicitly selects API `2026-10-15-preview` and owns
the PowerShell naming and public-surface directives. The standard build selects
`New-DevTSPModule` when `tsp-location.yaml` exists; this README is not a Swagger
generation input.

This is an intentional change from the September Stable service API to the October
Preview service API, not a module-package version change. The module version remains
`0.1.0`. The pinned upstream `main.tsp` imports its own `client.tsp`; this module does
not replace or modify either specification file.

Generation requires a PowerShell emitter containing the upstream TCGC 0.74
compatibility fix, together with the compatible TypeSpec dependency graph. Record the
exact emitter version, integrity and source provenance in the generation evidence.
An isolated offline evaluation of a local candidate does not establish official
publication or reproducible CI readiness. An upstream source package's version is not
proof of the published package version.

### Compatibility requirements

- Keep the existing public command names, parameter sets, and original model shapes.
  Preserve `ManagedServiceIdentityUserAssignedIdentities` as the identity dictionary
  model name; use the standard model-rename directive rather than a Swagger-only
  ModelerFour setting.
- Keep operation discovery, raw promotion, and raw New-User internal. Continue removing
  Private Link/private endpoint management, Update-User, and the extra Set variants.
- Keep `custom/Switch-AzDocumentDBMongoCluster.ps1` and
  `custom/New-AzDocumentDBUser.ps1`. The promotion wrapper requires and forwards
  `PromoteOption`, supports Planned and Forced, validates the source before
  `ShouldProcess`, and emits success only with `PassThru`. The user wrapper accepts
  the Microsoft Entra object ID without converting an application ID.
- Keep resource-group listing as `List` and subscription listing as `List1`. The
  TypeSpec source declares resource-group listing first, so do not copy the three
  Swagger-specific list-swapping directives. Verify the generated parameter sets.
- Keep Update as GET followed by a typed-model PUT. Do not expose a JSON update
  parameter set. The New JSON variants preserve the supplied body, but the selected
  API version still comes from TypeSpec configuration.
- Keep automatic failover optional, without a client default. An unrelated update
  must retain the value returned by GET, including an unknown future string value.
  Automatic failover is distinct from HA and manual Planned/Forced promotion.

Change `generate-info.json` whenever generation inputs change so the standard build
does not reuse an older generated module. Keep all three `UX/Microsoft.DocumentDB`
API-version values aligned with the selected service API.
