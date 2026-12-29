# Az.Tools.Validator

`Test-AzScript` checks Azure PowerShell scripts for errors **without running them**. It parses each script with
the PowerShell parser and checks every Az command against cmdlet metadata built into the module: that the cmdlet
or alias exists, that its parameter names and abbreviations are valid, that the parameters fit a parameter set and
include the mandatory ones, and that literal values are allowed. It never runs any part of the script, never
imports an Az module and never signs in to Azure, so it's safe on untrusted scripts and works offline.

It's built for people and tools that write Azure PowerShell, such as code reviewers and AI assistants, to catch
the commonest mistakes (invented cmdlets and parameters, missing mandatory parameters, values a parameter doesn't
allow) before a script runs. Its JSON output mirrors that of the Azure CLI's `az validate` command.

## Install

The module requires PowerShell 7.4 or later; PowerShell 7.6 is the supported version. It doesn't need the Az
modules, and doesn't load them.

```powershell
Install-Module -Name Az.Tools.Validator
```

## Usage

```powershell
# Script text; each string is one input
Test-AzScript -Script "New-AzResourceGroup -Name 'rg1' -Location 'eastus'"

# Script files (wildcards allowed), or exact paths
Test-AzScript -Path ./scripts/*.ps1
Test-AzScript -LiteralPath ./deploy.ps1

# JSON, as a string or written to a file (UTF-8 without a byte order mark)
Test-AzScript -Path ./deploy.ps1 -AsJson
Test-AzScript -Path ./deploy.ps1 -OutFile ./result.json

# Check against the newest Az release in the metadata, or a given release, instead of the installed modules
Test-AzScript -Path ./deploy.ps1 -AzVersion Latest
Test-AzScript -Path ./deploy.ps1 -AzVersion 16.4.0
```

Each call returns **one result** for all its inputs, numbered by `index` in the order received. With `-OutFile`,
nothing is returned unless you add `-PassThru`. Under `pwsh -Command`, the exit code is 0 whatever the scripts
contain; it's non-zero only when the check itself fails (for example, an input file that can't be read).

Files can have any extension, or none, and can be UTF-8 (with or without a byte order mark), or UTF-16 or UTF-32
with one. Invalid UTF-8 is decoded with replacement characters and checked anyway, with an `InputNotUtf8` note
(`az validate` rejects such input instead). There's no size limit beyond memory.

## What is checked

- **Commands are found everywhere**: in functions, classes, loops, `if`, `switch`, `try`, `trap`, `$(...)`,
  `@(...)`, hashtable values, pipelines, and script blocks passed to other commands. Text in strings, comments and
  here-strings isn't code and isn't checked.
- **Cmdlet names and aliases**, case-insensitively, with or without a module qualifier (`Az.Compute\Get-AzVM`).
  Unknown `Verb-Az*` names (any name that starts with a verb and `-Az`, such as `Get-Az_VM`) get up to three
  suggestions, in this order: a name one typo away; the same noun with another verb, likely verbs first
  (`Update-AzVirtualNetwork`: `Set-AzVirtualNetwork`); the same verb with a noun that has words added, dropped or
  abbreviated (`Get-AzSqlDb`: `Get-AzSqlDatabase`); the nearest names by edit distance; then other verbs with such a
  noun. Functions and aliases that the script defines are ignored; `Set-Alias`
  and `New-Alias` are read as PowerShell reads them (a switch such as `-Force` never takes the next argument), and an
  alias whose name can't be read, or one given `-WhatIf`, makes no command ignored. One defined inside a function or
  class method exists only while it runs, so it's ignored inside functions (and their parameter defaults), classes and
  script blocks, which may run then, but a command at the top of the script is checked. It's ignored everywhere when it
  may reach the script's scope: a `global:` or `script:` prefix, a `-Scope` other than `Local`, `Private` or `0` (or
  none, in a script that uses `$PSDefaultParameterValues`), a definition in a script block, a function named anywhere
  but in a call (`. Helper`, `${function:Helper}`), or a script that dot-sources or runs code that can't be read
  (`. $path`, `& $command`, `Invoke-Expression`, `.ScriptBlock`, `$ExecutionContext`) or uses the `Function:` or
  `Alias:` drive. Functions from a dot-sourced script (`. ./helpers.ps1`, `. $path`) or from a module that isn't Az
  (`Import-Module`, `#Requires`, `using module` with a path or another name) aren't known, and neither are the names of
  a module imported with `-Prefix` (or with a prefix `$PSDefaultParameterValues` may supply), which renames its
  commands. So an unknown `Verb-Az*` name that may come from one is `unchecked` (`MayComeFromOtherModule`): anywhere
  in a script with such a module, and with a dot-source unless the name certainly runs first (in an earlier statement
  of a script without `begin`, `process` or `end` blocks, not in a function, script block, class or trap, and every
  dot-source a statement of the script itself). So is a name that looks retired (`Get-AzureRmVM`) when an `-Prefix`
  value starts its noun or can't be read. Known Az cmdlets are still checked. `& ./helpers.ps1` defines nothing that
  lasts.
