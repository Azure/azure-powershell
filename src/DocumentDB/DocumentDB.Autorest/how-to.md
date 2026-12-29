# How-To
This document describes how to develop for `Az.DocumentDB`.

## Building `Az.DocumentDB`
To build, run the `build-module.ps1` at the root of the module directory. This will generate the proxy script cmdlets that are the cmdlets being exported by this module. After the build completes, the proxy script cmdlets will be output to the `exports` folder. To read more about the proxy script cmdlets, look at the [README.md](exports/README.md) in the `exports` folder.

### October Preview regeneration requirements

The migration targets the unchanged published MongoCluster TypeSpec, explicitly selecting
`2026-10-15-preview` instead of the September `2026-09-01` Stable service API. Preview
describes the service API, not the module package release channel. This migration does
not change the module package version.

Keep the specification pinned to a reviewed immutable commit. The repository's generation
dispatcher selects TypeSpec when `tsp-location.yaml` exists. Keep that file, `tspconfig.yaml`,
and the generation settings in [README.md](README.md) consistent with the selected API.
This intentional return to TypeSpec supersedes the earlier instruction not to restore
those files; do not blindly restore historical configuration or fall back to Swagger.
Update `generate_Id` in `generate-info.json` when inputs or directives change so the build
does not reuse an older generated archive.

Keep compiler 1.18.0 and TypeSpec Client Generator Core 0.74.0 unchanged for this migration.
Record the actual emitter version and provenance before generation. A local PR-suffixed
candidate, an upstream publish check, or a source package version does not establish an
officially published package or a reproducible hosted CI toolchain. Treat missing permitted
dependencies as a blocker; do not install or patch packages to bypass an access restriction.

Record the exact generation invocation and input/output identities for each candidate.
For offline validation, use the permitted installed toolchain with network access blocked
and a new private output directory. The standard `New-DevTSPModule` wrapper installs
packages; a successful direct compiler invocation does not validate that acquisition
path. Missing dependencies remain a blocker, not a reason to run an online restore.
Do not patch specifications, the compiler, dependencies, the generator, or generated C#
files to make the candidate compile. Keep module customizations in the generation
configuration and existing custom cmdlets.

After generation, verify the exported parameter names and models, then build and validate
that artifact rather than an older build. Compare the public command and parameter
contract, generate help, and run request and model regressions in fresh Windows PowerShell
5.1 and PowerShell 7 processes. Both runtimes must import the public wrapper module;
binary-only checks do not validate wrapper behavior.

Validate the optional string parameter `ServiceManagedFailoverMode`, known completion
values `Enabled` and `Disabled`, no declared default, and preservation through unrelated
GET-to-PUT updates, including future strings. The returned cluster uses the same property
name. Confirm these generated-source contracts against the built public module; completion
values are not a closed validation set. Preserve the user and promotion wrappers, hidden
operations, and JSON create variants; this migration does not add a public JSON update set.

Record the specification commit, tool versions, generation and build commands, artifact
hashes, runtime versions, and test results. Distinguish a fresh build from a fresh dependency
restore and a local result from hosted CI. Earlier September results do not validate the
October candidate.

Keep strict recording playback separate from synthetic request tests. Do not rewrite
historical recordings to claim October coverage. Report incompatible or unavailable
fixtures separately. Live recording requires an explicitly authorized test subscription
and resource scope; without that scope, recording remains blocked. See
[test/README.md](test/README.md) for the test boundaries.

### Repository-adapted project build

The verified local October build used `dotnet restore`, then
`dotnet build --no-restore --configuration Debug`, first for
`generated\DocumentDB\DocumentDB.Autorest\Az.DocumentDB.csproj` and then for
`src\DocumentDB\DocumentDB\DocumentDB.csproj`. With SDK 11.0.101, the resolved graph
contained 90 packages, including all 16 exact internal `1.3.115-preview` dependencies.
This project restore is separate from the TypeSpec toolchain acquisition described above.

For isolated staging, include current generated/configuration files that are not yet tracked,
not only tracked files; omitting existing generated files caused `CS0234`. Pass the original,
unchanged repository `NuGet.Config` to `dotnet restore --configfile`: relocating that file
alone changed its relative `tools\LocalFeed` resolution and caused `NU1301`. Use only its
configured sources and a private `--packages` directory, with private SDK home, HTTP cache,
and scratch paths and process-local first-run settings.

