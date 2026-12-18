<!-- region Generated -->
# Az.HorizonDB
This directory contains the PowerShell module for the HorizonDb service.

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
For information on how to develop for `Az.HorizonDB`, see [how-to.md](how-to.md).
<!-- endregion -->

---
### Regenerating and building
Run these commands from this directory. AutoRest creates `build-module.ps1` on a fresh checkout. Do not use `New-DevTSPModule`: its pinned input generates conflicting Fabric protocol members.

```powershell
autorest
.\build-module.ps1 -DisableAfterBuildTasks
```

`-DisableAfterBuildTasks` builds the submodule without running repository adaptation tasks that update the parent module and solution.

### AutoRest Configuration
Repository builds use the pinned Swagger specification below so Fabric destinations inherit the parent protocol definition.

> see https://aka.ms/autorest

```yaml
# Pin the API specifications for reproducible generation.
commit: 72b226daeb4cc47c55d8a50a7211c881fe98bf23

require:
  - $(this-folder)/../../readme.azure.noprofile.md
  - $(repo)/specification/horizondb/resource-manager/readme.md

try-require:
  - $(repo)/specification/horizondb/resource-manager/readme.powershell.md

input-file:
  - $(repo)/specification/horizondb/resource-manager/Microsoft.HorizonDb/HorizonDb/preview/2026-10-01-preview/openapi.json

module-version: 0.1.0

title: HorizonDB
service-name: HorizonDB
subject-prefix: $(service-name)

directive:
  # Inherit the protocol definition instead of generating an incompatible closed enum in the child.
  - from: swagger-document
    where: $.definitions.FabricDestinationDetails
    transform: |
      delete $.properties.protocol;
      $.required = $.required.filter(name => name !== 'protocol');

  # Write each proxy file once so file watchers cannot block subsequent append operations.
  - from: ExportProxyCmdlet.cs
    where: $
    transform: |
      const eol = $.includes('\r\n') ? '\r\n' : '\n';
      const header = 'HashSet<string> LicenseSet = new HashSet<string>();';
      const writes = /File.WriteAllText\(variantGroup.FilePath, license.ToString\(\)\);\s*File.AppendAllText\(variantGroup.FilePath, sb.ToString\(\)\);/;
      const appends = /if \(!LicenseSet.Contains\(Path.Combine\(variantGroup.OutputFolder, "ProxyCmdletDefinitions.ps1"\)\)\)\s*\{[\s\S]*?\}\s*File.AppendAllText\(Path.Combine\(variantGroup.OutputFolder, "ProxyCmdletDefinitions.ps1"\), sb.ToString\(\)\);/;
      const docs = '                if (!ExcludeDocs)';
      if (!$.includes(header) || !writes.test($) || !appends.test($) || !$.includes(docs)) {
        throw new Error('ExportProxyCmdlet has changed; review the single-write proxy export correction.');
      }
      $ = $.replace(header, 'var proxyDefinitions = new Dictionary<string, StringBuilder>();');
      $ = $.replace(writes, 'File.WriteAllText(variantGroup.FilePath, license.ToString() + sb.ToString());');
      $ = $.replace(appends, [
        'var definitionsPath = Path.Combine(variantGroup.OutputFolder, "ProxyCmdletDefinitions.ps1");',
        '                    if (!proxyDefinitions.TryGetValue(definitionsPath, out var definitions))',
        '                    {',
        '                        definitions = new StringBuilder(license.ToString());',
        '                        proxyDefinitions.Add(definitionsPath, definitions);',
        '                    }',
        '                    definitions.Append(sb);'
      ].join(eol));
      $ = $.replace(docs, [
        '                foreach (var definitions in proxyDefinitions)',
        '                {',
        '                    File.AppendAllText(definitions.Key, definitions.Value.ToString());',
        '                }',
        '',
        docs
      ].join(eol));

  # Avoid credential-scanner false positives in generated password-authentication parameter help.
  - where:
      subject: PasswordAuthentication
      parameter-name: State
    set:
      parameter-description: Specifies whether PostgreSQL credential-based authentication is enabled or disabled.

  # Keep expanded and JSON input variants instead of model-based create/update variants.
  - where:
      variant: ^(Create|Update)(?!.*?(Expanded|JsonFilePath|JsonString))
    remove: true

  # Exclude create-via-identity variants from the initial cmdlet surface.
  - where:
      variant: ^CreateViaIdentity$|^CreateViaIdentityExpanded$
    remove: true

  # Use Update cmdlets rather than exposing replacement-style Set cmdlets.
  - where:
      verb: Set
    remove: true
```
