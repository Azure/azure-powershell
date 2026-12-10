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

DocumentDB user tests require a real Microsoft Entra principal object ID when running
in record or live mode. Set `DOCUMENTDB_TEST_USER_OBJECT_ID` before invoking
`test-module.ps1`; when it is not set, the test setup attempts to use the current
account's home object ID. Record cleanup replaces that ID with the playback placeholder
and removes administrator passwords from request bodies before recordings are committed.

## Offline request and output regression tests

`DocumentDB.StableApi.Request.Tests.ps1` and
`Switch-AzDocumentDBMongoCluster.Request.Tests.ps1` inspect the actual generated HTTP
request URI and serialized JSON body, not mocked cmdlet arguments or recording matches.
The API request suite also captures the real GET + PUT when a returned cluster is piped
into an update that adds or removes a user-assigned identity. It checks exact membership
and retained properties. A negative control rejects a PUT missing an identity even when
the synthetic response contains both identities; recorded responses alone cannot prove
the request was correct.
`Get-AzDocumentDBMongoClusterConnectionString.Request.Tests.ps1` verifies both returned
connection-string values through `ConnectionString1` under strict mode, using a synthetic
response and boolean assertions that do not expose credentials.

These suites require Pester 4.10.1 and a newly built candidate module. Run them separately
in fresh Windows PowerShell 5.1 and PowerShell 7 processes after importing those
dependencies; `$moduleRoot` below is the built candidate's `DocumentDB.Autorest` directory:

Use a runner that blocks transport before the public-module import. The isolated
validation example below passes `artifactDirectory` explicitly as an existing
task-private filesystem directory. Do not use the normal environment or recording loaders.

```powershell
Import-Module (Join-Path $moduleRoot 'Az.DocumentDB.psd1') -ErrorAction Stop
$testRoot = Join-Path $moduleRoot 'test'
Invoke-Pester -Script @(
    (Join-Path $testRoot 'DocumentDB.StableApi.Request.Tests.ps1')
    (Join-Path $testRoot 'Switch-AzDocumentDBMongoCluster.Request.Tests.ps1')
    (Join-Path $testRoot 'New-AzDocumentDBUser.Request.Tests.ps1')
    @{
        Path = Join-Path $testRoot 'New-AzDocumentDBMongoCluster.RawJson.Request.Tests.ps1'
        Parameters = @{ ArtifactDirectory = $artifactDirectory }
    }
    (Join-Path $testRoot 'DocumentDB.ArmEndpoint.Request.Tests.ps1')
    (Join-Path $testRoot 'Get-AzDocumentDBMongoClusterConnectionString.Request.Tests.ps1')
) -PassThru
```

For ordinary Pester discovery, the New failover and raw JSON suites' `ArtifactDirectory`
parameter is optional. Omission uses only the active filesystem `TestDrive` root inside
`BeforeAll`. An explicitly supplied root must already exist as a filesystem directory;
null, empty, and whitespace values are rejected. Each suite requires a loaded public
module, creates a unique child, and cleans only its own files and empty child, never
the supplied root. Private validation still passes an explicit root and enforces source,
build, module, and DLL provenance independently in the outer runner.

These suites do not load `loadEnv.ps1`, require Azure credentials, or depend on
`TestMode`. They fail if the module is not already loaded rather than automatically
importing it. Use a network-denying runner when the import itself must also be offline.
Their shared `DocumentDB.RequestTestHelpers.ps1` explicitly selects playback,
captures requests in a terminal pipeline step, and returns bounded synthetic responses
without calling the network. A temporary module-level guard rejects requests that miss
the capture step; the saved request and telemetry callbacks are restored after each suite.
Retain negative controls proving that a missing terminal capture cannot reach transport.

The API request suite uses `NoWait` to test create/update/reset serialization without
long-running-operation polling. This does not certify operation completion, polling, or
result objects. Normal integration tests remain necessary. For the October candidate,
assert the actual request API version is `2026-10-15-preview`; a suite filename containing
`StableApi` is not evidence that the candidate uses a Stable service API. Passing tests
against June or September artifacts do not validate the October candidate.

### Targeted regression selectors

The five-suite regression group has 61 expected cases. This is source inventory, not a
test result; it excludes the separate connection-string and failover suites.

