# Custom
This directory contains custom implementation for non-generated cmdlets for the `Az.Sovereign` module. Both scripts (`.ps1`) and C# files (`.cs`) can be implemented here. They will be used during the build process in `build-module.ps1`, and create cmdlets into the `..\exports` folder. The only generated file into this folder is the `Az.Sovereign.custom.psm1`. This file should not be modified.

## Info
- Modifiable: yes
- Generated: partial
- Committed: yes
- Packaged: yes

## Details
For `Az.Sovereign` to use custom cmdlets, it does this two different ways. We **highly recommend** creating script cmdlets, as they are easier to write and allow access to the other exported cmdlets. C# cmdlets *cannot access exported cmdlets*.

For C# cmdlets, they are compiled with the rest of the generated low-level cmdlets into the `./bin/Az.Sovereign.private.dll`. The names of the cmdlets (methods) and files must follow the `[cmdletName]_[variantName]` syntax used for generated cmdlets. The `variantName` is used as the `ParameterSetName`, so use something appropriate that doesn't clash with already created variant or parameter set names. You cannot use the `ParameterSetName` property in the `Parameter` attribute on C# cmdlets. Each cmdlet must be separated into variants using the same pattern as seen in the `generated/cmdlets` folder.

For script cmdlets, these are loaded via the `Az.Sovereign.custom.psm1`. Then, during the build process, this module is loaded and processed in the same manner as the C# cmdlets. The fundamental difference is the script cmdlets use the `ParameterSetName` attribute and C# cmdlets do not. To create a script cmdlet variant of a generated cmdlet, simply decorate all parameters in the script with the new `ParameterSetName` in the `Parameter` attribute. This will appropriately treat each parameter set as a separate variant when processed to be exported during the build.

