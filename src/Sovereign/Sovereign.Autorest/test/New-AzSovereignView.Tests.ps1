# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

$moduleRoot = Split-Path $PSScriptRoot -Parent
Import-Module (Join-Path $moduleRoot 'bin/Az.Sovereign.private.dll') -ErrorAction Stop
. (Join-Path $moduleRoot 'custom/Invoke-AzSovereignArmRequest.ps1')
. (Join-Path $moduleRoot 'custom/New-AzSovereignView.ps1')

# These signatures allow isolated unit tests without authentication or Az.Accounts.
function Get-AzContext {
    [CmdletBinding()]
    param([psobject]$DefaultProfile)
    throw 'Get-AzContext must be mocked.'
}
function Invoke-AzRestMethod {
    [CmdletBinding(SupportsShouldProcess)]
    param([string]$Path, [string]$Method, [string]$Payload, [psobject]$DefaultProfile)
    throw 'Invoke-AzRestMethod must be mocked.'
}

Describe 'New-AzSovereignView' {
    BeforeEach {
        $script:context = [pscustomobject]@{
            Account = [pscustomobject]@{ Id = 'unit-test-account' }
            Tenant = [pscustomobject]@{ Id = '22222222-2222-2222-2222-222222222222' }
            Subscription = [pscustomobject]@{ Id = '11111111-1111-1111-1111-111111111111' }
            Environment = [pscustomobject]@{ Name = 'AzureCloud' }
        }
        $script:requests = @()
        $script:assignments = @{}
        $script:pendingRegistration = $false
        $script:neverRegister = $false
        $script:registrationReads = 0
        $script:collidingAssignment = $false
        $script:failAssignment = $false
        $script:existingView = $false
        $script:nameCheckPath = "/subscriptions/$($script:context.Subscription.Id)/providers/Microsoft.Sovereign/locations/swedencentral/checkNameAvailability?api-version=2026-10-31-preview"
        $script:nameCheckResponse = @{ nameAvailable = $true }
        $script:foreignTenant = $false
        $script:mgStatus = 200
        $script:failCreate = $false
        $script:createdParameters = $null
        $script:warningMessages = @()
        $script:baselineId = '/providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02'
        $script:arguments = @{
            Name = 'unit-test-view'
            ResourceGroupName = 'unit-test-rg'
            SubscriptionId = $script:context.Subscription.Id
            Location = 'Sweden Central'
            ScopeSubscriptionId = @($script:context.Subscription.Id)
            PolicyInitiative = @(@{
                PolicyInitiativeId = $script:baselineId
                Dimension = 'DataResidency'
                PolicyVersion = '1.1.0-preview'
                AssignmentParameters = @{ listOfAllowedLocations = @{ value = @('swedencentral') } }
            })
            ParameterAllowedLocation = @('swedencentral')
            CreatePolicyAssignment = $true
            Confirm = $false
        }
        Mock Get-AzContext { $script:context }
        Mock Start-Sleep {}
        Mock Write-Warning {
            param($Message)
            $script:warningMessages += $Message
        }
        Mock 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' {
            param($Location, $PolicyInitiative, $NoWait)
            if ($script:failCreate) { throw 'View create failed.' }
            $script:createdParameters = @{
                Location = $Location
                PolicyInitiative = $PolicyInitiative
                NoWait = $NoWait
                NoWaitWasBound = $PSBoundParameters.ContainsKey('NoWait')
            }
            [pscustomobject]@{ Name = 'unit-test-view'; ProvisioningState = 'Succeeded' }
        }
        Mock Invoke-AzRestMethod {
            param($Path, $Method, $Payload, $DefaultProfile, $Confirm)
            $script:requests += [pscustomobject]@{ Path = $Path; Method = $Method; Payload = $Payload; Profile = $DefaultProfile; Confirm = $Confirm }
            $status = 200
            $body = @{}
            if ($Path -match '/policyAssignments/') {
                $id = ($Path -split '\?')[0]
                if ($Method -eq 'PUT') {
                    if ($script:failAssignment) { throw 'Assignment write denied.' }
                    $script:assignments[$id] = ConvertFrom-Json $Payload
                    $body = $script:assignments[$id]
                    $status = 201
                }
                elseif ($script:assignments.ContainsKey($id)) { $body = $script:assignments[$id] }
                elseif (-not $script:collidingAssignment) { $status = 404 }
            }
            elseif ($Path -match '/policySetDefinitions/') {
                $body = @{
                    properties = @{
                        policyDefinitions = @(@{ policyDefinitionId = 'unit-test-definition' })
                        parameters = @{ listOfAllowedLocations = @{ type = 'Array' } }
                    }
                }
            }
            elseif ($Path -match '/sovereignViews/') {
                if (-not $script:existingView) { $status = 404 }
            }
            elseif ($Path -eq $script:nameCheckPath -and $Method -eq 'POST') {
                if ($WhatIfPreference) { throw 'WhatIf must not skip the read-only name check.' }
                $body = $script:nameCheckResponse
            }
            elseif ($Path -match '/providers/Microsoft.Sovereign') {
                if ($Path -match '/managementGroups/') { $status = $script:mgStatus }
                elseif ($Method -eq 'GET') {
                    $script:registrationReads++
                    $state = if ($script:neverRegister -or ($script:pendingRegistration -and $script:registrationReads -lt 3)) {
                        'Registering'
                    } else { 'Registered' }
                    $body = @{ registrationState = $state }
                }
            }
            elseif ($Path -match '/managementGroups/') {
                $body = @{ properties = @{ tenantId = $script:context.Tenant.Id; displayName = 'Unit Test MG' } }
            }
            elseif ($Path -match '/resourceGroups/') { $body = @{ name = 'unit-test-rg' } }
            else {
                $tenantId = if ($script:foreignTenant) { '33333333-3333-3333-3333-333333333333' } else { $script:context.Tenant.Id }
                $body = @{ tenantId = $tenantId; displayName = 'Unit Test Subscription' }
            }
            [pscustomobject]@{ StatusCode = $status; Content = (ConvertTo-Json -InputObject $body -Depth 30) }
        }
    }

    It 'plans explicit subscription and management-group scopes with no writes under WhatIf' {
        $script:arguments.ScopeManagementGroupId = @('unit-test-mg')
        $script:arguments.WhatIf = $true
        $result = New-AzSovereignView @script:arguments
        @($result).Count | Should Be 0
        $posts = @($script:requests | Where-Object Method -EQ 'POST')
        $posts.Count | Should Be 1
        $posts[0].Path | Should Be $script:nameCheckPath
        @($script:requests | Where-Object Method -EQ 'PUT').Count | Should Be 0
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
    }

    It 'registers management groups then subscriptions and forwards only the assignment matrix to create' {
        $script:arguments.ScopeManagementGroupId = @('unit-test-mg')
        $script:arguments.NoWait = $true
        $script:pendingRegistration = $true
        $result = New-AzSovereignView @script:arguments
        $result.ProvisioningState | Should Be 'Succeeded'
        $writes = @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath })
        $writes[0].Path | Should Match '/managementGroups/unit-test-mg/providers/Microsoft.Sovereign/register'
        $writes[1].Path | Should Match '/subscriptions/.+/providers/Microsoft.Sovereign/register'
        @($writes | Where-Object Method -EQ 'PUT').Count | Should Be 2
        $script:registrationReads | Should Be 3
        $script:createdParameters.Location | Should Be 'swedencentral'
        $script:createdParameters.NoWait | Should Be $true
        $script:createdParameters.NoWaitWasBound | Should Be $true
        $initiative = @($script:createdParameters.PolicyInitiative)[0]
        @($initiative.PolicyAssignmentId).Count | Should Be 2
        $serialized = $initiative.ToJson($null, [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.SerializationMode]::IncludeCreate).ToString() | ConvertFrom-Json
        @($serialized.policyAssignmentIds).Count | Should Be 2
        $initiative.PSObject.Properties.Name -contains 'AssignmentParameters' | Should Be $false
        $assignment = $writes | Where-Object Method -EQ 'PUT' | Select-Object -First 1
        (ConvertFrom-Json $assignment.Payload).properties.enforcementMode | Should Be 'DoNotEnforce'
        foreach ($request in $script:requests) {
            $request.Profile.Subscription.Id | Should Be $script:context.Subscription.Id
            $request.Confirm | Should Be $false
        }
    }

    It 'converts <Version> to an ARM assignment reference without changing the view version' -TestCases @(
        @{ Version = '1.1.0-preview'; Reference = '1.*.*-preview' }
        @{ Version = '2.3.4'; Reference = '2.*.*' }
    ) {
        param($Version, $Reference)
        $script:arguments.PolicyInitiative[0].PolicyVersion = $Version
        $null = New-AzSovereignView @script:arguments
        $assignment = @($script:assignments.Values)[0]
        $assignment.properties.definitionVersion | Should Be $Reference
        @($script:createdParameters.PolicyInitiative)[0].PolicyVersion | Should Be $Version
        @($script:requests | Where-Object { $_.Path -like "*/versions/$Version`?api-version=*" }).Count | Should Be 1
    }

    It 'rejects a zero major assignment version before writes' {
        $script:arguments.PolicyInitiative[0].PolicyVersion = '0.1.0-preview'
        { New-AzSovereignView @script:arguments } | Should Throw 'major version greater than zero'
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'does not bind the generated NoWait switch when explicit false is <ExplicitFalse>' -TestCases @(
        @{ ExplicitFalse = $false }
        @{ ExplicitFalse = $true }
    ) {
        param($ExplicitFalse)
        if ($ExplicitFalse) { $script:arguments.NoWait = $false }
        $result = New-AzSovereignView @script:arguments
        $result.ProvisioningState | Should Be 'Succeeded'
        $script:createdParameters.NoWaitWasBound | Should Be $false
    }

    It 'does not adopt an existing assignment or perform any writes' {
        $script:collidingAssignment = $true
        { New-AzSovereignView @script:arguments } | Should Throw 'already exists'
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'registers the deployment and evaluation subscriptions but assigns only the evaluation scope' {
        $script:arguments.ScopeSubscriptionId = @('44444444-4444-4444-4444-444444444444')
        $script:pendingRegistration = $true
        $null = New-AzSovereignView @script:arguments
        $registrations = @($script:requests | Where-Object { $_.Method -eq 'POST' -and $_.Path -like '*/register*' })
        $registrations.Count | Should Be 2
        $registrations[0].Path | Should Match '/subscriptions/11111111-1111-1111-1111-111111111111/'
        $registrations[1].Path | Should Match '/subscriptions/44444444-4444-4444-4444-444444444444/'
        $script:assignments.Count | Should Be 1
        @($script:assignments.Keys)[0] | Should Match '^/subscriptions/44444444-4444-4444-4444-444444444444/'
    }

    It 'requires existing IDs or explicit consent for assignment creation before any requests' {
        $script:arguments.Remove('CreatePolicyAssignment')
        { New-AzSovereignView @script:arguments } | Should Throw 'Supply PolicyAssignmentIds for each initiative or opt in'
        $script:requests.Count | Should Be 0
    }

    It 'uses an existing baseline assignment and <Creates> new assignments' -TestCases @(
        @{ Creates = 0 }
        @{ Creates = 1 }
    ) {
        param($Creates)
        $assignmentId = "/subscriptions/$($script:context.Subscription.Id)/providers/Microsoft.Authorization/policyAssignments/existing-baseline"
        $script:assignments[$assignmentId] = @{ properties = @{ policyDefinitionId = $script:baselineId } }
        $script:arguments.PolicyInitiative[0].Remove('AssignmentParameters')
        $script:arguments.PolicyInitiative[0].PolicyAssignmentIds = @($assignmentId)
        if ($Creates -eq 0) {
            $script:arguments.Remove('CreatePolicyAssignment')
        }
        else {
            $script:arguments.DataResidencyResourceEvaluationScope = 'Residency360'
            $script:arguments.PolicyInitiative += @{
                PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/35877bcb-9bd2-49fc-8a00-4614b3a0e73a'
                Dimension = 'DataResidency'
                PolicyVersion = '1.1.0-preview'
                AssignmentParameters = @{ listOfAllowedLocations = @{ value = @('swedencentral') } }
            }
        }
        (New-AzSovereignView @script:arguments).ProvisioningState | Should Be 'Succeeded'
        @($script:requests | Where-Object Method -EQ 'PUT').Count | Should Be $Creates
        @($script:requests | Where-Object { $_.Method -eq 'GET' -and $_.Path -like "$assignmentId*" }).Count | Should Be 1
        $script:createdParameters.PolicyInitiative[0].PolicyAssignmentId[0] | Should Be $assignmentId
    }

    It 'rejects existing assignments with <Problem> before writes' -TestCases @(
        @{ Problem = 'assignment parameters'; ExpectedError = 'Do not supply AssignmentParameters' }
        @{ Problem = 'an unselected scope'; ExpectedError = 'Invalid or duplicate scope' }
        @{ Problem = 'duplicate scope coverage'; ExpectedError = 'Invalid or duplicate scope' }
        @{ Problem = 'a different initiative'; ExpectedError = 'does not reference initiative' }
    ) {
        param($Problem, $ExpectedError)
        $script:arguments.Remove('CreatePolicyAssignment')
        if ($Problem -ne 'assignment parameters') {
            $script:arguments.PolicyInitiative[0].Remove('AssignmentParameters')
        }
        $scopeId = $script:context.Subscription.Id
        if ($Problem -eq 'an unselected scope') { $scopeId = '44444444-4444-4444-4444-444444444444' }
        $assignmentId = "/subscriptions/$scopeId/providers/Microsoft.Authorization/policyAssignments/existing-baseline"
        $script:arguments.PolicyInitiative[0].PolicyAssignmentIds = @($assignmentId)
        if ($Problem -eq 'duplicate scope coverage') {
            $script:arguments.PolicyInitiative[0].PolicyAssignmentIds += "/subscriptions/$scopeId/providers/Microsoft.Authorization/policyAssignments/another-baseline"
        }
        $script:assignments[$assignmentId] = @{ properties = @{ policyDefinitionId = '/providers/Microsoft.Authorization/policySetDefinitions/35877bcb-9bd2-49fc-8a00-4614b3a0e73a' } }
        { New-AzSovereignView @script:arguments } | Should Throw $ExpectedError
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
    }

    It 'does not replace an existing view' {
        $script:existingView = $true
        { New-AzSovereignView @script:arguments } | Should Throw 'already exists'
        @($script:requests | Where-Object Method -NE 'GET').Count | Should Be 0
    }

    It 'reports an unavailable name in the target region before planning or making any writes' {
        $script:arguments.Location = 'North Europe'
        $script:nameCheckPath = "/subscriptions/$($script:context.Subscription.Id)/providers/Microsoft.Sovereign/locations/northeurope/checkNameAvailability?api-version=2026-10-31-preview"
        $script:nameCheckResponse = @{
            nameAvailable = $false
            reason = 'AlreadyExists'
            message = 'The name is already in use.'
        }
        { New-AzSovereignView @script:arguments } | Should Throw "Sovereign View name 'unit-test-view' is not available. AlreadyExists The name is already in use."
        $script:requests.Count | Should Be 3
        $check = $script:requests[-1]
        $check.Method | Should Be 'POST'
        $check.Path | Should Be $script:nameCheckPath
        $payload = ConvertFrom-Json $check.Payload
        $payload.name | Should Be $script:arguments.Name
        $payload.type | Should Be 'Microsoft.Sovereign/sovereignViews'
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
    }

    It 'does not treat a string availability value as a valid result' {
        $script:nameCheckResponse = @{ nameAvailable = 'false' }
        { New-AzSovereignView @script:arguments } | Should Throw 'did not return a valid nameAvailable value'
        $script:requests[-1].Path | Should Be $script:nameCheckPath
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
    }

    It 'rejects unknown policy parameter names before writes' {
        $script:arguments.PolicyInitiative[0].AssignmentParameters.unrecognized = @{ value = 'invalid' }
        { New-AzSovereignView @script:arguments } | Should Throw 'Unknown assignment parameter'
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'adds the policy-assignment identity for Encryption-in-Transit without granting roles' {
        $script:arguments.PolicyInitiative += @{
            PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/f1fe6a81-eee9-47b8-9f7f-80685141209e'
            Dimension = 'EncryptionInTransit'
            PolicyVersion = '1.0.0'
            AssignmentParameters = @{ listOfAllowedLocations = @{ value = @('swedencentral') } }
        }
        $null = New-AzSovereignView @script:arguments
        $assignment = @($script:assignments.Values | Where-Object { $_.identity.type -eq 'SystemAssigned' })
        $assignment.Count | Should Be 1
        $assignment[0].location | Should Be 'swedencentral'
        @($script:requests | Where-Object Path -Match '/roleAssignments/').Count | Should Be 0
    }

    It 'rejects a different deployment subscription without requests' {
        $script:arguments.SubscriptionId = '44444444-4444-4444-4444-444444444444'
        { New-AzSovereignView @script:arguments } | Should Throw 'active Azure context'
        $script:requests.Count | Should Be 0
    }

    It 'rejects an evaluation subscription in another tenant before writes' {
        $script:foreignTenant = $true
        { New-AzSovereignView @script:arguments } | Should Throw 'active tenant'
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'rejects mismatched residency locations before writes' {
        $script:arguments.PolicyInitiative[0].AssignmentParameters.listOfAllowedLocations.value = @('northeurope')
        { New-AzSovereignView @script:arguments } | Should Throw 'match ParameterAllowedLocation'
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'explains how to supply the required baseline when only the R360 initiative is provided' {
        $script:arguments.DataResidencyResourceEvaluationScope = 'Residency360'
        $script:arguments.PolicyInitiative[0].PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/35877bcb-9bd2-49fc-8a00-4614b3a0e73a'
        { New-AzSovereignView @script:arguments } | Should Throw "In -PolicyInitiative, include an entry with PolicyInitiativeId set to $($script:baselineId) and Dimension set to DataResidency."
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'requires the R360 initiative when Residency360 is selected' {
        $script:arguments.DataResidencyResourceEvaluationScope = 'Residency360'
        { New-AzSovereignView @script:arguments } | Should Throw 'requires both'
        @($script:requests | Where-Object { $_.Method -ne 'GET' -and $_.Path -ne $script:nameCheckPath }).Count | Should Be 0
    }

    It 'does not interpret HTTP 202 management-group registration as completed' {
        $script:arguments.ScopeManagementGroupId = @('unit-test-mg')
        $script:mgStatus = 202
        { New-AzSovereignView @script:arguments -WarningAction SilentlyContinue } | Should Throw 'unexpected response'
        @($script:requests | Where-Object Method -EQ 'PUT').Count | Should Be 0
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
    }

    It 'times out registration without creating assignments or a view' {
        $script:neverRegister = $true
        $script:arguments.RegistrationTimeout = 1
        { New-AzSovereignView @script:arguments -WarningAction SilentlyContinue } | Should Throw 'Timed out'
        @($script:requests | Where-Object Method -EQ 'PUT').Count | Should Be 0
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
    }

    It 'propagates assignment failures without invoking create or attempting cleanup' {
        $script:failAssignment = $true
        { New-AzSovereignView @script:arguments -WarningAction SilentlyContinue } | Should Throw 'Assignment write denied'
        Assert-MockCalled 'Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded' -Times 0 -Exactly -Scope It
        @($script:requests | Where-Object Method -EQ 'DELETE').Count | Should Be 0
    }

    It 'reports dedicated assignment IDs and rethrows a create failure without client cleanup' {
        $script:failCreate = $true
        { New-AzSovereignView @script:arguments -WarningAction SilentlyContinue } | Should Throw 'View create failed'
        ($script:warningMessages -join ' ') | Should Match '/policyAssignments/sv'
        $script:assignments.Count | Should Be 1
        @($script:requests | Where-Object Method -EQ 'DELETE').Count | Should Be 0
    }
}