- `DocumentDB.StableApi.Request.Tests.ps1`: 9 expected cases.
  Describe selector: `DocumentDB stable API request bodies`.
- `Switch-AzDocumentDBMongoCluster.Request.Tests.ps1`: 13 expected cases.
  Describe selector: `Switch-AzDocumentDBMongoCluster offline requests`.
- `New-AzDocumentDBUser.Request.Tests.ps1`: 10 expected cases.
  Describe selector: `New-AzDocumentDBUser offline requests`.
- `New-AzDocumentDBMongoCluster.RawJson.Request.Tests.ps1`: 10 expected cases.
  Describe selector: `New-AzDocumentDBMongoCluster raw JSON request contract`.
  Private validation passes `ArtifactDirectory` through Pester's Script Parameters;
  ordinary discovery can use the active filesystem `TestDrive` default.
- `DocumentDB.ArmEndpoint.Request.Tests.ps1`: 19 expected cases.
  Describe selector: `DocumentDB configured ARM endpoint request composition`.

The endpoint suite requires the real saved Accounts `ContextAdapter.OnNewRequest`
callback and its `PatchRequestUri` method. It checks request composition without
authentication, not hook ordering, context selection, token audiences, or live cloud
behavior. Do not replace the public-module import with a binary-only fallback.

Select the integrated suite files explicitly for targeted validation. All suites retain
their `*.Tests.ps1` filenames for normal discovery. A narrower selector does not establish
coverage for the complete group.

### Optional automatic failover coverage

Validate failover parameter bindings and generated model behavior against a freshly
generated and built October candidate. Confirm actual exported parameter and output-property
names before publishing command examples. Tests must exercise real cmdlets and serialization,
not mock the behavior being tested.

After the fresh-build and offline-import gates pass, select the built New, Update, and
model suites explicitly. The following ordinary Pester invocation omits optional script
parameters. It requires the correctly staged built test folder and already-loaded public
module; it is an invocation recipe, not a record of successful execution:

```powershell
Invoke-Pester -Script @(
    (Join-Path $testRoot 'DocumentDB.ServiceManagedFailover.New.Request.Tests.ps1')
    (Join-Path $testRoot 'DocumentDB.ServiceManagedFailover.Update.Request.Tests.ps1')
    (Join-Path $testRoot 'DocumentDB.Failover.Model.Tests.ps1')
) -PassThru
```

Missing expected failover metadata must fail these tests rather than skip them or run
against a September artifact. Do not substitute syntax checks for actual no-Parameters
execution against the approved fresh October module.

The New suite's Describe selector is
`New-AzDocumentDBMongoCluster automatic failover draft requests`; it has 11 expected cases.
The Update suite's selector is `DocumentDB service-managed failover update requests`;
it also has 11 expected cases, including its fail-closed control. These are source
inventory counts, not executed results. Update does not require an `ArtifactDirectory`
parameter. New can omit it under normal discovery or accept an explicit existing root.

- Check `Enabled` and `Disabled` at `properties.serviceManagedFailover.mode` for create
  and update requests. The setting is optional and has no schema default.
- Check that omitted create input does not inject `Disabled` or an empty failover object.
  An unrelated update must preserve the mode returned by its initial GET through the typed
  model and PUT. Cover named and identity updates, `Enabled`, `Disabled`, an unknown future
  string, an absent object, and an absent nested mode.
- Check returned model values and serialization round trips. A value in a synthetic
  response does not prove that the outgoing request retained it.
- Check raw JSON create bodies without inventing a public JSON update parameter set.
  JSON contents do not select the request API version; the module configuration does.
- Do not infer a null-reset contract or closed enum from the two known mode values.
  Retain negative controls that detect dropped values or an injected default.
- Keep manual Planned and Forced promotion regression coverage. Automatic regional
  failover is distinct from manual promotion and high availability, and can lose writes
  that have not yet replicated. Offline tests do not simulate an outage or establish
  service rollout, replica eligibility, recovery time, or data-loss guarantees.

### Lifecycle failover coverage

Two existing integration cases now include failover assertions:

- `Update-AzDocumentDbMongoCluster.Tests.ps1` explicitly creates `Disabled`, checks Get
  and resource-group listing, and checks preservation through its existing Data API,
  network, and authentication updates.