- **Parameter names**, aliases and abbreviations, resolved as PowerShell resolves them: an exact name or alias
  first; then a unique prefix, preferring the cmdlet's own parameter to a common one (`-De` is `-DefaultProfile`,
  not `-Debug`); and dynamic parameters only when no other parameter matches. Common parameters, and `-WhatIf` and
  `-Confirm` on cmdlets that support them, are valid. After `--`, every argument is a value, even one that starts with
  a dash, and so is a name that matches no parameter right after one that needs a value (`-Name -vvv` gives `-vvv`).
  A cmdlet with a parameter that takes the remaining arguments (`ValueFromRemainingArguments`, such as
  `Enter-AzVM -SshArgument`) gets unknown names, the value after each, and values beyond its positional parameters
  there, as PowerShell binds them, when every parameter set still possible has that parameter and it isn't given by
  name; their plain values (strings, numbers, variables) are checked as its elements. When only some sets have it, or
  its positional parameters could take some of those values, the command is `unchecked` (`UnresolvedPositional`). A
  unique prefix still matches a parameter first (`-L` is `-LocalUser`).
- **Values and positions**: positional values, switches (`-Force`, `-Force:$false`), a parameter given twice, and a
  parameter without its value. A parameter just before a splat that isn't a known hashtable (an array, `@args`), or
  before hashtable splats followed by a value (which PowerShell gives to that parameter), may get its value from there,
  so it's `unchecked` (`UnresolvedSplat`).
- **Parameter sets and mandatory parameters**, as PowerShell chooses the set when the command runs. In a pipeline,
  parameters that the pipeline can supply aren't required. A positional value binds to the parameters at its
  position that its type converts to (a number binds an `[int]` parameter before a `[string]` one, and a variable's
  type isn't known), so when the parameters at a position have different types and that decides the set or the
  errors, the command is `unchecked` (`UnresolvedPositional`). A script that uses `$PSDefaultParameterValues`, or
  names it (`Set-Variable PSDefaultParameterValues`), may supply parameters that aren't written, so a missing
  mandatory parameter or an unclear parameter set is `unchecked` (`MayComeFromDefaultValues`) there.
- **Literal values** against `ValidateSet` (ignoring case, so a set that PowerShell compares case-sensitively, with
  `IgnoreCase = $false`, may accept a value with the wrong case), `ValidateRange` and `ValidateNotNullOrEmpty`, after
  the conversion PowerShell applies to the parameter's type (`'2,048'`, `' 2048 '` and `'2KB'` are all 2048 to an
  `[int]`, `$null` is 0, and a lone `$null` is a null array), and strings given to
  `SecureString` parameters. Only strings, numbers and booleans (also as arrays or nullable) are converted; values for
  parameters of other types (enums, Az model types), and numbers given to string parameters, aren't checked against
  these attributes. A value PowerShell can't convert to the parameter's type (`-KeySize nope` for an `[int]`) isn't
  reported.
- **Splatting** (`@params`) when `$params` is one literal hashtable assigned in the same scope before the call, plus
  keys added before the call (`$params.Key = ...`, `$params['Key'] = ...`, `$params.Add('Key', ...)`), and the
  hashtable isn't used any other way that could change it: assigned to another variable (also through `SyncRoot` or
  `foreach`), passed to a command, function or method, piped, assigned with other targets (`$params.A, $params.B = ...`),
  incremented (`$params.Key++`), or changed in any function that doesn't first assign the name itself (functions see
  their callers' variables). Nor may a command replace, clear or remove the variable after the assignment and before the
  call, while the call's own arguments are evaluated, later in a loop (a `switch` over several values, or a `process`
  block) that repeats the call, in a function, script block or `trap`, or at any time when the call is in a script
  block: `Set-Variable`, `New-Variable`, `Clear-Variable` or `Remove-Variable` with its name, a pattern that matches it,
  a name in a string whose text before its first variable the name starts with (`"para$x"`, not `"vm$i"`), a name that
  can't be read or one from the pipeline; `Set-Item`, `New-Item`, `Clear-Item` or `Remove-Item` with a path written on
  that drive (`variable:<name>`, `"variable:$name"`), or a relative path when a `Set-Location` or `Push-Location` in the
  script is written to that drive; or `${variable:<name>} = ...`. A command in a statement before the assignment's, in
  the same block of the splat's scope and outside any loop that also contains the call, doesn't count, since the
  assignment replaces whatever it did: `Remove-Variable * -ErrorAction SilentlyContinue` at the top of a script is fine.
  Reading its keys, properties and `Count`, testing it in a condition or comparison, and using it in a string are fine.
  A parameter given explicitly overrides the same key; the same parameter from two splats is an error. Keys added only
  in some cases (inside an `if` or a loop) are checked by name and value, as a command in a branch is, and a mandatory
  parameter is reported missing only when it's missing whichever of those keys are present. A key that already has a
  value and is changed only in some cases has neither value checked. When a splat's keys aren't known, errors that
  depend on which parameters its positional values go to aren't reported either.
