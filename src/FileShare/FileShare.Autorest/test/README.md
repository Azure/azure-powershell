# Test
This directory contains the [Pester](https://www.powershellgallery.com/packages/Pester) tests to run for the module. We use Pester as it is the unofficial standard for PowerShell unit testing. Test stubs for custom cmdlets (created in `..\custom`) will be generated into this folder when `build-module.ps1` is ran. These test stubs will fail automatically, to indicate that tests should be written for custom cmdlets.

## Info
- Modifiable: yes
- Generated: partial
- Committed: yes
- Packaged: no

## Details
We allow three testing modes: *live*, *record*, and *playback*. These can be selected using the `-Live`, `-Record`, and `-Playback` switches respectively on the `test-module.ps1` script. This script will run through any `.Tests.ps1` scripts in the `test` folder. If you choose the *record* mode, it will create a `.Recording.json` file of the REST calls between the client and server. Then, when you choose *playback* mode, it will use the `.Recording.json` file to mock the communication between server and client. The *live* mode runs the same as the *record* mode; however, it doesn't create the `.Recording.json` file.

## Purpose
Custom cmdlets generally encompass additional functionality not described in the REST specification, or combines functionality generated from the REST spec. To validate this functionality continues to operate as intended, creating tests that can be ran and re-ran against custom cmdlets is part of the framework.

## Usage
To execute tests, run the `test-module.ps1`. To write tests, [this example](https://github.com/pester/Pester/blob/8b9cf4248315e44f1ac6673be149f7e0d7f10466/Examples/Planets/Get-Planet.Tests.ps1#L1) from the Pester repository is very useful for getting started.

Playback setup sets `AzPSAutorestTestPlaybackMode` so the generated subscription helper reads `env.json`. Do not set a wildcard `SubscriptionId` default in `PSDefaultParameterValues`: it excludes identity parameter sets and can make pipeline commands prompt for resource names. Pipeline updates obtain the resource group and name from the incoming resource identity, not from recording metadata.

`loadEnv.ps1` also loads the shared test utilities, so invoking Pester directly does not depend on
previously dot-sourcing `utils.ps1`. `Start-TestSleep` skips delays in playback.
It also resolves the FileShare HTTP recorder and rejects a recorder left over from another module,
such as ElasticSan. A previously set `$mockingPath` is retained only if it contains the FileShare recorder.

## Re-recording after an interrupted run

Record one test file at a time in a freshly authenticated PowerShell session. Long recording runs can outlast interactive authentication and require another sign-in. Load `utils.ps1` and explicitly select this module's `generated/runtime/HttpPipelineMocking.ps1` before invoking Pester.

`Update-AzFileShare.Tests.ps1` provisions its own 1-TiB SSD share, named `<fileShareName01>-update`,
in `BeforeAll` and deletes it in `AfterAll`. It must not rely on another test file's fixture.
Re-record the complete update test file after changing this setup so creation, updates and teardown
are captured. Do not run it concurrently with another recording of the same fixture.
The teardown retries saving a transient Windows user-mapped-section file lock without sending a
second DELETE. Close editors holding the recording if the lock persists.

Before recording, verify that `SubscriptionId` and `Tenant` in `env.json` match `Get-AzContext`. Identity-based tests construct resource IDs from that file, while expanded commands can default to the active context. A mismatch sends different parameter sets to different subscriptions and can cause `InvalidAuthenticationTokenTenant` errors. Live mode reads `localEnv.json` instead.

After changing custom cmdlets, close PowerShell sessions that loaded the module, rebuild, and import the newly built module into a fresh session. Verify that `(Get-Command Update-AzFileShare).Parameters` includes `JsonString` and `JsonFilePath` before running the JSON tests. Updating the source tests alone does not update a loaded assembly or its exported functions.

If saving a recording fails with "a user-mapped section open", identify and release the file mapping before recording again. Close editors displaying the recording and ensure another test runner is not using it; these are possible causes, not a diagnosis of the owning process. The Azure operation may already have succeeded before saving failed, so inspect existing test resources before retrying.

A failed recording can be valid JSON but lack polling or final responses. Playback then reports `Missing Request`; it cannot recover those responses. Back up the affected recording and re-record the complete test file (including its setup and cleanup) once authentication and file access are working. Record mode replaces that file's previous recording. Do not copy responses from another scenario or hide missing-request failures.

`FileShare-EdgeCases.Tests.ps1` requires deletion polling to complete, including the minimum SSD
storage scenario. To refresh its entire recording in a fresh authenticated session:

```powershell
$global:TestMode = 'record'
$TestName = $null
Invoke-Pester -Script (Join-Path $testRoot 'FileShare-EdgeCases.Tests.ps1') -PassThru
```

Then run the same command with `$global:TestMode = 'playback'`. Do not replace individual responses
from another scenario; the operation URL and recorder scenario must match.

## Service feature coverage

`FileShare-ServiceFeatures.Mock.Tests.ps1` exercises real cmdlets with an in-memory HTTP pipeline.
It requires no Azure login or recordings. It checks managed identity and encryption request bodies,
key rotation and preservation during updates, SSD/HDD and scale mode serialization, offer filters,
redundancy conversion requests and output, migration state, and snapshot creation output.

After importing the built module and Pester 4.10.1:

```powershell
Invoke-Pester -Script (Join-Path $testRoot 'FileShare-ServiceFeatures.Mock.Tests.ps1') -PassThru
```

`FileShare-ServiceFeatures.Tests.ps1` uses the normal record/playback pipeline and saves responses in
`FileShare-ServiceFeatures.Recording.json`. Record mode requires an authenticated subscription with
the relevant service features. Playback requires neither authentication nor access to that subscription.
No separate configuration file is needed: record and playback both use the existing `env.json`.
Live mode uses `env.json` with overrides from `localEnv.json`; those local overrides are never read
during record or playback.
Subscription, resource group, location, protocol, media tier, and sizing come from that environment.
The explicit Scale-offer test is temporarily skipped because Scale mode is not deployed in canary
(`eastus2euap`) yet. Re-enable it and re-record after deployment.
The suite also converts a new Local-redundancy fixture to Zone.
The NFS conversion scenario also creates a dedicated VNet, a subnet without service endpoints, and a
private endpoint. It waits for successful provisioning and an Approved connection before conversion.
Public access is disabled and the share has no allowed service-endpoint subnets. No private DNS zone
is needed because the test exercises management operations, not NFS mounts. The recording account
needs permission to create/delete networking and establish an approved private endpoint connection.
All networking requests use the same recording pipeline as FileShare requests; playback requires
neither Az.Network nor network access. Cleanup deletes the endpoint before its VNet and the share.

Encryption and HDD are optional because they require additional service prerequisites. To enable them,
add a `fileShareServiceFeatures` section to `env.json` before recording, preserving its other fields:

```json
{
  "fileShareServiceFeatures": {
    "TimeoutSeconds": 1800,
    "Encryption": {
      "UserAssignedIdentityResourceId": "<existing-test-identity-resource-id>",
      "KeyUrl": "https://<test-vault>.vault.azure.net/keys/<test-key>/<first-version>",
      "RotatedKeyUrl": "https://<test-vault>.vault.azure.net/keys/<test-key>/<second-version>"
    }
  }
}
```

The encryption identity must already have the required key permissions; configure both key versions
before running. This scenario checks explicit versioned key rotation, not automatic rotation of an
unversioned key. It also enables infrastructure encryption at creation. Tests do not create or alter
the external identity, vault, keys, or their permissions.

Add `"Hdd": {"CreateParameters": {"ScaleMode": "Scale"}}` inside `fileShareServiceFeatures` only when HDD
is enabled for the subscription and region. Encryption and Hdd can each override `CreateParameters`
for their fixture, including capacity, IOPS, throughput, and scale mode. Existing SSD sizing is not a
recommendation for HDD or a guarantee of availability. Missing encryption/HDD settings produce explicit
warnings and skipped scenarios; enabled scenarios fail on unsupported service features.

Record the entire test file in a fresh authenticated session with the built Accounts/FileShare modules
and Pester 4.10.1 imported:

```powershell
$global:TestMode = 'record'
$TestName = $null
Invoke-Pester -Script (Join-Path $testRoot 'FileShare-ServiceFeatures.Tests.ps1') -PassThru
```

Then verify playback without signing in:

```powershell
$global:TestMode = 'playback'
Invoke-Pester -Script (Join-Path $testRoot 'FileShare-ServiceFeatures.Tests.ps1') -PassThru
```

Commit the successful recording and its matching `env.json` settings together so CI runs the same
scenarios. Do not copy fabricated responses into the recording, commit credentials, or change configured
identity/key URLs without re-recording. Adding an optional scenario requires re-recording the whole file.
A missing recording never falls back to Azure. The conversion test is explicitly skipped in playback
when no service recording exists; record mode still runs it. Once a successful recording is present,
playback runs the scenario automatically.

Record/live mode creates billable shares and networking resources and cleans up fixtures in `finally`.
Fixture names are deterministic for playback: the `fileShareName01` prefix followed by `-features-cmk`,
`-features-convert`, or `-features-hdd`. Reserve these names for this suite and do not run two recordings
concurrently against the same environment. Polling sleeps are suppressed in playback; the same bounded
poll attempts consume recorded responses. Review the printed fixture names if creation or cleanup
fails. The conversion fixture's VNet and private endpoint use the same name plus `-vnet` and `-pe`;
these names must also be reserved for this suite. A conversion can outlast the poll budget and prevent
deletion until it completes. Re-record the whole file after adding or changing private-endpoint setup.
Failed network deletion stops dependent cleanup rather than attempting to delete a still-connected
share. If conversion and cleanup both fail, the conversion error is preserved and the cleanup error
is reported as a warning. A recording containing an incomplete conversion or failed cleanup will
continue to fail playback; it needs a successful service recording, not edited responses.