- `New-AzDocumentDBReplica.Tests.ps1` sets the primary to `Enabled`, then `Disabled`,
  while its existing cross-region replica is present. Each mode is checked through Get,
  listing, and a tag-only update before the original replica deletion.

These changes retain ten scenarios, eleven lifecycle cases, and the same resource set.
Create with `Enabled` remains offline-only; the ordinary CRUD create still omits the mode.
A fresh authorized run against `2026-10-15-preview` passed all eleven lifecycle tests on
PowerShell 7.6.11, using new disposable resources and the current standard-built module.
Sanitization was reproduced independently. Strict playback passed all eleven tests and
compared 455 requests and 31 JSON request bodies, with zero mismatches or test HTTP calls.
All twelve owned resource groups were verified deleted; the protected vault remains
soft-deleted for its seven-day retention period, without purge.

This validates the configuration operations and preservation checks above, not an actual
regional outage or automatic promotion. Future recording runs still require an approved
finite operation plan, pinned package/test inputs, and ownership-aware cleanup.

### Generated-model suite and normal discovery

`DocumentDB.Failover.Model.Tests.ps1` uses the Describe selector
`DocumentDB automatic failover generated models` and has 24 expected cases. Together,
the nine selected request/model suites have 108 expected cases per runtime: 84 request
cases and 24 model cases. These counts do not indicate that any tests have passed.

The model suite's `CandidateModulePath` and `ExpectedAssemblySha256` parameters are
optional for ordinary discovery. The default manifest is only `Az.DocumentDB.psd1`
immediately above the built test folder. The suite requires exactly one owning,
already-loaded public module with its root script and exports, and matching declared
and loaded private DLLs. It does not import a module or search global locations.
Source-folder invocation without the adjacent built manifest requires an explicit path.

When the assembly hash is omitted, the observed hash is used only to detect mutation,
not to approve build provenance. Every explicitly supplied path or hash is still
validated. The isolated validation runner must continue to supply independent approved
source, build, module, and DLL pins. Those approval records are outer-runner requirements,
not mandatory session-specific arguments on the contributor test scripts.

### Validation provenance and strict playback

Record the candidate source and assembly hashes, runtime versions, actual commands, test
counts, and failures or skips. Identify whether each result covers request construction,
model serialization, strict recording playback, or a separately authorized live run.
Successful September runs are historical evidence only, not October validation. Both
PowerShell runtimes must import the public wrapper module; a binary-only import is not
proof that the wrappers work.

Do not edit historical recordings' API versions, bodies, or expected responses, or weaken
request matching to manufacture October playback success. Replace repository fixtures
only with sanitized, independently verified captures from an authorized run.
If compatible recordings are unavailable or strict matching fails, report that gap rather
than treating synthetic response tests as recorded service coverage. Neither local tests
nor an upstream emitter publish check proves hosted CI or a fresh dependency restore.

Live recording requires explicit authorization for the test subscription, resources,
allowed operations, and cleanup. Without that authorization, do not authenticate or
provision, mutate, or delete resources. Complete offline checks and report live recording
as blocked; a prepared recording runner is not evidence that captures exist.

### Scoped recording preparation limits

The stock recorder's `PipelineMock.SaveMessage` persists raw messages before `cleanupEnv`
processes them; it exposes no pre-save sanitizer hook. Post-capture sanitization must not
be described as pre-save filtering.

Historical November validation used a private raw-quarantine-then-sanitize capture workflow
and an additional strict request-body matcher. Renewed authorization permits that quarantine
model for this migration, but execution still requires a reviewed finite resource/operation
plan, explicit scope, ownership-aware cleanup, and pinned current package/test identities.
It does not authorize unbounded stock setup or ambient resource selection.

Keep raw captures and logs in new task-owned private quarantine, never console output or
repository files. Require reproduced sanitization, deterministic identifier mapping, and
strict body-aware playback before repository adoption. Historical September-API results
remain separate from new October capture results.

These private harnesses and the synthetic preflight/sanitizer/playback prototypes are not
checked-in module commands. Synthetic controls and the sanitizer's reviewed subset do not
establish whole-lifecycle compatibility, real capture/playback success, or hosted CI
validation. Do not present private tooling as a ready repository `-Record` recipe.

Stock playback alone matches description, context, scenario, method, URI, and counter, not
request-body equivalence; the historical private matcher supplied that additional check.
Keep the separate request-construction regressions even when playback matches successfully.