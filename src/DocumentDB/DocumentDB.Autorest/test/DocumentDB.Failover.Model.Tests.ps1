# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------
<#
Offline Pester 4 model suite for the already-loaded built module. Ordinary discovery
uses only Az.DocumentDB.psd1 immediately above this built test folder. The observed DLL
hash detects mutation; it is not independent build-provenance approval.

The private guarded runner can still supply its independently verified candidate pins:
Invoke-Pester -Script @{
    Path = (Join-Path $testRoot 'DocumentDB.Failover.Model.Tests.ps1')
    Parameters = @{
        CandidateModulePath = $candidateInnerManifest
        ExpectedAssemblySha256 = $candidateAssemblySha256
    }
} -PassThru

These are real generated-model tests, not public cmdlet or GET/PUT transport tests.
For EmptyObject inputs, the mode must remain absent; the generated serializer may
omit its empty container.
No module import, environment/recording loader, HTTP, or authentication runs in this suite.
Missing or mismatched loaded ownership, October metadata, public failover properties, or
serializers fail closed. Explicit empty/invalid candidate pins are not treated as omission.
Source-folder invocation without an adjacent built manifest requires an explicit path.
#>
[CmdletBinding()]
param(
    [ValidateNotNullOrEmpty()]
    [ValidateScript({ -not [string]::IsNullOrWhiteSpace($_) })]
    [string] $CandidateModulePath,

    [ValidateNotNullOrEmpty()]
    [ValidatePattern('^[0-9A-Fa-f]{64}$')]
    [string] $ExpectedAssemblySha256
)

$script:documentDbFailoverModelParameters = @{}
foreach ($parameterName in @('CandidateModulePath', 'ExpectedAssemblySha256')) {
    if ($PSBoundParameters.ContainsKey($parameterName)) {
        $script:documentDbFailoverModelParameters[$parameterName] = $PSBoundParameters[$parameterName]
    }
}

Describe 'DocumentDB automatic failover generated models' {
    BeforeAll {
        $script:documentDbFailoverModelState = $null
        Set-StrictMode -Version 2.0
        . (Join-Path $PSScriptRoot 'DocumentDB.Failover.ModelTestHelpers.ps1')
        $modelParameters = $script:documentDbFailoverModelParameters
        $script:documentDbFailoverModelState = Initialize-DocumentDBFailoverModelTest `
            @modelParameters
    }

    It 'preserves <State> through the <ShapeName> generated model round-trip' -TestCases @(
        foreach ($shape in @('Cluster', 'ClusterList', 'Replica', 'ReplicaList')) {
            foreach ($state in @('Enabled', 'Disabled', 'Omitted', 'Future_Automatic_09', 'EmptyObject')) {
                @{ ShapeName = $shape; State = $state }
            }
        }
    ) {
        param($ShapeName, $State)
        Invoke-DocumentDBFailoverModelCase `
            -Shape $script:documentDbFailoverModelState.Shapes[$ShapeName] -States @($State)
    }

    It 'preserves ordered mixed failover modes in <ShapeName>' -TestCases @(
        @{ ShapeName = 'ClusterList' }
        @{ ShapeName = 'ReplicaList' }
    ) {
        param($ShapeName)
        Invoke-DocumentDBFailoverModelCase `
            -Shape $script:documentDbFailoverModelState.Shapes[$ShapeName] `
            -States @('Enabled', 'Disabled', 'Omitted', 'Future_Automatic_09', 'EmptyObject')
    }

    It 'preserves an empty <ShapeName> array' -TestCases @(
        @{ ShapeName = 'ClusterList' }
        @{ ShapeName = 'ReplicaList' }
    ) {
        param($ShapeName)
        Invoke-DocumentDBFailoverModelCase `
            -Shape $script:documentDbFailoverModelState.Shapes[$ShapeName] -States @()
    }

    AfterAll {
        if ($script:documentDbFailoverModelState) {
            (Get-FileHash -LiteralPath $script:documentDbFailoverModelState.AssemblyPath `
                -Algorithm SHA256).Hash | Should -Be $script:documentDbFailoverModelState.AssemblySha256
        }
    }
}
