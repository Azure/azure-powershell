<!-- region Generated -->
# Az.NetworkSecurity
This directory contains the PowerShell module for the NetworkSecurity service.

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
- [Az.Accounts module](https://www.powershellgallery.com/packages/Az.Accounts/), version 5.5.4 or greater

## Authentication
AutoRest does not generate authentication code for the module. Authentication is handled via Az.Accounts by altering the HTTP payload before it is sent.

## Development
For information on how to develop for `Az.NetworkSecurity`, see [how-to.md](how-to.md).
<!-- endregion -->

# Az.NetworkSecurity

Azure PowerShell management cmdlets for Microsoft.NetworkSecurity.

The module name and cmdlet design are provisional pending design review.
The service is in private preview. Subscriptions require the
`Microsoft.NetworkSecurity/NeuroShieldPreview` AFEC feature.

## AutoRest Configuration

> see https://aka.ms/autorest

```yaml
commit: f2d8237a043f0ac3cbe11741f19ebed60f1248cc
require:
  - $(this-folder)/../../readme.azure.noprofile.md
input-file:
  - $(repo)/specification/networksecurity/resource-manager/Microsoft.NetworkSecurity/neuroShield/preview/2026-10-01-preview/neuroShield.json

module-version: 0.1.0
title: NetworkSecurity
service-name: NetworkSecurity
subject-prefix: NetworkSecurity
resourcegroup-append: true

directive:
  # For binary cmdlets with no separate synopsis, keep the first sentence as the short help
  # and retain the full command-description below for Get-Help -Full and reference help.
  - from: PsProxyTypes.cs
    where: $
    transform: |
      const fallback = "Synopsis = synopsis.NullIfEmpty() ?? Description;";
      if (!$.includes(fallback)) { throw new Error("Cannot find the generated synopsis fallback."); }
      return $.replace(fallback, 'Synopsis = synopsis.NullIfEmpty() ?? System.Text.RegularExpressions.Regex.Split(Description, @"(?<=\\.)\\s+").First();');
  # An explicit prompt prevents PowerShell from treating a '>' inside example code as the prompt.
  # Add it only to comment-based help: Markdown code blocks should remain directly copyable.
  - from: PsProxyOutputs.cs
    where: $
    transform: |
      const example = '".Example" + "\\r\\n" + example.Code';
      if (!$.includes(example)) { throw new Error("Cannot find the generated example prompt."); }
      return $.replace(example, '".Example" + "\\r\\nPS> " + example.Code');
  - from: loadEnv.ps1
    where: $
    transform: |
      return $.replace(
        "Join-Path $PSScriptRoot '..\\$envFile'",
        "Join-Path (Split-Path -Path $PSScriptRoot -Parent) $envFile"
      ).replace(
        "Get-Content (Join-Path $PSScriptRoot $envFile)",
        "Get-Content -Path $envFilePath -Raw"
      );
  - from: README.md
    where: $
    transform: |
      return $.replace(
        /(^- \[Az\.Accounts module\].*version )2\.7\.5( or greater)/m,
        (_, prefix, suffix) => prefix + '5.5.4' + suffix
      );
  - where:
      verb: Set
    remove: true
  - where:
      verb: Update
      subject: NeuroShieldProtectedResource
    remove: true
  # Identify where to obtain the polling parameters.
  - where:
      verb: Get
      subject: NeuroShieldOperationStatuses
    set:
      subject: NeuroShieldOperationStatus
      command-description: Gets the status of an asynchronous NeuroShield operation. Use the location and operation ID from its polling URL.
  # Distinguish queuing a single mitigation from acting on the whole finding.
  - where:
      verb: Invoke
      subject: ExecuteNeuroShieldMitigation
    set:
      subject: NeuroShieldMitigationExecution
      command-description: Approves and queues a mitigation for execution. Specify the mitigation under its protected resource; the command returns the updated mitigation.
  # Describe the result of a finding-wide approval.
  - where:
      verb: Invoke
      subject: MitigateNeuroShieldFinding
    set:
      subject: NeuroShieldFindingMitigation
      command-description: Triggers mitigation for all awaiting-approval mitigations under a finding. The result lists the mitigations updated by the action.
  # Describe the result of a finding-wide rollback.
  - where:
      verb: Invoke
      subject: RollbackNeuroShieldFinding
    set:
      subject: NeuroShieldFindingRollback
      command-description: Rolls back succeeded rollbackable mitigations under a finding. The result lists the mitigations updated by the rollback request.
  # Explain how to limit rollback to one mitigation.
  - where:
      verb: Invoke
      subject: RollbackNeuroShieldMitigation
    set:
      subject: NeuroShieldMitigationRollback
      command-description: Rolls back a mitigation when rollback is available. To act on one mitigation rather than a whole finding, specify its mitigation ID under the protected resource.
  # Describe the upload request receipt rather than implying inventory is already available.
  - where:
      verb: Start
      subject: NeuroShieldProtectedResourceInventoryUpload
    set:
      verb: Invoke
      command-description: Requests a fresh inventory upload from the Neuron agents associated with a protected resource. The result identifies the accepted request, its expiry, and whether an existing request was reused.

  # Explain the supported lookup scopes in addition to the single-resource synopsis.
  - where: { verb: Get, subject: NeuroShield }
    set:
      command-description: Gets a NeuroShield resource. Specify its name and resource group to get one shield, or omit the name to list shields in a resource group or subscription.
  # Distinguish VM registrations from the underlying compute resources.
  - where: { verb: Get, subject: NeuroShieldProtectedResource }
    set:
      command-description: Gets a protected resource under a NeuroShield resource. Omit the protected resource name to list registrations under the shield, including their target resource IDs.
  # Explain both the per-target and shield-wide finding lists.
  - where: { verb: Get, subject: NeuroShieldFinding }
    set:
      command-description: Gets a finding under a protected resource. Use the finding ID for one result, or list findings for a protected resource or the entire shield to compare severity and status.
  # Explain both mitigation scopes and how to inspect a candidate before acting on it.
  - where: { verb: Get, subject: NeuroShieldMitigation }
    set:
      command-description: Gets a mitigation under a protected resource. List mitigations for a target or shield to compare rank, execution status, and rollback availability, or specify an ID for one mitigation.
  # Say what the fleet overview counts.
  - where: { verb: Get, subject: NeuroShieldSummary }
    set:
      command-description: Gets the aggregate fleet overview singleton for a NeuroShield resource. The summary includes protected resource counts, findings by severity, and mitigations by status.
  # Explain the create policy requirement rather than repeating the operation name.
  - where: { verb: New, subject: NeuroShield }
    set:
      command-description: Create a NeuroShield resource. Specify a location and an Auto or Manual response mode for the shield; use Update-AzNetworkSecurityNeuroShield to change selected settings later.
  # Clarify what is being registered, independently of the VM's lifecycle.
  - where: { verb: New, subject: NeuroShieldProtectedResource }
    set:
      command-description: Create a protected resource under a NeuroShield resource. Supply the resource ID of the target VM or scale set. This registration does not install the Neuron extension.
  # Distinguish a partial policy update from a full create or replace request.
  - where: { verb: Update, subject: NeuroShield }
    set:
      command-description: Update the tags or properties of a NeuroShield resource. The patch can change the description, response mode, severity threshold, or tags without replacing the shield.
  # Distinguish deletion of the shield from deletion of a single registration.
  - where: { verb: Remove, subject: NeuroShield }
    set:
      command-description: Deletes a NeuroShield resource. To remove an individual protected-resource registration instead, use Remove-AzNetworkSecurityNeuroShieldProtectedResource.
  # Explain what the registration deletion acts on and the asynchronous option.
  - where: { verb: Remove, subject: NeuroShieldProtectedResource }
    set:
      command-description: Deletes a protected resource under a NeuroShield resource. The command removes the registration, not the target VM or scale set. Use -NoWait to return before the operation completes.
```
