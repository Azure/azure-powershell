---
external help file: Microsoft.Azure.PowerShell.Tools.Validator.dll-Help.xml
Module Name: Az.Tools.Validator
online version:
schema: 2.0.0
---

# Test-AzScript

## SYNOPSIS
Checks Azure PowerShell scripts for errors without running them.

## SYNTAX

### Script (Default)
```
Test-AzScript [-Script] <String[]> [-AsJson] [-OutFile <String>] [-PassThru] [-AzVersion <String>]
 [-ProgressAction <ActionPreference>] [<CommonParameters>]
```

### Path
```
Test-AzScript -Path <String[]> [-AsJson] [-OutFile <String>] [-PassThru] [-AzVersion <String>]
 [-ProgressAction <ActionPreference>] [<CommonParameters>]
```

### LiteralPath
```
Test-AzScript -LiteralPath <String[]> [-AsJson] [-OutFile <String>] [-PassThru] [-AzVersion <String>]
 [-ProgressAction <ActionPreference>] [<CommonParameters>]
```

## DESCRIPTION
The **Test-AzScript** cmdlet checks scripts that use the Az PowerShell modules, without running them, importing
any module or signing in to Azure. It parses each script with the PowerShell parser and checks every Az command
against metadata for the Az modules that's built into this module: that the cmdlet or alias exists, that its
parameter names and abbreviations are valid, that the parameters fit a parameter set and include the mandatory
ones, and that literal values are allowed (ValidateSet, ValidateRange and ValidateNotNullOrEmpty). It also reports
parse errors, commands from retired modules (AzureRM, AzureAD, MSOnline and Azure Service Management), unquoted
`<placeholder>` values, and syntax that Windows PowerShell 5.1 doesn't have.

Values that aren't known until the script runs, such as variables, subexpressions and quoted `<placeholder>`
strings, are treated as placeholders: they're valid and listed in the result. Messages never contain values from
the script.

The metadata covers the cmdlets of the four newest Az releases.
By default, for each module, the cmdlet checks against the version the script pins with `#Requires -Modules` or
`Import-Module -RequiredVersion`, else the version installed on `$env:PSModulePath` (read from folder names and
manifests, never by importing), else the newest version in its metadata. Use **AzVersion** to check against the
newest Az release in the metadata, or a given release, instead of what's installed.

The result is one object for the whole call, with a status: `invalid` if anything is invalid, else `unchecked` if
anything couldn't be checked, no input had an Az command, or an input's only Az commands are in strings run as
code, else `valid`. An input with no Az commands is noted but doesn't otherwise change the status. Each input is
numbered by `index` in the order received; `line` and `column` are 1-based within each input. Use **AsJson** or
**OutFile** for the JSON form described in the module's README. Errors in the checked scripts never make the cmdlet
fail; only its own failures, such as an input file that can't be read, are terminating errors.

## EXAMPLES

### Example 1: Check a script
```powershell
$script = @'
$rg = '<resource-group>'
New-AzResourceGroup -Name $rg -Location 'eastus'
New-AzStorageAccount -ResourceGroupName $rg -Name 'mystorage' -Location 'eastus' -SkuName 'Standard_XYZ'
Get-AzVM -ResourceGroupName $rg -Sizee 'Standard_B2s'
'@
Test-AzScript -Script $script
```

```output
Status  : invalid
Summary : 3 checked: 1 valid, 2 invalid, 0 unchecked
Results : 2:1      valid     New-AzResourceGroup
          3:1      invalid   New-AzStorageAccount The value for -SkuName is not one of the allowed values.
          4:1      invalid   Get-AzVM Get-AzVM has no parameter -Sizee.
Notes   :
```

Checks a script held in a string. The first line assigns a placeholder, which is valid. The other two commands
have a value that isn't allowed and an unknown parameter.

### Example 2: List the errors and their suggestions
```powershell
$result = Test-AzScript -Path ./deploy.ps1
$result.Results | Where-Object Status -eq 'invalid' | ForEach-Object { $_.Errors }
```

Checks a script file and lists the errors of its invalid commands, with their codes, messages and suggestions.