- **Retired modules**: commands, `Install-Module`, `Import-Module` and `#Requires` for AzureRM, AzureAD, MSOnline and
  Azure Service Management. AzureRM commands get the Az name as a suggestion when there's one.
- **Parse errors**, with PowerShell's error ID: one result per line (the line's first error, with a `count` when it
  has several), for at most five lines per input. Commands elsewhere in the script are still checked, but a script
  with a parse error doesn't run at all.
- **Syntax that Windows PowerShell 5.1 doesn't have** (`&&`, `||`, `? :`, `??`, `??=`, `?.`, `?[]`, a trailing `&`
  and `clean` blocks), as information, for scripts that must also run there.
- **Deployment cmdlets** (`New-AzResourceGroupDeployment`, the deployment stack cmdlets and similar): parameters
  that the cmdlet doesn't declare come from the template, so they're listed as not checked rather than reported as
  errors. The template isn't read.

### Placeholders

Values that aren't known until the script runs are **placeholders**. They're valid (except that a string can't be a
`SecureString`) and are listed in each result's `placeholders`. Only these forms are repeated as written: a quoted
`'<value>'` or `"<value>"`, a bare `<value>`, and plain variable references such as `$rg`, `${rg}`, `$env:NAME`,
`$using:rg` and `$vm.Id` (only a variable and member names written without quotes, with nothing between them).
Anything else is reported in a fixed form, because it can contain literal values: `$(...)` for a subexpression, `"..."`
for an expandable string or a string with an embedded `<value>`, and `(...)` for any other expression, such as
`$vm.'Id'`.

A bare `<value>` outside quotes is a parse error in PowerShell, which reads `<` as redirection. The validator
checks the command as if it were quoted, and reports an `UnquotedPlaceholder` warning at its position.

### Which Az version is checked

The metadata covers the cmdlets of the four newest Az releases (listed in `versions.data`), plus current preview
modules, so machines that update Az a release or two late are still checked exactly. For an older module version,
which the metadata doesn't have, a command that would be invalid comes back `unchecked` (`MetadataVersionUnavailable`)
instead, never `invalid`. `-AzVersion` chooses what to check against:

- `Installed` (the default): the Az modules installed on this machine. Use it for a script you'll run here.
- `Latest`: the newest Az release in the metadata. Use it for a script that will run somewhere else, such as one
  written for someone else, when you don't know their Az version. The metadata is only as new as this module, so
  update the module to check against newer releases.
- An Az release, such as `17.0.0`: that release's module versions. Use it when you know which release the script
  will run with. Installed modules aren't looked at.

For each module a script uses, the validator checks against:

1. the version the script pins with `#Requires -Modules @{ ModuleName = ...; RequiredVersion = ... }` or
   `Import-Module` (`-RequiredVersion`, with any abbreviation PowerShell accepts, or `RequiredVersion` in a literal
   `-FullyQualifiedName` hashtable; also as `ipmo` or `Microsoft.PowerShell.Core\Import-Module`). A pin on the `Az`
   module pins all its modules, to the nearest release's versions when the metadata doesn't have that release. A pin
   wins whatever `-AzVersion` says. A `#Requires` pin holds for the whole script. An `Import-Module` pin holds from the
   import on when the import is a statement of the script itself (in a script without `begin`, `process` or `end`
   blocks); a command before it may run with either version (in a function called later, say), so it's checked against
   the version it would have without the import, as for a version that can't be read (below). An import in a function,
   script block, branch or named block, which may not run or may run in another order, and a module pinned to two
   versions are versions that can't be read;
2. with `Installed`, the highest version installed on `$env:PSModulePath`, read from folder names and manifests
   (never by importing a module or running `Get-Module`). With `Latest`, the installed version too when it's newer
   than any version in the metadata, so that cmdlets and parameters added since then aren't reported as errors;
