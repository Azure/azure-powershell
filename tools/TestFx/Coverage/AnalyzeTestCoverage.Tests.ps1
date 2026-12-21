# ----------------------------------------------------------------------------------
# Copyright Microsoft Corporation
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
# http://www.apache.org/licenses/LICENSE-2.0
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.
# ----------------------------------------------------------------------------------

Describe "AnalyzeTestCoverage.ps1" {
    BeforeAll {
        # The script reads the built modules from artifacts/Debug three folders above its own, so a copy runs in a small fake repo.
        $repoDir = Join-Path -Path $TestDrive -ChildPath "repo"
        $coverageDir = Join-Path -Path $repoDir -ChildPath "tools" | Join-Path -ChildPath "TestFx" | Join-Path -ChildPath "Coverage"
        New-Item -Path $coverageDir -ItemType Directory -Force | Out-Null
        Copy-Item -Path (Join-Path -Path $PSScriptRoot -ChildPath "AnalyzeTestCoverage.ps1") -Destination $coverageDir

        $artifactsDir = Join-Path -Path $repoDir -ChildPath "artifacts"
        $debugDir = Join-Path -Path $artifactsDir -ChildPath "Debug"
        $dataDir = Join-Path -Path $TestDrive -ChildPath "data"
        $rawDir = Join-Path -Path $dataDir -ChildPath "TestCoverageAnalysis" | Join-Path -ChildPath "Raw"
        New-Item -Path $rawDir -ItemType Directory -Force | Out-Null

        # The script always imports Az.Accounts; an empty module is enough here.
        $accountsDir = Join-Path -Path $debugDir -ChildPath "Az.Accounts"
        New-Item -Path $accountsDir -ItemType Directory -Force | Out-Null
        New-ModuleManifest -Path (Join-Path -Path $accountsDir -ChildPath "Az.Accounts.psd1")

        # Writes a module with one function to artifacts/Debug, and one recorded call of that function to the raw data.
        function New-SampleModule {
            param (
                [string] $ModuleName,
                [string] $FunctionName,
                [string] $FunctionText,
                [string] $RecordedParameters
            )

            $moduleDir = Join-Path -Path $debugDir -ChildPath $ModuleName
            New-Item -Path $moduleDir -ItemType Directory -Force | Out-Null
            Set-Content -Path (Join-Path -Path $moduleDir -ChildPath "$ModuleName.psm1") -Value $FunctionText
            New-ModuleManifest -Path (Join-Path -Path $moduleDir -ChildPath "$ModuleName.psd1") -RootModule "$ModuleName.psm1" -FunctionsToExport $FunctionName

            [PSCustomObject]@{
                CommandName      = $FunctionName
                ParameterSetName = "__AllParameterSets"
                Parameters       = $RecordedParameters
                SourceScript     = "CoverageSampleTests.ps1"
                LineNumber       = 1
                StartDateTime    = "2026-01-01T00:00:00"
                EndDateTime      = "2026-01-01T00:00:01"
                IsSuccess        = "true"
            } | Export-Csv -Path (Join-Path -Path $rawDir -ChildPath "$ModuleName.csv") -NoTypeInformation
        }

        New-SampleModule -ModuleName "Az.CoverageSample" -FunctionName "Get-AzCoverageSample" -RecordedParameters "-Name *** -Tag *** -Verbose *** -ErrorAction ***" -FunctionText @'
function Get-AzCoverageSample {
    [CmdletBinding(SupportsShouldProcess)]
    param (
        [Parameter(Mandatory)]
        [string] $Name,

        [Parameter()]
        [string] $Tag
    )
}
'@

        # PassThru is on the script's list, and a function without CmdletBinding has no common parameters, so nothing is left to count.
        New-SampleModule -ModuleName "Az.CoverageZero" -FunctionName "Get-AzCoverageZero" -RecordedParameters "" -FunctionText @'
function Get-AzCoverageZero {
    param (
        [switch] $PassThru
    )
}
'@

        # The CI plan limits the analysis to the two sample modules.
        $pipelineResultDir = Join-Path -Path $artifactsDir -ChildPath "PipelineResult"
        New-Item -Path $pipelineResultDir -ItemType Directory -Force | Out-Null
        @{ test = @("CoverageSample", "CoverageZero") } | ConvertTo-Json | Set-Content -Path (Join-Path -Path $pipelineResultDir -ChildPath "CIPlan.json")

        # A wrapper runs the script with errors stopping it, as in the pipeline's PowerShell task. The paths go in as arguments, not as code.
        $wrapperPath = Join-Path -Path $TestDrive -ChildPath "Invoke-AnalyzeTestCoverage.ps1"
        Set-Content -Path $wrapperPath -Value @'
param ([string] $ScriptPath, [string] $DataLocation)
$ErrorActionPreference = "Stop"
& $ScriptPath -DataLocation $DataLocation
'@

        # A separate process keeps the empty Az.Accounts out of this session.
        $pwsh = [System.Diagnostics.Process]::GetCurrentProcess().Path
        & $pwsh -NonInteractive -NoLogo -NoProfile -File $wrapperPath -ScriptPath (Join-Path -Path $coverageDir -ChildPath "AnalyzeTestCoverage.ps1") -DataLocation $dataDir
        $exitCode = $LASTEXITCODE

        $report = Import-Csv -Path (Join-Path -Path $dataDir -ChildPath "TestCoverageAnalysis" | Join-Path -ChildPath "Results" | Join-Path -ChildPath "Report.csv")
        $sample = $report | Where-Object Module -eq "CoverageSample"
        $zero = $report | Where-Object Module -eq "CoverageZero"
    }

    It "leaves common parameters out of the parameter total" {
        # Name and Tag. PowerShell 7.4 added the common parameter ProgressAction, which the script's list doesn't have.
        $expectedTotal = 2
        if ($PSVersionTable.PSVersion -ge [version]"7.4") {
            $expectedTotal = 3
        }

        $sample.TotalParameters | Should -Be $expectedTotal
    }

    It "leaves recorded common parameters out of the tested count" {
        # The recorded call passed -Name, -Tag, -Verbose and -ErrorAction.
        $sample.TestedParameters | Should -Be 2
        [int] $sample.TestedParameters | Should -BeLessOrEqual ([int] $sample.TotalParameters)
    }

    It "reports N/A for a module with no parameters to count" {
        $exitCode | Should -Be 0
        $zero.TotalParameters | Should -Be 0
        $zero.ParameterCoverage | Should -Be "N/A"
    }
}