The verified restore excluded a rejected SDK fallback per invocation using
`-p:DisableImplicitNuGetFallbackFolder=true`, `-p:DisableImplicitLibraryPacksFolder=true`,
`-p:RestoreFallbackFolders=`, `-p:RestoreAdditionalProjectFallbackFolders=`, and
`-p:RestoreAdditionalProjectSources=`. It did not modify `NuGet.Config`, shared caches,
package versions, or integrity checks. Record the complete resolved graph and package
identities rather than treating an installed fallback as proof of a valid restore.

The actual projects and stock `CopyFiles`, `AddAccountsPsm1Dependency`, and
`RemoveUnwantedFiles.ps1` packaging steps ran; this was not a standalone diagnostic compile.
However, `CopyFiles` copies existing proxies and format XML rather than regenerating them.
The first compiled package retained stale metadata and failed request tests on both
supported runtimes. Direct project compilation is not end-to-end package readiness.

The repository's `Invoke-SubModuleGeneration` route in `tools\BuildScripts\BuildScripts.psm1`
runs the generated `build-module.ps1`: after compilation, run the stock `Export-ProxyCmdlet`,
`Export-FormatPs1xml`, and `Export-Psd1` sequence. `Update-GeneratedSubModule` places the
outputs under `generated\DocumentDB\DocumentDB.Autorest` for subsequent `CopyFiles` packaging.
For already-compiled inputs, the verified repair ran these same build-time cmdlets from the
fresh DLL using the current custom module/scripts and examples, without a C# rebuild.

Use empty exports/internal output directories: `Export-ProxyCmdlet` appends aggregate
`ProxyCmdletDefinitions.ps1` output and must not append to an older aggregate. Use
`Export-ProxyCmdlet -ExcludeDocs` to preserve authored documentation. Publish exact stock
proxy, format, and manifest outputs, never hand-edited generated metadata. Check the refreshed
public/internal parameters and formats, then obtain fresh package acceptance and rerun
both runtimes' request/model and surface checks. Preserve earlier failures as separate evidence.

This summary is not a complete reproduction script or evidence that top-level build
orchestration ran. Full regeneration, emitter publication provenance, manifest normalization,
public-module runtime tests, full native metadata analysis, hosted CI, and live recording
remain separate validation steps. Preserve their own artifact identities and results.

## Creating custom cmdlets
To add cmdlets that were not generated by the REST specification, use the `custom` folder. This folder allows you to add handwritten `.ps1` and `.cs` files. Currently, we support using `.ps1` scripts as new cmdlets or as additional low-level variants (via `ParameterSet`), and `.cs` files as low-level (variants) cmdlets that the exported script cmdlets call. We do not support exporting any `.cs` (dll) cmdlets directly. To read more about custom cmdlets, look at the [README.md](custom/README.md) in the `custom` folder.

## Generating documentation
To generate documentation, the process is now integrated into the `build-module.ps1` script. If you don't want to run this process as part of `build-module.ps1`, you can provide the `-NoDocs` switch. If you want to run documentation generation after the build process, you may still run the `generate-help.ps1` script. Overall, the process will look at the documentation comments in the generated and custom cmdlets and types, and create `.md` files into the `docs` folder. Additionally, this pulls in any examples from the `examples` folder and adds them to the generated help markdown documents. To read more about examples, look at the [README.md](examples/README.md) in the `examples` folder. To read more about documentation, look at the [README.md](docs/README.md) in the `docs` folder.

For the repository-adapted layout, the help workflow lives under `tools`: the generated
standalone helper scripts are not necessarily checked into this module directory. Reuse
actual exported Markdown from the approved build rather than inventing syntax or parameter
metadata. Preserve authored prose and examples when reconciling the generated `docs`
files with the public `DocumentDB\help` references.

Generate MAML with the installed help tooling in a separate package stage. Validate the
public module's metadata and `Get-Help -Full` on both supported runtimes. Check that the
authored descriptions are actually discovered: valid MAML XML alone does not establish
that a script wrapper uses it instead of its inline comments. Keep help-only staging
separate from the accepted build bytes and report which help source was selected. Local
standalone diagnostic help does not certify the repository-adapted build or hosted CI.