3. with `Latest` or a release, that release's version of the module;
4. else the newest version in the metadata.

When the metadata doesn't have that exact version, the validator uses the nearest one (the highest below, else the
lowest above), and a command that would be invalid against it comes back `unchecked` with `MetadataVersionUnavailable`
instead. A release that the metadata doesn't have, given with `-AzVersion` or pinned on the `Az` module, is handled
the same way: the nearest release is used and every command that would be invalid (including an unknown `Verb-Az*`
name) is `unchecked`; for `-AzVersion`, an `AzVersionNotAvailable` note names the release used. So is a minimum
version on the `Az` module above the newest release in the metadata. So is an unknown `Verb-Az*` name when the script
pins a module to a version the metadata doesn't have, unless it's qualified with another module
(`Az.Storage\Get-AzNewThing` after a pin on `Az.Compute`). A version the script constrains in a way that can't be
read exactly (a variable, `MaximumVersion`, an `Import-Module` whose arguments can't be read, such as a splat, or
whose positional value may be a module specification, such as a variable) is handled the same way for that module,
including an unknown `Verb-Az*` name, qualified with that module or not; when the module's name can't be read either
(or it's piped in), for every module. So is a minimum version (`-MinimumVersion` or `-Version`, with any abbreviation
PowerShell accepts, or `ModuleVersion` in `#Requires -Modules` or a literal `-FullyQualifiedName` hashtable) above the
version the module would run with as above, anywhere in the script; a minimum at or below it changes nothing. A
minimum on the `Az` module within the releases in the metadata is a minimum on each of its modules: its version in the
lowest release at or above it. With `Installed`, an unknown `Verb-Az*` name that an installed Az module's manifest
exports is also `MetadataVersionUnavailable`, not an error; with `Latest`, only when that module is newer than the
metadata. The manifest is read as data: `@( )` lists statement by statement, with its `DefaultCommandPrefix` added to
the names, and a wildcard that selects the name (`'Get-AzCarbon*'`, but not one such as `'*'` that matches any name)
counts as
listing it. When an installed module newer than the metadata has export lists that can't be read exactly (a wildcard,
a missing `CmdletsToExport`, `FunctionsToExport` or `AliasesToExport` key, or a value that isn't a literal name), it
may export any name, so every unknown `Verb-Az*` name is handled the same way. A module the metadata doesn't have at
all counts only for the names it lists, and a module-qualified name (`Az.Compute\Get-AzNewThing`) only for its
module. A module outside the Az rollup (with `Latest` or a release, outside that release) is named in
`requiresModule`, unless, with `Installed`, it's installed.

The installed versions come from `$env:PSModulePath` as it is when the call starts. In a normal PowerShell session it
includes the user and shared module folders, so modules installed there count as installed, as they do for
PowerShell itself. The validator doesn't change `PSModulePath`.

## Result

`-AsJson` and `-OutFile` give one JSON document; without them the cmdlet returns the same document as an object
(`Microsoft.Azure.PowerShell.Tools.Validator.ValidationResult`, with PascalCase property names).

```json
{
  "schemaVersion": "1.0",
  "status": "invalid",
  "isValid": false,
  "summary": {"commands": 2, "valid": 1, "invalid": 1, "unchecked": 0},
  "results": [
    {
      "index": 0, "line": 2, "column": 1, "status": "valid",
      "commandName": "New-AzResourceGroup", "source": "Az.Resources",
      "parameters": ["-Name", "-Location"], "errors": [], "warnings": [],
      "placeholders": [{"parameter": "-Name", "placeholder": "$rg"}]
    },
    {
      "index": 0, "line": 3, "column": 1, "status": "invalid",
      "commandName": "New-AzVM", "source": "Az.Compute",
      "parameters": ["-ResourceGroupName", "-Name", "-Image"],
      "errors": [
        {"code": "NamedParameterNotFound", "message": "New-AzVM has no parameter -Sizee.",
         "parameters": ["-Sizee"], "suggestions": ["-Size"]}
      ],
      "warnings": [],
      "placeholders": [{"parameter": "-ResourceGroupName", "placeholder": "$rg"}]
    }
  ],
  "notes": [
    {"code": "IgnoredCommands", "message": "1 command that isn't an Az PowerShell command was ignored.",
     "count": 1, "index": 0}
  ],
  "versions": {
    "powerShell": "7.6.10", "validator": "0.1.0", "data": ["16.4.0", "16.5.0", "17.0.0", "17.1.0"],
    "target": "installed",
    "modules": {"Az.Compute": {"checked": "11.12.0"}, "Az.Resources": {"checked": "10.2.3"}}
  }
}
```

