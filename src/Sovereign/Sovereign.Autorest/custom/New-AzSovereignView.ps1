# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

<#
.Synopsis
Creates a Sovereign View using existing or newly created dedicated policy assignments.
.Description
Performs read-only planning before a single ShouldProcess confirmation. Registers explicitly selected
management groups and the deployment/evaluation subscriptions, waits for subscription registration,
uses supplied dedicated assignments or creates them with CreatePolicyAssignment, and calls the generated create
operation. The active context must use the deployment subscription. No context changes are made.
Checks name availability in the target Azure region before making any changes.
The service may remove all referenced assignments, including supplied assignments, on terminal create failure or view deletion.
The wrapper does not perform client-side role assignment or roll back registrations
or assignments. Service validation remains authoritative for supported initiatives and regions.
Assignment version references follow the service's major.*.* convention, preserving -preview when present.
The view retains the caller's concrete PolicyVersion; assignment references allow minor and patch updates.
.Parameter Name
Name of the new Sovereign View. An existing view is never updated by this wrapper.
.Parameter ResourceGroupName
Existing resource group in the deployment subscription.
.Parameter Location
Azure region for the view and any policy-assignment managed identities.
.Parameter SubscriptionId
Deployment subscription ID. Must match the active Azure PowerShell context.
.Parameter ScopeSubscriptionId
Explicit evaluation subscription IDs in the active tenant.
.Parameter ScopeManagementGroupId
Management group IDs in the active tenant. Use the value in the Azure portal's ID column
(for example, 'example-mg'), not the display name or full ARM resource ID.
Descendant subscriptions are not discovered or registered unless separately supplied in ScopeSubscriptionId.
.Parameter PolicyInitiative
Hashtables containing PolicyInitiativeId, Dimension, and concrete PolicyVersion. Supply PolicyAssignmentIds
with one existing dedicated assignment resource ID per selected scope, or use CreatePolicyAssignment.
AssignmentParameters is only for new assignments and uses ARM parameter value objects, for example listOfAllowedLocations = @{ value = @('swedencentral') }.
Baseline DataResidency is required. Residency360 additionally requires the R360 initiative.
.Parameter CreatePolicyAssignment
Creates dedicated, non-enforcing assignments at every selected scope for initiatives without PolicyAssignmentIds.
Without this switch, every initiative must supply existing assignment IDs.
Referenced assignments may be deleted by the service with the view or on terminal create failure.
.Parameter ParameterAllowedLocation
Allowed data-residency regions. Must match the supplied residency assignment parameters.
.Parameter DataResidencyResourceEvaluationScope
ResourceOnly evaluates primary resources. Residency360 also requires the R360 initiative.
.Parameter EnableSystemAssignedIdentity
Enable the view's system-assigned identity. Enabled by default; identity role assignment is backend-owned.
.Parameter IsWorkload
Identify the view as a workload.
.Parameter RegulatoryDocumentName
Regulatory document name forwarded to the service.
.Parameter Tag
Tags applied to the Sovereign View.
.Parameter RegistrationTimeout
Maximum wait, in seconds, for each subscription registration and each policy-assignment visibility check. The default is 600.
.Parameter NoWait
Return without waiting for view creation. All prerequisites still complete synchronously.
.Parameter DefaultProfile
Profile matching the active account, tenant, environment, and deployment subscription. Other profiles
are rejected because the generated create cmdlet uses the active context.
.Parameter Break
Debugger switch forwarded to the generated create operation.
.Parameter HttpPipelineAppend
HTTP pipeline steps appended to the generated create operation, not prerequisite REST requests.
.Parameter HttpPipelinePrepend
HTTP pipeline steps prepended to the generated create operation, not prerequisite REST requests.
.Parameter Proxy
Proxy URI forwarded to the generated create operation. Prerequisite requests use Az.Accounts networking.
.Parameter ProxyCredential
Proxy credential forwarded to the generated create operation.
.Parameter ProxyUseDefaultCredentials
Use default proxy credentials for the generated create operation.
.Example
$initiative = @{
    PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02'
    Dimension = 'DataResidency'
    PolicyVersion = '1.1.0-preview'
    AssignmentParameters = @{ listOfAllowedLocations = @{ value = @('swedencentral') } }
}
New-AzSovereignView -Name 'example-view' -ResourceGroupName 'example-rg' -Location 'swedencentral' -SubscriptionId (Get-AzContext).Subscription.Id -ScopeSubscriptionId (Get-AzContext).Subscription.Id -PolicyInitiative $initiative -ParameterAllowedLocation 'swedencentral' -CreatePolicyAssignment -WhatIf
.Outputs
Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewResource
#>
function New-AzSovereignView {
    [OutputType([Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewResource])]
    [CmdletBinding(DefaultParameterSetName = 'Create', PositionalBinding = $false, SupportsShouldProcess, ConfirmImpact = 'High')]
    param(
        [Parameter(Mandatory)]
        [Alias('SovereignViewName')]
        [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9-]*$')]
        [string]$Name,

        [Parameter(Mandatory)]
        [ValidatePattern('^[^/\\?#]+$')]
        [string]$ResourceGroupName,

        [Parameter(Mandatory)]
        [ValidateNotNullOrEmpty()]
        [string]$Location,

        [Parameter(Mandatory)]
        [guid]$SubscriptionId,

        [guid[]]$ScopeSubscriptionId = @(),

        [ValidatePattern('^[a-zA-Z0-9_.()-]{1,90}$')]
        [string[]]$ScopeManagementGroupId = @(),

        [Parameter(Mandatory)]
        [ValidateNotNullOrEmpty()]
        [hashtable[]]$PolicyInitiative,

        [switch]$CreatePolicyAssignment,

        [Parameter(Mandatory)]
        [ValidateNotNullOrEmpty()]
        [string[]]$ParameterAllowedLocation,

        [ValidateSet('ResourceOnly', 'Residency360')]
        [string]$DataResidencyResourceEvaluationScope = 'ResourceOnly',

        [switch]$EnableSystemAssignedIdentity = $true,

        [switch]$IsWorkload,

        [string]$RegulatoryDocumentName,

        [hashtable]$Tag,

        [ValidateRange(1, 3600)]
        [int]$RegistrationTimeout = 600,

        [switch]$NoWait,

        [Alias('AzureRMContext', 'AzureCredential')]
        [psobject]$DefaultProfile,

        [Parameter(DontShow)]
        [switch]$Break,

        [Parameter(DontShow)]
        [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.SendAsyncStep[]]$HttpPipelineAppend,

        [Parameter(DontShow)]
        [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.SendAsyncStep[]]$HttpPipelinePrepend,

        [Parameter(DontShow)]
        [uri]$Proxy,

        [Parameter(DontShow)]
        [pscredential]$ProxyCredential,

        [Parameter(DontShow)]
        [switch]$ProxyUseDefaultCredentials
    )

    $ErrorActionPreference = 'Stop'
    foreach ($initiative in $PolicyInitiative) {
        if ($initiative.ContainsKey('PolicyAssignmentIds')) {
            if ($null -eq $initiative.PolicyAssignmentIds -or @($initiative.PolicyAssignmentIds).Count -eq 0) {
                throw 'PolicyAssignmentIds must contain at least one dedicated policy assignment resource ID.'
            }
            if ($initiative.ContainsKey('AssignmentParameters')) {
                throw 'Do not supply AssignmentParameters with existing PolicyAssignmentIds.'
            }
        }
        elseif (-not $CreatePolicyAssignment) {
            throw 'Supply PolicyAssignmentIds for each initiative or opt in to creating assignments with -CreatePolicyAssignment.'
        }
    }

    $context = Get-AzContext -ErrorAction Stop
    if (-not $context.Account -or -not $context.Tenant.Id -or -not $context.Subscription.Id) {
        throw 'Sign in with Connect-AzAccount and select the deployment subscription before creating a Sovereign View.'
    }
    if ($context.Subscription.Id -ne $SubscriptionId.ToString()) {
        throw 'SubscriptionId must match the active Azure context. Select the deployment subscription before calling this command.'
    }
    if ($PSBoundParameters.ContainsKey('DefaultProfile')) {
        $profileContext = Get-AzContext -DefaultProfile $DefaultProfile -ErrorAction Stop
        if ($profileContext.Subscription.Id -ne $context.Subscription.Id -or
            $profileContext.Tenant.Id -ne $context.Tenant.Id -or
            $profileContext.Account.Id -ne $context.Account.Id -or
            $profileContext.Environment.Name -ne $context.Environment.Name) {
            throw 'DefaultProfile must match the active context because the generated create cmdlet uses that context.'
        }
    }
    if ($ScopeSubscriptionId.Count + $ScopeManagementGroupId.Count -eq 0) {
        throw 'Specify at least one evaluation subscription or management group.'
    }
    $Location = $Location.Replace(' ', '').ToLowerInvariant()
    $allowedLocations = @($ParameterAllowedLocation | ForEach-Object {
        if ([string]::IsNullOrWhiteSpace($_)) { throw 'Allowed locations must not be empty.' }
        $_.Replace(' ', '').ToLowerInvariant()
    })
    if (@($allowedLocations | Select-Object -Unique).Count -ne $allowedLocations.Count) {
        throw 'Allowed locations must not contain duplicates.'
    }

    $viewId = "/subscriptions/$SubscriptionId/resourceGroups/$ResourceGroupName/providers/Microsoft.Sovereign/sovereignViews/$Name"
    $arm = @{ DefaultProfile = $context }
    $null = Invoke-AzSovereignArmRequest @arm -Path "/subscriptions/$SubscriptionId/resourceGroups/$ResourceGroupName`?api-version=2021-04-01"
    $existingView = Invoke-AzSovereignArmRequest @arm -Path "$viewId`?api-version=2026-10-31-preview" -ExpectedStatusCode 200, 404
    if ($existingView.StatusCode -ne 404) {
        throw "Sovereign View '$viewId' already exists. This wrapper does not update existing views."
    }

    $availability = & {
        # This POST is read-only and must run even when the caller uses -WhatIf.
        $WhatIfPreference = $false
        (Invoke-AzSovereignArmRequest @arm -Method POST `
            -Path "/subscriptions/$SubscriptionId/providers/Microsoft.Sovereign/locations/$([uri]::EscapeDataString($Location))/checkNameAvailability?api-version=2026-10-31-preview" `
            -Body @{ name = $Name; type = 'Microsoft.Sovereign/sovereignViews' }).Body
    }
    if ($availability.nameAvailable -isnot [bool]) {
        throw "The name availability check for Sovereign View '$Name' did not return a valid nameAvailable value."
    }
    if (-not $availability.nameAvailable) {
        throw "Sovereign View name '$Name' is not available. $($availability.reason) $($availability.message)".TrimEnd()
    }

    $scopes = @()
    $subscriptions = @()
    $managementGroups = @()
    foreach ($id in $ScopeManagementGroupId) {
        $scopeId = "/providers/Microsoft.Management/managementGroups/$id"
        $group = (Invoke-AzSovereignArmRequest @arm -Path "$scopeId`?api-version=2020-05-01").Body
        if ($group.properties.tenantId -ne $context.Tenant.Id) {
            throw "Management group '$id' does not belong to the active tenant."
        }
        $scopes += $scopeId
        $managementGroups += @{ Id = $scopeId; Name = $group.properties.displayName }
    }
    foreach ($id in $ScopeSubscriptionId) {
        $scopeId = "/subscriptions/$id"
        $subscription = (Invoke-AzSovereignArmRequest @arm -Path "$scopeId`?api-version=2022-12-01").Body
        if ($subscription.tenantId -ne $context.Tenant.Id) {
            throw "Subscription '$id' does not belong to the active tenant."
        }
        $scopes += $scopeId
        $subscriptions += @{ Id = $id.ToString(); Name = $subscription.displayName }
    }
    if (@($scopes | Select-Object -Unique).Count -ne $scopes.Count) {
        throw 'Evaluation scopes must not contain duplicates.'
    }

    $policyAssignmentApiVersion = '2024-04-01'
    $assignmentPlan = @()
    $createInitiatives = @()
    $seenInitiatives = @{}
    $hasResidency = $false
    $hasResidency360 = $false
    foreach ($initiative in $PolicyInitiative) {
        foreach ($key in $initiative.Keys) {
            if ($key -notin @('PolicyInitiativeId', 'Dimension', 'PolicyVersion', 'AssignmentParameters', 'PolicyAssignmentIds')) {
                throw "Unsupported initiative property '$key'."
            }
        }
        $definitionId = [string]$initiative.PolicyInitiativeId
        if ($definitionId -notmatch '^(?:/subscriptions/[0-9a-f-]{36}|/providers/Microsoft.Management/managementGroups/[a-z0-9_.()-]+)?/providers/Microsoft.Authorization/policySetDefinitions/([0-9a-f-]{36})$') {
            throw "Invalid policy initiative resource ID '$definitionId'."
        }
        $initiativeGuid = $Matches[1]
        if ($seenInitiatives.ContainsKey($definitionId)) {
            throw "Duplicate policy initiative '$definitionId'."
        }
        $seenInitiatives[$definitionId] = $true
        if ([string]::IsNullOrWhiteSpace($initiative.Dimension) -or
            $initiative.PolicyVersion -cnotmatch '^(?<major>[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?<preview>-preview)?$') {
            throw "Initiative '$definitionId' requires Dimension and a concrete PolicyVersion with a major version greater than zero, such as 1.1.0-preview."
        }
        # Match the service's assignment reference convention; retain the concrete version on the view.
        $assignmentDefinitionVersion = "$($Matches.major).*.*$($Matches.preview)"
        if ($initiativeGuid -in @('bebfcba2-e789-4da6-9043-726ef3a00d02', '35877bcb-9bd2-49fc-8a00-4614b3a0e73a')) {
            if ($initiative.Dimension -cne 'DataResidency') {
                throw "Initiative '$definitionId' must use the DataResidency dimension."
            }
            if ($initiativeGuid -eq 'bebfcba2-e789-4da6-9043-726ef3a00d02') { $hasResidency = $true }
            else { $hasResidency360 = $true }
        }
        $createInitiative = @{
            PolicyInitiativeId = $definitionId
            Dimension = $initiative.Dimension
            PolicyVersion = $initiative.PolicyVersion
        }
        $createInitiatives += $createInitiative
        if ($initiative.ContainsKey('PolicyAssignmentIds')) {
            $assignmentIds = @($initiative.PolicyAssignmentIds)
            $assignmentScopes = @{}
            foreach ($assignmentId in $assignmentIds) {
                if ($assignmentId -isnot [string] -or $assignmentId -notmatch '\A(?<scope>.+)/providers/Microsoft\.Authorization/policyAssignments/(?!\.{1,2}\z)[^/\\?#%\s]+\z') {
                    throw "Invalid policy assignment resource ID '$assignmentId' for initiative '$definitionId'."
                }
                $assignmentScope = $Matches.scope
                if ($assignmentScope -notin $scopes -or $assignmentScopes.ContainsKey($assignmentScope)) {
                    throw "Supply exactly one policy assignment for initiative '$definitionId' at each selected evaluation scope. Invalid or duplicate scope: '$assignmentScope'."
                }
                $assignmentScopes[$assignmentScope] = $true
            }
            if ($assignmentScopes.Count -ne $scopes.Count) {
                throw "Supply exactly one policy assignment for initiative '$definitionId' at each selected evaluation scope."
            }
            foreach ($assignmentId in $assignmentIds) {
                $assignment = (Invoke-AzSovereignArmRequest @arm -Path "${assignmentId}?api-version=$policyAssignmentApiVersion").Body
                if ($assignment.properties.policyDefinitionId -ne $definitionId) {
                    throw "Policy assignment '$assignmentId' does not reference initiative '$definitionId'."
                }
            }
            $createInitiative.PolicyAssignmentId = $assignmentIds
            continue
        }

        $parameters = @{}
        if ($initiative.ContainsKey('AssignmentParameters')) {
            if ($initiative.AssignmentParameters -isnot [hashtable]) {
                throw "AssignmentParameters for '$definitionId' must be a hashtable of parameter value objects."
            }
            $parameters = $initiative.AssignmentParameters
        }
        $definition = (Invoke-AzSovereignArmRequest @arm -Path "$definitionId/versions/$($initiative.PolicyVersion)?api-version=2023-04-01").Body
        if (-not $definition.properties.policyDefinitions) {
            throw "Policy initiative '$definitionId' returned no policy definitions."
        }
        $parameterDefinitions = $definition.properties.parameters
        foreach ($key in $parameters.Keys) {
            if (-not $parameterDefinitions.PSObject.Properties[$key]) {
                throw "Unknown assignment parameter '$key' for '$definitionId'."
            }
            if ($parameters[$key] -isnot [hashtable] -or -not $parameters[$key].ContainsKey('value')) {
                throw "Assignment parameter '$key' must be a hashtable containing value."
            }
        }
        foreach ($parameter in $parameterDefinitions.PSObject.Properties) {
            if (-not $parameters.ContainsKey($parameter.Name) -and -not $parameter.Value.PSObject.Properties['defaultValue']) {
                throw "Missing required assignment parameter '$($parameter.Name)' for '$definitionId'."
            }
        }
        if ($initiativeGuid -in @('bebfcba2-e789-4da6-9043-726ef3a00d02', '35877bcb-9bd2-49fc-8a00-4614b3a0e73a')) {
            $locationParameters = @($parameters.Keys | Where-Object { $_ -in @('allowedLocations', 'listOfAllowedLocations', 'effect_allowedLocations') })
            if ($locationParameters.Count -eq 0) {
                throw "Data Residency initiative '$definitionId' must explicitly supply its allowed-locations assignment parameter."
            }
            foreach ($key in $locationParameters) {
                $values = @($parameters[$key].value)
                if ($values.Count -eq 0 -or @($values | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count -gt 0) {
                    throw "Assignment parameter '$key' must contain non-empty location strings."
                }
                $normalized = @($values | ForEach-Object { $_.Replace(' ', '').ToLowerInvariant() } | Select-Object -Unique)
                if (@(Compare-Object $allowedLocations $normalized).Count -ne 0) {
                    throw "Assignment parameter '$key' must match ParameterAllowedLocation."
                }
            }
        }

        $assignmentIds = @()
        foreach ($scope in $scopes) {
            $hash = [System.Security.Cryptography.SHA256]::Create()
            try {
                $bytes = [System.Text.Encoding]::UTF8.GetBytes("$viewId|$scope|$definitionId".ToLowerInvariant())
                $suffix = ([System.BitConverter]::ToString($hash.ComputeHash($bytes))).Replace('-', '').Substring(0, 22).ToLowerInvariant()
            }
            finally { $hash.Dispose() }
            $assignmentId = "$scope/providers/Microsoft.Authorization/policyAssignments/sv$suffix"
            $existingAssignment = Invoke-AzSovereignArmRequest @arm -Path "${assignmentId}?api-version=$policyAssignmentApiVersion" -ExpectedStatusCode 200, 404
            if ($existingAssignment.StatusCode -ne 404) {
                throw "Assignment '$assignmentId' already exists. Inspect it and any previous create attempt; the wrapper will not reuse or overwrite it."
            }
            $body = @{
                properties = @{
                    displayName = "$Name - $($initiative.Dimension)"
                    description = "Dedicated assignment for Sovereign View $viewId. The service may delete this assignment with the view."
                    policyDefinitionId = $definitionId
                    definitionVersion = $assignmentDefinitionVersion
                    enforcementMode = 'DoNotEnforce'
                    parameters = $parameters
                    metadata = @{ sovereignViewId = $viewId }
                }
            }
            if ($initiativeGuid -eq 'f1fe6a81-eee9-47b8-9f7f-80685141209e') {
                if ([string]::IsNullOrWhiteSpace($Location) -or $Location -eq 'global') {
                    throw 'The Encryption-in-Transit initiative requires a non-global location for its policy-assignment identity.'
                }
                $body.identity = @{ type = 'SystemAssigned' }
                $body.location = $Location
            }
            $assignmentPlan += @{ Id = $assignmentId; Body = $body }
            $assignmentIds += $assignmentId
        }
        $createInitiative.PolicyAssignmentId = $assignmentIds
    }
    if (-not $hasResidency) {
        throw 'Creating a Sovereign View with this cmdlet requires the baseline DataResidency policy initiative. In -PolicyInitiative, include an entry with PolicyInitiativeId set to /providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02 and Dimension set to DataResidency.'
    }
    if ($DataResidencyResourceEvaluationScope -eq 'Residency360' -and -not $hasResidency360) {
        throw 'Residency360 requires both baseline DataResidency and R360 (35877bcb-9bd2-49fc-8a00-4614b3a0e73a) initiatives.'
    }

    $registrationSubscriptions = @(@($SubscriptionId.ToString()) + @($ScopeSubscriptionId | ForEach-Object { $_.ToString() }) | Select-Object -Unique)
    $registrationPlan = @()
    foreach ($id in $registrationSubscriptions) {
        $path = "/subscriptions/$id/providers/Microsoft.Sovereign"
        $provider = (Invoke-AzSovereignArmRequest @arm -Path "$path`?api-version=2021-04-01").Body
        if ($provider.registrationState -ne 'Registered') {
            $registrationPlan += $path
        }
    }
    $action = "Register Microsoft.Sovereign at management groups [$($ScopeManagementGroupId -join ', ')] and subscriptions [$($registrationSubscriptions -join ', ')]"
    if ($assignmentPlan.Count -gt 0) {
        $action += "; create dedicated DoNotEnforce policy assignments [$($assignmentPlan.Id -join ', ')]"
    }
    $action += "; create Sovereign View. Referenced assignments may be deleted by the service on create failure or view deletion"
    if (-not $PSCmdlet.ShouldProcess($viewId, $action)) { return }

    $createdAssignmentIds = @()
    try {
        foreach ($id in $ScopeManagementGroupId) {
            $null = Invoke-AzSovereignArmRequest @arm -Method POST -Path "/providers/Microsoft.Management/managementGroups/$id/providers/Microsoft.Sovereign/register?api-version=2021-04-01"
            Write-Verbose "Management-group registration completed with HTTP 200 for '$id'. Descendant subscriptions are not implicitly registered by this wrapper."
        }
        foreach ($path in $registrationPlan) {
            $null = Invoke-AzSovereignArmRequest @arm -Method POST -Path "$path/register?api-version=2021-04-01" -ExpectedStatusCode 200, 202
            $timer = [System.Diagnostics.Stopwatch]::StartNew()
            do {
                $provider = (Invoke-AzSovereignArmRequest @arm -Path "$path`?api-version=2021-04-01").Body
                if ($provider.registrationState -eq 'Registered') { break }
                if ($timer.Elapsed.TotalSeconds -ge $RegistrationTimeout) {
                    throw "Timed out waiting for '$path' registration. State: '$($provider.registrationState)'. No assignments or view have been created."
                }
                Start-Sleep -Milliseconds ([int][Math]::Min(5000, [Math]::Max(1, ($RegistrationTimeout - $timer.Elapsed.TotalSeconds) * 1000)))
            } while ($true)
        }
        foreach ($assignment in $assignmentPlan) {
            $assignmentPath = "$($assignment.Id)?api-version=$policyAssignmentApiVersion"
            $null = Invoke-AzSovereignArmRequest @arm -Method PUT -Path $assignmentPath -Body $assignment.Body -ExpectedStatusCode 200, 201
            $createdAssignmentIds += $assignment.Id
            Write-Verbose "Created dedicated policy assignment '$($assignment.Id)'."
            $timer = [System.Diagnostics.Stopwatch]::StartNew()
            do {
                $visible = Invoke-AzSovereignArmRequest @arm -Path $assignmentPath -ExpectedStatusCode 200, 404
                if ($visible.StatusCode -eq 200) {
                    if ($visible.Body.properties.policyDefinitionId -ne $assignment.Body.properties.policyDefinitionId) {
                        throw "Policy assignment '$($assignment.Id)' does not reference the expected initiative."
                    }
                    break
                }
                if ($timer.Elapsed.TotalSeconds -ge $RegistrationTimeout) {
                    throw "Timed out waiting for policy assignment '$($assignment.Id)' to become readable. The view create operation was not called."
                }
                Start-Sleep -Milliseconds ([int][Math]::Min(5000, [Math]::Max(1, ($RegistrationTimeout - $timer.Elapsed.TotalSeconds) * 1000)))
            } while ($true)
        }

        $create = @{
            ResourceGroupName = $ResourceGroupName
            SovereignViewName = $Name
            SubscriptionId = $SubscriptionId.ToString()
            Location = $Location
            ScopeSubscription = $subscriptions
            ScopeManagementGroup = $managementGroups
            PolicyInitiative = $createInitiatives
            ParameterAllowedLocation = $allowedLocations
            DataResidencyResourceEvaluationScope = $DataResidencyResourceEvaluationScope
            EnableSystemAssignedIdentity = $EnableSystemAssignedIdentity
            IsWorkload = $IsWorkload
            ErrorAction = 'Stop'
            Confirm = $false
        }
        # The generated LRO handler checks whether NoWait is bound, not its value.
        if ($NoWait.IsPresent) { $create.NoWait = $true }
        foreach ($key in @('RegulatoryDocumentName', 'Tag', 'Break', 'HttpPipelineAppend', 'HttpPipelinePrepend', 'Proxy', 'ProxyCredential', 'ProxyUseDefaultCredentials')) {
            if ($PSBoundParameters.ContainsKey($key)) { $create[$key] = $PSBoundParameters[$key] }
        }
        Az.Sovereign.private\New-AzSovereignViewOperation_CreateExpanded @create
    }
    catch {
        Write-Warning "Sovereign View orchestration failed. Provider registrations are retained. Successfully written assignments: [$($createdAssignmentIds -join ', ')]. Planned assignments to inspect (including any ambiguous failed write): [$($assignmentPlan.Id -join ', ')]. No client rollback was attempted; the service may already have removed assignments. Inspect the view and assignments before retrying."
        throw
    }
}