Compare the pre-migration wrapper and packaging convention before classifying help
selection as a regression. Generated inline parameter help can be present even when
long-form authored MAML is not selected. The Markdown `external help file` field names
the XML output; it does not add an `.EXTERNALHELP` directive to generated functions.
Changes to that linkage belong to generation or packaging, not reference prose.

## Testing `Az.DocumentDB`
To test the cmdlets, we use [Pester](https://github.com/pester/Pester). Tests scripts (`.ps1`) should be added to the `test` folder. To execute the Pester tests, run the `test-module.ps1` script. This will run all tests in `playback` mode within the `test` folder. To read more about testing cmdlets, look at the [README.md](examples/README.md) in the `examples` folder.

## Packing `Az.DocumentDB`
To pack `Az.DocumentDB` for distribution, run the `pack-module.ps1` script. This will take the contents of multiple directories and certain root-folder files to create a `.nupkg`. The structure of the `.nupkg` is created so it can be loaded part of a [PSRepository](https://learn.microsoft.com/powershell/module/powershellget/register-psrepository). Additionally, this package is in a format for distribution to the [PSGallery](https://www.powershellgallery.com/). For signing an Azure module, please contact the [Azure PowerShell](https://github.com/Azure/azure-powershell) team.

## Module Script Details
There are multiple scripts created for performing different actions for developing `Az.DocumentDB`.
- `build-module.ps1`
  - Builds the module DLL (`./bin/Az.DocumentDB.private.dll`), creates the exported cmdlets and documentation, generates custom cmdlet test stubs and exported cmdlet example stubs, and updates `./Az.DocumentDB.psd1` with Azure profile information.
  - **Parameters**: [`Switch` parameters]
    - `-Run`: After building, creates an isolated PowerShell session and loads `Az.DocumentDB`.
    - `-Test`: After building, runs the `Pester` tests defined in the `test` folder.
    - `-Docs`: After building, generates the Markdown documents for the modules into the `docs` folder.
    - `-Pack`: After building, packages the module into a `.nupkg`.
    - `-Code`: After building, opens a VSCode window with the module's directory and runs (see `-Run`) the module.
    - `-Release`: Builds the module in `Release` configuration (as opposed to `Debug` configuration).
    - `-NoDocs`: Supresses writing the documentation markdown files as part of the cmdlet exporting process.
    - `-Debugger`: Used when attaching the debugger in Visual Studio to the PowerShell session, and running the build process without recompiling the DLL. This suppresses running the script as an isolated process.
- `run-module.ps1`
  - Creates an isolated PowerShell session and loads `Az.DocumentDB` into the session.
  - Same as `-Run` in `build-module.ps1`.
  - **Parameters**: [`Switch` parameters]
    - `-Code`: Opens a VSCode window with the module's directory.
      - Same as `-Code` in `build-module.ps1`.
- `generate-help.ps1`
  - Generates the Markdown documents for the modules into the `docs` folder.
  - Same as `-Docs` in `build-module.ps1`.
- `test-module.ps1`
  - Runs the `Pester` tests defined in the `test` folder.
  - Same as `-Test` in `build-module.ps1`.
- `pack-module.ps1`
  - Packages the module into a `.nupkg` for distribution.
  - Same as `-Pack` in `build-module.ps1`.
- `generate-help.ps1`
  - Generates the Markdown documents for the modules into the `docs` folder.
  - Same as `-Docs` in `build-module.ps1`.
  - This process is now integrated into `build-module.ps1` automatically. To disable, use `-NoDocs` when running `build-module.ps1`.
- `export-surface.ps1`
  - Generates Markdown documents for both the cmdlet surface and the model (class) surface of the module.
  - These files are placed into the `resources` folder.
  - Used for investigating the surface of your module. These are *not* documentation for distribution.
- `check-dependencies.ps1`
  - Used in `run-module.ps1` and `test-module.ps1` to verify dependent modules are available to run those tasks.
  - It will download local (within the module's directory structure) versions of those modules as needed.
  - This script *does not* need to be ran by-hand.