- `status` is `valid`, `invalid` or `unchecked` (could not be checked; see `reason`). For the whole document,
  `invalid` wins, then `unchecked`. The document is also `unchecked` when no input had an Az command to check, or
  when an input's only Az commands are in strings run as code (`AzNotChecked`). An input with no Az commands (a
  setup line or sample output among an answer's code blocks) gets a `NoAzCommands` note and doesn't otherwise
  change the status, as non-Az commands within an input don't.
  `isValid` is true only when `status` is `valid`.
- `summary` counts the results; parse errors and unchecked constructs are results too.
- Each result has the input `index` and the 1-based `line` and `column` in that input. `commandName` is the name
  as written (parse-error and workflow results have none), `source` the module, and `parameters` the parameters
  used, by their full names, in the order written (after resolving aliases, abbreviations, positional values and
  splat keys).
- Optional fields are omitted when empty: `commandName`, `source`, `requiresModule`, `parameters`, `reason`,
  `info`, `placeholders`, the top-level `notes`, and `release` in `versions`. `errors` and `warnings` are always
  present.
- A finding has a `code` and a `message`, and, as relevant: `errorId` (for `ParseError`), `parameters` and
  `suggestions` (name errors), `parameter` with `allowedValues` (at most 30, then `...`) or `minimum` and `maximum`
  (value errors), `line` and `column`, `construct` (`PowerShell7Syntax`), `count` (`IgnoredCommands`,
  `TypeNotChecked`, and `ParseError` when a line has several) and `index` (notes on an input).
- `versions.target` is what `-AzVersion` asked for: `installed`, `latest` or the release given. `versions.release`
  is the Az release checked against, for `latest` or a release.