### Example 3: Write the JSON result to a file
```powershell
pwsh -NonInteractive -Command "Test-AzScript -LiteralPath ./content -OutFile ./result.json"
```

Checks a file named `content` and writes the JSON result to `result.json`, without other output. The exit code is
0 whether or not the script is valid; it's non-zero only if the check itself fails, for example because the input
file doesn't exist.

### Example 4: Check several files at once
```powershell
Get-ChildItem -Path ./scripts -Filter *.ps1 | Test-AzScript -AsJson
```

Checks every script in a folder and returns one JSON document. Each result's `index` is the position of its file
in the input.

### Example 5: Check a script for another machine
```powershell
Test-AzScript -Path ./deploy.ps1 -AzVersion Latest
Test-AzScript -Path ./deploy.ps1 -AzVersion 16.4.0
```

The first command checks the script against the newest Az release in the metadata, for example when it will run
somewhere other than this machine and you don't know that machine's Az version. The second checks it against
Az 16.4.0, whatever is installed here.

## PARAMETERS

### -AsJson
Returns the result as a JSON string (the document described in the module's README) instead of an object.

```yaml
Type: SwitchParameter
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AzVersion
What to check against. **Installed**, the default, checks against the Az modules installed on
`$env:PSModulePath`, else the newest metadata: use it for a script you'll run on this machine. **Latest** checks
against the newest Az release in the module's metadata, and is the choice for a script that will run somewhere
else, such as one written for someone else; a module installed in a newer version than the metadata has is
still checked as installed, so recent additions aren't reported as errors. The metadata is only as new as this
module, so update it to check against newer releases. An Az release such as `17.0.0` checks against that release's
module versions without looking at installed modules: use it when you know the release the script will run with.
If the metadata doesn't have that release, the nearest one is used, errors that may depend on the version are
reported as not checked, and an `AzVersionNotAvailable` note names the release used. In every case, a version the
script pins with `#Requires -Modules` or `Import-Module -RequiredVersion` takes precedence. The value is
case-insensitive.

```yaml
Type: String
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: Installed
Accept pipeline input: False
Accept wildcard characters: False
```

### -LiteralPath
Paths of script files to check, used exactly as typed: no character is treated as a wildcard. Each file is one
input. Files can have any extension, or none, and can be UTF-8 (with or without a byte order mark), or UTF-16 or
UTF-32 with a byte order mark.

```yaml
Type: String[]
Parameter Sets: LiteralPath
Aliases: PSPath

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -OutFile
Writes the JSON result to this file, as UTF-8 without a byte order mark, replacing the file if it exists. With
this parameter, the cmdlet returns nothing unless you also use **PassThru**.

```yaml
Type: String
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -PassThru
With **OutFile**, also returns the result: the object, or the JSON string with **AsJson**. Without **OutFile**,
this parameter has no effect.

```yaml
Type: SwitchParameter
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Path
Paths of script files to check. Wildcards are allowed; the files that match are checked in ordinal order of their
paths. Each file is one input, and can be encoded as described for **LiteralPath**.

```yaml
Type: String[]
Parameter Sets: Path
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: True
```

### -ProgressAction
{{ Fill ProgressAction Description }}

```yaml
Type: ActionPreference
Parameter Sets: (All)
Aliases: proga

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Script
Script text to check. Each string is one input. Strings from the pipeline are collected and checked together,
giving one result for the whole call.

```yaml
Type: String[]
Parameter Sets: Script
Aliases:

Required: True
Position: 0
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### System.String[]

## OUTPUTS

### Microsoft.Azure.PowerShell.Tools.Validator.ValidationResult

### System.String

## NOTES
The cmdlet checks scripts statically, so it can't check what depends on Azure or on run time: whether resources
exist, permissions, values the script computes, enum values, or the parameters a deployment template adds. Microsoft
Graph PowerShell and other non-Az commands aren't checked; they're ignored or reported as not checked. The module's
README describes the result schema, every code and the known limitations.

## RELATED LINKS

[Az.Tools.Validator README](https://github.com/Azure/azure-powershell/blob/main/tools/Az.Tools.Validator/README.md)