## Purpose
This allows the modules to have cmdlets that were not defined in the REST specification. It also allows combining logic using generated cmdlets. This is a level of customization beyond what can be done using the [readme configuration options](https://github.com/Azure/autorest/blob/master/docs/powershell/options.md) that are currently available. These custom cmdlets are then referenced by the cmdlets created at build-time in the `..\exports` folder.

## Sovereign View onboarding

[`New-AzSovereignView`](New-AzSovereignView.ps1) is the maintained onboarding wrapper.
The low-level generated create operation is internal.
See the [wrapper examples](../examples/New-AzSovereignView.md).

The wrapper requires concrete initiative versions. Specify existing dedicated `PolicyAssignmentIds` (one
per selected scope and initiative), or use `-CreatePolicyAssignment` to create assignments for initiatives
without IDs. The wrapper validates supplied IDs against the requested scopes and initiative. It validates
initiative versions and assignment parameters for new assignments before confirmation. `-WhatIf` performs
no registration, assignment, or view writes. Live execution:

1. Registers `Microsoft.Sovereign` at explicitly selected management groups using the `2021-04-01` REST API,
   requiring its documented HTTP 200 response. There is no invented management-group registration-state poll.
2. Registers the deployment subscription and explicit evaluation subscriptions, polling each until `Registered`.
   Selected management groups do not cause descendant discovery or registration.
3. Creates one dedicated `DoNotEnforce` assignment per scope for initiatives without supplied IDs, and waits for each to be readable.
   The Encryption-in-Transit initiative receives its required system-assigned policy-assignment identity.
4. Calls the generated create operation with assignment IDs, without forwarding assignment parameters into the view.
   The backend owns role assignments for the view identity; this wrapper does not grant roles to either identity.

The concrete `PolicyVersion` is retained on the view and used to read the initiative version when planning new assignments.
Assignment `definitionVersion` follows the service's major-track convention: `1.1.0-preview` becomes
`1.*.*-preview`, and `2.3.4` becomes `2.*.*`. These references allow minor and patch updates; they are not
exact-version pins. The major version must be greater than zero.
Prerequisite REST writes suppress nested confirmation prompts only after the wrapper's confirmation succeeds.

Use the deployment subscription as the active context; the wrapper does not call `Set-AzContext`.
Prerequisites use `Invoke-AzRestMethod -Path` and the captured context, respecting its Resource Manager endpoint.
HTTP pipeline and proxy parameters apply to the generated create operation; prerequisite requests use
Az.Accounts networking. `-NoWait` applies only to the final view creation, not prerequisites. `-AsJob` is not
implemented for this orchestration.
Without `-NoWait` (including explicit `-NoWait:$false`), the wrapper waits for view creation and returns
the view resource rather than an asynchronous operation handle.

New assignment names are deterministic from the view, scope, and initiative IDs. If a planned name already exists,
the wrapper rejects the collision rather than overwriting or automatically adopting it. On failure it reports
successfully written and planned assignment IDs and rethrows.
It does not delete assignments or unregister providers. The service itself may delete referenced assignments
on terminal create failure or view deletion, even when callers supplied the assignment IDs. Inspect partial
state before retrying and explicitly supply only verified assignments dedicated to the view.

Service validation remains authoritative for supported regions, initiatives, feature availability, and
permissions. A successful view deployment does not guarantee that backend best-effort identity role assignment
has completed; check operational status separately. Registration, assignment writes, and creation require
appropriate permissions at all selected scopes. Test management-group behavior and cross-subscription
permissions live before release; mocked tests do not establish cloud readiness.

Run the isolated wrapper tests without Azure authentication:

```powershell
Invoke-Pester -Script ./src/Sovereign/Sovereign.Autorest/test/New-AzSovereignView.Tests.ps1
```

These tests run against the built private assembly and mock all Azure operations. They cover read-only
preview, registration ordering/timeouts, the serialized assignment matrix, assignment identity,
context/tenant checks, input errors, collision refusal, and partial failure. Live creation remains a
separate validation step.

## Remediation response compatibility

[`SovereignViewRemediateResult.cs`](SovereignViewRemediateResult.cs) extends the generated response model
to read `properties.remediationId` from a completed operation-status response. The documented direct
response with a top-level `remediationId` remains supported and takes precedence. Service error details
are still deserialized by the generated model; empty error fields are normal on successful responses.
This customization applies to all generated remediation trigger parameter sets without editing generated
code or changing the output type.

The trigger starts remediation template generation. It does not deploy the generated template. Pass the
returned `RemediationId` to `Invoke-AzSovereignResultSovereignViewOperationRemediation` to retrieve the
output, then deploy it separately if approved.

Run the isolated response and long-running-operation tests against the built module without Azure access:

```powershell
Invoke-Pester -Script ./src/Sovereign/Sovereign.Autorest/test/Invoke-AzSovereignRemediateSovereignViewOperation.Tests.ps1
```

## Usage
The easiest way currently to start developing custom cmdlets is to copy an existing cmdlet. For C# cmdlets, copy one from the `generated/cmdlets` folder. For script cmdlets, build the project using `build-module.ps1` and copy one of the scripts from the `..\exports` folder. After that, if you want to add new parameter sets, follow the guidelines in the `Details` section above. For implementing a new cmdlets, at minimum, please keep these parameters:
- Break
- DefaultProfile
- HttpPipelineAppend
- HttpPipelinePrepend
- Proxy
- ProxyCredential
- ProxyUseDefaultCredentials

These provide functionality to our HTTP pipeline and other useful features. In script, you can forward these parameters using `$PSBoundParameters` to the other cmdlets you're calling within `Az.Sovereign`. For C#, follow the usage seen in the `ProcessRecordAsync` method.

### Attributes
For processing the cmdlets, we've created some additional attributes:
- `Microsoft.Azure.PowerShell.Cmdlets.Sovereign.DescriptionAttribute`
  - Used in C# cmdlets to provide a high-level description of the cmdlet. This is propagated to reference documentation via [help comments](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_comment_based_help) in the exported scripts.
- `Microsoft.Azure.PowerShell.Cmdlets.Sovereign.DoNotExportAttribute`
  - Used in C# and script cmdlets to suppress creating an exported cmdlet at build-time. These cmdlets will *not be exposed* by `Az.Sovereign`.
- `Microsoft.Azure.PowerShell.Cmdlets.Sovereign.InternalExportAttribute`
  - Used in C# cmdlets to route exported cmdlets to the `..\internal`, which are *not exposed* by `Az.Sovereign`. For more information, see [README.md](..\internal/README.md) in the `..\internal` folder.
- `Microsoft.Azure.PowerShell.Cmdlets.Sovereign.ProfileAttribute`
  - Used in C# and script cmdlets to define which Azure profiles the cmdlet supports. This is only supported for Azure (`--azure`) modules.