- `versions.modules.<name>` gives the `installed` version (omitted when it isn't installed, and when a release is the
  target, because installed modules aren't looked at then) and the `checked` metadata version. When the inputs of one
  call pin different versions of a module, `checked` lists them all, comma-separated.
- Messages are built from names and metadata only. **They never repeat values from the script**, so secrets in a
  script don't appear in the result.
- The output is deterministic: the same inputs, installed modules and `-AzVersion` give byte-identical JSON. `<` and
  `>` aren't escaped.

### Codes

| What to do | Codes |
| --- | --- |
| Find the right command | `CommandNotFoundException` (up to three suggestions), `RetiredModule` |
| Fix a parameter | `NamedParameterNotFound`, `AmbiguousParameter`, `AmbiguousParameterSet`, `MissingArgument`, `ParameterAlreadyBound`, `PositionalParameterNotFound`, `MissingMandatoryParameter`, `ParameterArgumentValidationError`, `ParameterArgumentTransformationError`, `SwitchParameterValue` (also a warning, below); any other PowerShell parameter-binding error ID is passed through as the code |
| Fix the syntax | `ParseError` (with `errorId`); warnings `UnquotedPlaceholder`, `SwitchParameterValue` |
| Could not check (`unchecked`, in `reason`) | `ModuleNotCovered`, `MayComeFromOtherModule`, `UnresolvedSplat`, `UnresolvedPositional`, `MayComeFromDefaultValues`, `MetadataVersionUnavailable`, `AzureRmAliasEnabled`, `AzureADAliasEnabled`, `WorkflowNotChecked`, `ConfigurationNotChecked`, `UsingStatementNotChecked`, `InternalError` |
| For information (`info`) | `TemplateParametersNotChecked`, `RequiresModule` |
| Notes (`notes`) | On an input: `NoAzCommands`, `AzNotChecked`, `IgnoredCommands`, `PowerShell7Syntax`, `UsingStatementNotChecked`, `ConfigurationNotChecked`, `TypeNotChecked`, `InputNotUtf8`, `UnquotedPlaceholder`. On the call: `AzVersionNotAvailable` |

The parameter codes are PowerShell's own error IDs, so they match what you'd see if the script ran.

- `SwitchParameterValue`: a switch followed by a separate `$true` or `$false` (`-Force $false`). PowerShell reads
  the value as a positional argument: an error when nothing takes it, a warning when another parameter does.
  Write `-Force:$false`.
- `ParameterArgumentTransformationError`: a string, including a quoted placeholder, given to a `SecureString`
  parameter. Use `Read-Host -AsSecureString` or `ConvertTo-SecureString`.
- `ModuleNotCovered`: Microsoft Graph PowerShell and `Az.Tools.*` commands, which the metadata doesn't cover.
- `MayComeFromOtherModule`: an unknown `Verb-Az*` name in a script that installs, imports, requires or uses (`using
  module`) a non-Az module, or one whose name can't be read (a variable, a path built in a string), or imports a module
  with `-Prefix` (or may, through `$PSDefaultParameterValues`), or after a script is dot-sourced (`. ./helpers.ps1`):
  the module or script may provide it.
- `UnresolvedPositional`: a positional value could bind to parameters of different types in different parameter
  sets (which ones depends on its type when the script runs: a variable's isn't known, and a number binds an `[int]`
  before a `[string]`), and which ones decides the set or the errors. Also, for a cmdlet with a parameter that takes
  the remaining arguments: unknown names or extra values when only some of the parameter sets still possible have that
  parameter, or unknown names with values its positional parameters could take.
- `MayComeFromDefaultValues`: the script uses `$PSDefaultParameterValues`, which may supply a parameter reported
  missing or settle the parameter set.
- `AzureRmAliasEnabled`, `AzureADAliasEnabled`: AzureRM or AzureAD names after `Enable-AzureRmAlias` or
  `Enable-EntraAzureADAlias`, which map them to other cmdlets.
- `WorkflowNotChecked`: a `workflow`, which only Windows PowerShell 5.1 runs (for example, in Azure Automation).
- `InternalError`: the validator couldn't check the command or input safely. It's never reported as valid.
- `NoAzCommands`: no Az command was found in that input, so nothing in it was checked. The document is `unchecked`
  when no input had one.
  `AzNotChecked`: Az commands in strings run as code (`Invoke-Expression`, `[scriptblock]::Create`), which aren't
  checked. When those are an input's only Az commands, the document is `unchecked`.
- `IgnoredCommands`: how many non-Az commands (built-ins, other modules, `az`, external programs) were ignored.
- `UsingStatementNotChecked`, `ConfigurationNotChecked`: `using module`, `using assembly` and DSC (Desired State
  Configuration) `configuration` blocks aren't processed, because PowerShell loads modules and assemblies while
  parsing them. The statement's item (a name, path or `@{...}` module specification) is blanked with it. Commands
  inside a configuration are checked as ordinary commands. The same words in comments,
  strings, command arguments and hashtable keys are just words. When `configuration` appears in code without a
  plain name and a body (a name given as an expression, or in a type name), the whole input is `unchecked` with
  `ConfigurationNotChecked` as the reason; likewise with `UsingStatementNotChecked` for a `using` statement whose item
  isn't a name, path or hashtable.
- `TypeNotChecked`: a class or attribute uses a type the validator can't see without loading a module.
- `AzVersionNotAvailable`: the release given with `-AzVersion` isn't in the metadata. The note names the release
  used instead. It's about the whole call, so it has no `index`.

## Limitations

- **Static checks only.** Nothing that depends on Azure or on run time is checked: whether resources exist,
  permissions, values the script computes, or rules a cmdlet applies when it runs.
- **Enum values** aren't in the metadata, so they aren't checked. A positional string for an Az enum or model
  parameter may be reported as `PositionalParameterNotFound` where PowerShell would convert it.
- **Empty values for mandatory parameters**: PowerShell rejects `''`, `$null` or an empty array for a mandatory
  parameter unless it has `[AllowEmptyString()]`, `[AllowNull()]` or `[AllowEmptyCollection()]`. The metadata doesn't
  record those attributes, so being mandatory doesn't make an empty value reported: only the recorded
  `ValidateNotNullOrEmpty`, `ValidateSet` and `ValidateRange` checks apply, and otherwise the command can be `valid`
  (`New-AzManagementPartner -PartnerId ''`), as with a value PowerShell can't convert.
- **Preview modules** outside the Az rollup are covered by name and parameters, but haven't been compared with the
  real modules as thoroughly as the rollup's.
- **Suggestions** come from the metadata's names only, so a name that isn't close in wording to the real cmdlet
  (`Start-AzStorageBlobRestore` for `Restore-AzStorageBlobRange`) may get none that help.
- **Other modules**: Microsoft Graph PowerShell and other non-Az commands aren't checked. `az` commands in a
  PowerShell script are ignored; check them with the Azure CLI's `az validate`, which reads `.ps1` files as
  PowerShell.
- **Splats** that aren't one literal hashtable (assigned in a loop or conditionally, keys that aren't constants, arrays,
  `@PSBoundParameters`), or are used in a `trap` that doesn't assign them, are `UnresolvedSplat`, and so is a splat with
  keys added only in some cases when the result depends on which are present. Definite errors elsewhere in the command
  are still reported.
- **Splat changes later in a loop**: a key added to or removed from a splat after the call, in a loop that repeats the
  call, isn't seen for the next iteration.
