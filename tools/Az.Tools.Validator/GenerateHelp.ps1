#Requires -Modules platyPS
<#
.SYNOPSIS
    Builds Az.Tools.Validator's MAML help from the markdown in help/ (platyPS).

.NOTES
    Repository tooling, run by build.proj's GenerateHelp target after a build. Imports the built module so platyPS can
    read its cmdlet metadata.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $ArtifactFolder,

    [Parameter(Mandatory)]
    [string] $HelpFolder,

    [Parameter(Mandatory)]
    [string] $ModuleName
)

$ErrorActionPreference = 'Stop'
$moduleFolder = Join-Path -Path $ArtifactFolder -ChildPath $ModuleName
Import-Module (Join-Path -Path $moduleFolder -ChildPath "$ModuleName.psd1")
New-ExternalHelp -Path $HelpFolder -OutputPath $moduleFolder -Force | Out-Null
