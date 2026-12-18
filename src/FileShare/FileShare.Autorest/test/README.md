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

## Re-recording after an interrupted run

Record one test file at a time in a freshly authenticated PowerShell session. Long recording runs can outlast interactive authentication and require another sign-in. Load `utils.ps1` and explicitly select this module's `generated/runtime/HttpPipelineMocking.ps1` before invoking Pester.

`Update-AzFileShare.Tests.ps1` provisions its parent share in `BeforeAll`; it must not rely on the share surviving another file's cleanup. Re-record the complete update test file after changing this setup so the fixture creation is captured as well as the updates.

Before recording, verify that `SubscriptionId` and `Tenant` in `env.json` match `Get-AzContext`. Identity-based tests construct resource IDs from that file, while expanded commands can default to the active context. A mismatch sends different parameter sets to different subscriptions and can cause `InvalidAuthenticationTokenTenant` errors. Live mode reads `localEnv.json` instead.

After changing custom cmdlets, close PowerShell sessions that loaded the module, rebuild, and import the newly built module into a fresh session. Verify that `(Get-Command Update-AzFileShare).Parameters` includes `JsonString` and `JsonFilePath` before running the JSON tests. Updating the source tests alone does not update a loaded assembly or its exported functions.

If saving a recording fails with "a user-mapped section open", identify and release the file mapping before recording again. Close editors displaying the recording and ensure another test runner is not using it; these are possible causes, not a diagnosis of the owning process. The Azure operation may already have succeeded before saving failed, so inspect existing test resources before retrying.

A failed recording can be valid JSON but lack polling or final responses. Playback then reports `Missing Request`; it cannot recover those responses. Back up the affected recording and re-record the complete test file (including its setup and cleanup) once authentication and file access are working. Record mode replaces that file's previous recording. Do not copy responses from another scenario or hide missing-request failures.