- **Variables changed through item commands**: a splat replaced or removed with `Set-Item`, `New-Item`, `Clear-Item`
  or `Remove-Item` is seen only when the path is written as `variable:<name>`, not when it's held in a variable, piped
  or built at run time.
- **Type literals**: when a script names an assembly in a type literal (`[Type, AssemblyName]`), PowerShell's parser
  tries to load that assembly. The validator never lets Az or user assemblies load, but on Windows the parser can
  load a .NET Framework assembly that a type literal names from the global assembly cache (GAC), as PowerShell
  itself does when parsing.
- **Identical positional values**: when two identical values have no positional parameter to take them
  (`Get-AzResourceGroup a b x x`), PowerShell's static binder can't bind the command; it comes back `unchecked`
  (`InternalError`) unless another error is found.
- **Session-dependent parameters**: `Select-AzContext`, `Remove-AzContext` and `Rename-AzContext` have their
  context-name parameters (`-Name`, `-SourceName`) only once the user has saved Azure contexts. They're checked as
  for a signed-in user, and the name isn't checked against your contexts.
- **Piped imports**: a module given to `Import-Module` only through the pipeline (`'Contoso.Tools' | Import-Module`)
  isn't read, so a `Verb-Az*` name that a non-Az module imported that way exports is reported as not found.
- **Script-defined built-ins**: a script that defines its own `Import-Module` or `Set-Alias` function is read as if it
  called the built-in command.
- **Installed versions in several module folders**: with `Installed`, the newest version on any `PSModulePath` folder
  is checked, but PowerShell imports from the first folder that has the module, so an older version there differs.
- Azure Service Management command names come from that module's last manifest in this repository's history.

## How it stays safe

The validator only parses and binds; it never evaluates script text. The rules it's tested against:

| Rule | What it means |
| --- | --- |
| S1 | Never run the script or any part of it: only `Parser.ParseInput`, AST walking and `StaticParameterBinder` |
| S2 | Never import or load Az, or any module or user assembly, because of the script |
| S3 | Leave the caller's session unchanged (functions, aliases, variables, modules, location, `$Error`, default runspace, `PSModulePath`) |
| S4 | Read only its own files, the `-Path` inputs and module folders and manifests on `PSModulePath`, never files the script names |
| S5 | Never prompt or wait for input |
| S6 | No network access and no telemetry |
| S7 | Write nothing except `-OutFile` (through a temporary file in the same folder, then renamed) |
| S8 | Never repeat values from the script |
| S9 | Deterministic output |
| S10 | Bounded time and memory; script content never makes the cmdlet throw |

Three mechanisms make this hold, each with tests that fail on the unsafe variant:

