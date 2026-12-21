# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

# Import Az.Sovereign before running this file with Invoke-Pester.
# The live test creates dedicated policy assignments and a view in an existing resource group.
# Review these fixtures and explicitly set AZ_SOVEREIGN_RUN_CRUD=true to enable writes.
# This CRUD scenario supports the generated Azure PowerShell record/playback test infrastructure.
if (($null -eq $TestName) -or
    ($TestName -contains 'SovereignView CRUD') -or
    ($TestName -contains 'SovereignView parameter validation'))
{
    $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
    if (-Not (Test-Path -Path $loadEnvPath)) {
        $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
    }
    . ($loadEnvPath)

    $TestRecordingFile = Join-Path $PSScriptRoot 'SovereignView.Crud.Recording.json'

    $currentPath = $PSScriptRoot
    while (-not $mockingPath) {
        $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
        $currentPath = Split-Path -Path $currentPath -Parent
    }
    . ($mockingPath | Select-Object -First 1).FullName
}

if ($TestMode -eq 'playback') {
    $global:SovereignPlaybackTenant = $env.Tenant
    $global:SovereignPlaybackSubscriptionId = $env.SubscriptionId
}

Describe 'SovereignView CRUD' {

    # The generated Sovereign pipeline records resource operations, but the wrapper's
    # prerequisite ARM requests use Invoke-AzRestMethod directly. During Playback,
    # mock those prerequisites and the active context so no requests reach Azure.
    BeforeEach {
        if ($TestMode -eq 'playback') {
            $global:SovereignPlaybackAssignments = @{}

            Mock Get-AzContext {
                [PSCustomObject]@{
                    Account = [PSCustomObject]@{
                        Id = 'playback@localhost'
                    }
                    Tenant = [PSCustomObject]@{
                        Id = $global:SovereignPlaybackTenant
                    }
                    Subscription = [PSCustomObject]@{
                        Id = $global:SovereignPlaybackSubscriptionId
                    }
                    Environment = [PSCustomObject]@{
                        Name = 'AzureCloud'
                    }
                }
            } -ModuleName 'Az.Sovereign.custom'

            Mock Invoke-AzSovereignArmRequest {
                param(
                    [string]$Path,
                    [string]$Method = 'GET',
                    [hashtable]$Body,
                    [int[]]$ExpectedStatusCode,
                    [psobject]$DefaultProfile
                )

                # The deployment resource group exists.
                if ($Path -match '^/subscriptions/[^/]+/resourceGroups/[^/?]+\?api-version=2021-04-01$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{}
                    }
                }

                # The Sovereign View does not exist before creation.
                if ($Path -match '/providers/Microsoft\.Sovereign/sovereignViews/') {
                    return [PSCustomObject]@{
                        StatusCode = 404
                        Body = $null
                    }
                }

                if ($Method -eq 'POST' -and
                    $Path -match '^/subscriptions/[^/]+/providers/Microsoft\.Sovereign/locations/[^/?]+/checkNameAvailability\?api-version=2026-10-31-preview$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{ nameAvailable = $true }
                    }
                }

                # The evaluation subscription exists in the playback tenant.
                if ($Path -match '^/subscriptions/[^/?]+\?api-version=2022-12-01$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{
                            tenantId = $global:SovereignPlaybackTenant
                            displayName = 'Playback Subscription'
                        }
                    }
                }

                # Support management-group scopes if a future test adds them.
                if ($Path -match '^/providers/Microsoft\.Management/managementGroups/([^/?]+)\?api-version=2020-05-01$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{
                            properties = [PSCustomObject]@{
                                tenantId = $global:SovereignPlaybackTenant
                                displayName = $Matches[1]
                            }
                        }
                    }
                }

                # The requested policy initiative version exists and accepts
                # listOfAllowedLocations.
                if ($Path -match '/providers/Microsoft\.Authorization/policySetDefinitions/.+/versions/.+\?api-version=2023-04-01$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{
                            properties = [PSCustomObject]@{
                                policyDefinitions = @(
                                    [PSCustomObject]@{
                                        policyDefinitionId = '/providers/Microsoft.Authorization/policyDefinitions/playback'
                                    }
                                )
                                parameters = [PSCustomObject]@{
                                    listOfAllowedLocations = [PSCustomObject]@{
                                        type = 'Array'
                                    }
                                }
                            }
                        }
                    }
                }

                # Simulate policy-assignment creation and subsequent visibility.
                if ($Path -match '/providers/Microsoft\.Authorization/policyAssignments/') {
                    $assignmentId = ($Path -split '\?')[0]

                    if ($Method -eq 'PUT') {
                        $global:SovereignPlaybackAssignments[$assignmentId] =
                            $Body.properties.policyDefinitionId

                        return [PSCustomObject]@{
                            StatusCode = 201
                            Body = [PSCustomObject]@{}
                        }
                    }

                    if ($global:SovereignPlaybackAssignments.ContainsKey($assignmentId)) {
                        return [PSCustomObject]@{
                            StatusCode = 200
                            Body = [PSCustomObject]@{
                                properties = [PSCustomObject]@{
                                    policyDefinitionId =
                                        $global:SovereignPlaybackAssignments[$assignmentId]
                                }
                            }
                        }
                    }

                    return [PSCustomObject]@{
                        StatusCode = 404
                        Body = $null
                    }
                }

                # Provider registration was already completed during test setup.
                if ($Path -match '^/subscriptions/[^/]+/providers/Microsoft\.Sovereign\?api-version=2021-04-01$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{
                            registrationState = 'Registered'
                        }
                    }
                }

                # Included defensively if future fixtures require registration.
                if ($Path -match '/providers/Microsoft\.Sovereign/register\?api-version=2021-04-01$') {
                    return [PSCustomObject]@{
                        StatusCode = 200
                        Body = [PSCustomObject]@{}
                    }
                }

                throw "Unexpected playback ARM prerequisite request: $Method $Path"
            } -ModuleName 'Az.Sovereign.custom'
        }
    }

    It 'creates, gets, lists, updates and deletes a Sovereign View' -Skip:($TestMode -ne 'playback' -and $env:AZ_SOVEREIGN_RUN_CRUD -ne 'true') {
        $subscriptionId = $env.SubscriptionId
        $resourceGroupName = $env.ResourceGroupName
        $sovereignViewName = $env.SovereignViewName
        $location = $env.Location
        $allowedLocations = @('swedencentral')

        $resourceParameters = @{
            SubscriptionId = $subscriptionId
            ResourceGroupName = $resourceGroupName
            SovereignViewName = $sovereignViewName
        }

        $expectedId = "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/providers/Microsoft.Sovereign/sovereignViews/$sovereignViewName"

        $existing = @(
            Get-AzSovereignViewOperation `
                -SubscriptionId $subscriptionId `
                -ResourceGroupName $resourceGroupName `
                -ErrorAction Stop |
                Where-Object { $_.Name -eq $sovereignViewName }
        )

        if ($existing.Count -ne 0) {
            throw "Refusing to overwrite existing Sovereign View '$expectedId'. Use a dedicated test fixture."
        }

        $createAttempted = $false

        try {
            $createParameters = @{
                Location = $location
                DataResidencyResourceEvaluationScope = 'ResourceOnly'
                EnableSystemAssignedIdentity = $true
                IsWorkload = $true
                ParameterAllowedLocation = $allowedLocations
                RegulatoryDocumentName = 'SovereignControlBaseline'
                ScopeSubscriptionId = @($subscriptionId)
                PolicyInitiative = @(
                    @{
                        PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02'
                        Dimension = 'DataResidency'
                        PolicyVersion = '1.1.0-preview'
                        AssignmentParameters = @{
                            listOfAllowedLocations = @{
                                value = $allowedLocations
                            }
                        }
                    }
                )
                CreatePolicyAssignment = $true
                Tag = @{
                    tag1 = 'MCFS'
                }
            }

            # Mark ownership before the request so a partially successful create is cleaned up.
            $createAttempted = $true

            $created = New-AzSovereignView `
                @resourceParameters `
                @createParameters `
                -Confirm:$false `
                -ErrorAction Stop

            $created.Name | Should Be $sovereignViewName
            $created.Id | Should Be $expectedId

            $resource = Get-AzSovereignViewOperation `
                @resourceParameters `
                -ErrorAction Stop

            $resource.Name | Should Be $sovereignViewName
            $resource.Id | Should Be $expectedId
            $resource.ProvisioningState | Should Be 'Succeeded'

            $groupResources = @(
                Get-AzSovereignViewOperation `
                    -SubscriptionId $subscriptionId `
                    -ResourceGroupName $resourceGroupName `
                    -ErrorAction Stop
            )

            @(
                $groupResources |
                    Where-Object { $_.Id -eq $created.Id }
            ).Count | Should Be 1

            $subscriptionResources = @(
                Get-AzSovereignViewOperation `
                    -SubscriptionId $subscriptionId `
                    -ErrorAction Stop
            )

            @(
                $subscriptionResources |
                    Where-Object { $_.Id -eq $created.Id }
            ).Count | Should Be 1

            $null = Update-AzSovereignViewOperation `
                @resourceParameters `
                -Tag @{
                    tag1 = 'MCFS'
                    tag2 = 'updated'
                } `
                -Confirm:$false `
                -ErrorAction Stop

            $updated = Get-AzSovereignViewOperation `
                @resourceParameters `
                -ErrorAction Stop

            $updated.Tag['tag1'] | Should Be 'MCFS'
            $updated.Tag['tag2'] | Should Be 'updated'

            Remove-AzSovereignViewOperation `
                @resourceParameters `
                -Confirm:$false `
                -ErrorAction Stop

            $createAttempted = $false

            $remaining = @(
                Get-AzSovereignViewOperation `
                    -SubscriptionId $subscriptionId `
                    -ResourceGroupName $resourceGroupName `
                    -ErrorAction Stop |
                    Where-Object { $_.Id -eq $created.Id }
            )

            $remaining.Count | Should Be 0
        }
        finally {
            if ($createAttempted) {
                Remove-AzSovereignViewOperation `
                    @resourceParameters `
                    -Confirm:$false `
                    -ErrorAction Stop
            }
        }
    }

    AfterAll {
        if ($TestMode -eq 'playback') {
            Remove-Variable `
                -Name SovereignPlaybackTenant `
                -Scope Global `
                -ErrorAction SilentlyContinue

            Remove-Variable `
                -Name SovereignPlaybackSubscriptionId `
                -Scope Global `
                -ErrorAction SilentlyContinue

            Remove-Variable `
                -Name SovereignPlaybackAssignments `
                -Scope Global `
                -ErrorAction SilentlyContinue
        }
    }
}

Describe 'SovereignView parameter validation' {
    It 'rejects an empty Sovereign View name before sending a request' {
        {
            Get-AzSovereignViewOperation `
                -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' `
                -ResourceGroupName 'ExampleResourceGroup' `
                -SovereignViewName '' `
                -ErrorAction Stop
        } | Should Throw 'empty string'
    }
}