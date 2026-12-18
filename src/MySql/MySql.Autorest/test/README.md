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

## Private outbound scenarios

`AzMySqlFlexibleServerPrivateOutbound.Tests.ps1` records creation with an outbound
subnet and attachment of an outbound subnet to an existing server. It uses an
existing resource group, VNet, and subnet, and deletes only the servers it creates.
Provisioning incurs Azure charges. Use an approved test subscription and ensure
the subnet supports both test servers. The subnet must already be delegated to
`Microsoft.DBforMySQL/flexibleServers`; the test does not modify its configuration.
The scenarios use `Standard_D8ads_v5`, which supports four network interfaces.
Private outbound connectivity requires a SKU supporting at least three; smaller
SKUs such as `Standard_D2ads_v5` are rejected by the service.

Before provisioning or updating either server, have the service owner enable
`EnablePrivateOutboundConnectivity` for two chosen server names in the test
subscription and resource group, using the CAS endpoint for the test region.
Server-scoped switch entries can be created before the servers exist. Supply the
same names with `CreateServerName` and `UpdateServerName` below; the test rejects
existing servers to avoid modifying or deleting unrelated resources. The
confirmation switch acknowledges this prerequisite; it does not enable the
service feature.

Run the focused suite directly with Pester 4.10.1 to avoid the shared module
fixture, which provisions unrelated resources. Set `TestMode` explicitly to
`live`, `record`, or `playback`; unset or unsupported modes fail before the
recorder initializes. From the repository root, build:

```powershell
dotnet build .\generated\MySql\MySql.Autorest\Az.MySql.csproj --configuration Debug
```

While source changes are awaiting the separate codegen PR, follow
[Regenerating custom command proxies](../README.md#regenerating-custom-command-proxies)
to update only the built artifact proxies before testing. Repeat that step after
each build; do not commit generated proxies or reference help with source changes.

In a fresh PowerShell 7 process, authenticate, select the test subscription, and
run the following from the repository root:

```powershell
Import-Module Pester -RequiredVersion 4.10.1
Import-Module .\artifacts\Debug\Az.MySql\MySql.Autorest\Az.MySql.psd1
$testPath = Join-Path $PWD 'artifacts\Debug\Az.MySql\MySql.Autorest\test'
$TestMode = 'record'
Invoke-Pester -Script @{
    Path = Join-Path $testPath 'AzMySqlFlexibleServerPrivateOutbound.Tests.ps1'
    Parameters = @{
        PrivateOutboundSubnetResourceId = '<existing delegated subnet resource ID>'
        CreateServerName = '<unique-create-server-name>'
        UpdateServerName = '<unique-update-server-name>'
        EnablePrivateOutboundConnectivityConfirmed = $true
    }
} -EnableExit
```

The recording and `PrivateOutbound.env.json` are written under the built test
directory. Request-body administrator passwords are redacted after each scenario;
authorization headers are filtered by the recorder. Review both files for
sensitive data before copying them back into this source test directory. Anonymize
identity headers and signed polling query values consistently in recording keys,
request URLs, and response headers. Do not rebuild before copying them, because
the build copies source tests into artifacts.

Rebuild with the copied files, then use a fresh PowerShell process to verify
playback without an Azure login. Playback stubs the `Az.Resources` import,
resource-group lookup, and default-database creation, which the custom create
wrapper calls outside the server's recording pipeline. No installed `Az.Resources`
module is needed for playback. These calls still run against Azure during recording;
the server create/update responses and operation polling are replayed:

```powershell
Import-Module Pester -RequiredVersion 4.10.1
Import-Module .\artifacts\Debug\Az.MySql\MySql.Autorest\Az.MySql.psd1
$TestMode = 'playback'
$env:AzPSAutorestTestPlaybackMode = 'true'
Invoke-Pester -Script .\artifacts\Debug\Az.MySql\MySql.Autorest\test\AzMySqlFlexibleServerPrivateOutbound.Tests.ps1 -EnableExit
```

The generated recorder captures requests before the custom `HttpPipelineAppend`
step applies the preview API version and outbound field. Recorded server responses
contain the persisted subnet ID; `PrivateOutbound.Tests.ps1` separately verifies
the transformed requests.

The contract test compiles its C# transport inline at test time. Keep test-only C#
out of standalone `.cs` files here: the full AutoRest source build includes them
in the production assembly, and namespace-less test types break format generation.

If provisioning fails before returning a server, inspect the reported test server
name in Azure and remove any partially created test resource after approval. Do
not delete the existing resource group, VNet, or subnet.