- **G1, no parse-time side effects.** PowerShell's parser acts on `using module`, `using assembly` and
  `configuration` while parsing (it discovers and loads modules and assemblies). The validator first parses a copy
  with every such keyword masked, which can't have side effects, and lets that parse decide which ones are where
  PowerShell never reads a keyword: comments, string text, command arguments and hashtable keys. The others are
  blanked to spaces of the same length (with the configuration's name or the module or assembly), so positions
  don't change. Before parsing the result, it checks that every keyword left is still in such a place. This applies
  to every text it parses, including after a bare placeholder is quoted, and any parse that still contains one of
  these constructs makes the input `InternalError`.
- **G2, isolated binding.** Commands are bound with `StaticParameterBinder` against generated proxy functions
  (parameters, aliases and sets only, from the metadata) in an isolated runspace with module autoloading off, on a
  separate thread whose default runspace is that one. Each command is bound as a detached copy with its full
  canonical name, so the script's own functions can't shadow it; if the binder doesn't resolve the proxy, the
  command is `InternalError`, never `valid`.
- **G3, proxy integrity.** Every name that goes into a proxy (cmdlet, parameter, alias, parameter set, type) is
  checked against a strict pattern when the metadata loads, and quoted names escape every quote character
  PowerShell accepts. A test defines the proxy for every cmdlet in the shipped metadata and compares its
  parameters, aliases and sets with the metadata.

## For maintainers

### Layout

| Path | Contents |
| --- | --- |
| `Az.Tools.Validator/` | The module: `Test-AzScript`, the engine (`Parsing/`, `Analysis/`), metadata loading (`Data/`) and output (`Output/`) |
| `Az.Tools.Validator.Test/` | xUnit tests, including the safety tests, which also run `Test-AzScript` in child `pwsh` processes |
| `data/` | The metadata, generated: one file per module version, `names.json`, `releases.json` and `dynamic-parameters.json`; and `retired.json`, a fixed list. The build compresses and embeds it in the DLL |
| `scripts/` | `Update-ValidatorData.ps1`, which refreshes `data/` from the built Az modules |
| `help/` | platyPS help |

### Build and test

From this folder (`tools/Az.Tools.Validator`):

```powershell
dotnet msbuild build.proj /t:"Clean;Build;Test"   # build and run every test
dotnet msbuild build.proj /t:GenerateHelp         # MAML help from help/*.md (needs platyPS)
dotnet test Az.Tools.Validator.sln --filter "FullyQualifiedName~SafetyTests"   # one test class
```

From the repository root, `dotnet msbuild build.proj /t:AzToolsValidator` runs clean, build and test. The build
output goes to `artifacts/Tools/Az.Tools.Validator`. The child-process tests use `pwsh` from `PATH`; set
`AZV_PWSH` to test another PowerShell version.

### Refresh the metadata after an Az release

`scripts/Update-ValidatorData.ps1` reads the Az modules of a release and writes `data/`, except `retired.json`, which is
a fixed list from this repository's history. It imports each module in a PowerShell process of its own, only to read its
commands: no cmdlet runs, nothing signs in, and it needs no network access. The release is the one that
`tools/Az/Az.psd1` (Az's version and the rollup's module versions) and `tools/AzPreview/AzPreview.psd1` (every module,
preview modules included) describe.

Run it on Windows, as for the data already there. A few cmdlets have other parameters on Linux and macOS: for example,
`Get-AzStorageFileContent` and `Set-AzStorageFileContent` have `-PreserveSMBAttribute` only on Windows.

There are two ways to run it, from this folder.

**While a release is being prepared**, when the modules are built and those two files have the new versions:

```powershell
./scripts/Update-ValidatorData.ps1 -BumpVersion
```

It reads the build output in `artifacts/Release`. The manifests there can still have the versions from before the
release was prepared: the versions recorded are those in `AzPreview.psd1`.

**After a release**, from its tag and its packages:

1. Create a branch from `main`, and run `git fetch origin --tags`. Each Az release has a tag such as
   `v17.1.0-December2026` (`v<version>-<Month><Year>`, the month sometimes abbreviated), on the release branch rather
   than `main`. Always use the tag: out-of-band releases change module versions on `main` without changing Az's version.
2. Put the release's modules in an empty folder outside the repository, as `<Name>/<Version>/`: unpack its packages
   there, or save them. The `AzPreview` module depends on every module of its release:

   ```powershell
   Save-PSResource -Name AzPreview -Version 17.1.0 -Repository PSGallery -TrustRepository -Path ~/az-17.1.0
   ```

   It allows newer versions of Az.Accounts. If the next step says that the release's isn't there, delete the `Az.Accounts`
   folder, and save the release's version of that module in the same way.
3. Run the script with both:

   ```powershell
   ./scripts/Update-ValidatorData.ps1 -Tag v17.1.0-December2026 -ModulesPath ~/az-17.1.0 -BumpVersion
   ```

Either way, then run `dotnet msbuild build.proj /t:"Clean;Build;Test"`. The proxy integrity test covers the new data.

What the script does:

- It adds the release to `data/releases.json`, keeps the four newest releases and the current preview modules, writes
  new module files (existing ones never change), deletes module versions that nothing uses any more, and prints the
  modules that changed, with the cmdlets added and removed. Four releases cover machines that update Az a release or two
  late; for an older module version, commands that would be invalid come back `unchecked` (`MetadataVersionUnavailable`),
  never `invalid`.
- It records the dynamic parameters of the rollup's cmdlets, and the parameters of every module that take the remaining
  arguments, in `data/dynamic-parameters.json`.
- A recorded release never changes: the script stops if `data/releases.json` already has that release with other module
  versions. Run again with the same release and modules, it changes nothing.
- It's all or nothing. If the two manifests disagree, a module of the rollup is missing, or any module can't be loaded or
  read, it ends with an error and changes no file.
- A preview module that isn't among the modules it's given, or is no longer in `AzPreview.psd1`, keeps its recorded
  version, with a warning, because people may still have it installed.
- The context-name parameters above exist only for a user with saved Azure contexts. A recorded dynamic parameter that
  the script doesn't see is kept, with a warning, so nothing needs doing about them.
- With `-BumpVersion`, if any data changed, it increases the last number of the module version by one, in both
  `ModuleVersion` in `Az.Tools.Validator/Az.Tools.Validator.psd1` and `Version` in `Directory.Build.props`. It sets
  `ReleaseNotes` to `* Updated the cmdlet metadata to Az <version>`, and adds that line under `## Upcoming Release` in
  `Az.Tools.Validator/ChangeLog.md`, unless it's there already.
