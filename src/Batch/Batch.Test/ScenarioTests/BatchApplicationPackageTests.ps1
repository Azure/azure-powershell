# ----------------------------------------------------------------------------------
#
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

<#
.SYNOPSIS
The HTTP status of the service's answer in an error: that of its first inner error with an ARM answer
(Response.StatusCode) or a Batch or storage answer (RequestInformation.HttpStatusCode), or "(none)".
#>
function Get-ServiceStatus
{
    param([System.Management.Automation.ErrorRecord] $errorRecord)

    for ($e = $errorRecord.Exception; $null -ne $e; $e = $e.InnerException)
    {
        if ($null -ne $e.Response.StatusCode)
        {
            return [int]$e.Response.StatusCode
        }

        if ($e.RequestInformation.HttpStatusCode -gt 0)
        {
            return [int]$e.RequestInformation.HttpStatusCode
        }
    }

    return "(none)"
}

<#
.SYNOPSIS
What a failed call of these tests gives. In any mode but playback (Record and None send the request to the service): only
the call, the error type and the HTTP status, because the service's error text and error code can repeat the package's
upload URL or part of its signature. In playback, where the recordings have "Sanitized" instead of the URL: the caught
error, unchanged, because its text, for example about a request the recording doesn't have, is what's needed to find the
problem.
#>
function Get-SafeFailure
{
    param([System.Management.Automation.ErrorRecord] $errorRecord, [string] $call)

    if ([Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -eq [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Playback)
    {
        return $errorRecord
    }

    return "$call failed with $($errorRecord.Exception.GetType().Name): HTTP status $(Get-ServiceStatus $errorRecord)."
}

<#
.SYNOPSIS
Runs a New-AzBatchApplicationPackage call and returns its result. The service's responses to that call have the
package's upload URL, with a SAS. The test framework turns on the debug stream, where Azure PowerShell writes each
response with its body, and prints that stream and the error when a test fails, so each call has -Debug:$false and
-ErrorAction Stop. If the call fails, this throws what Get-SafeFailure gives.
#>
function Invoke-WithoutSasInError
{
    param([scriptblock] $packageCall)

    try
    {
        & $packageCall
    }
    catch
    {
        # In playback, the caught error itself.
        if ([Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -eq [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Playback)
        {
            throw
        }

        throw (Get-SafeFailure $_ "New-AzBatchApplicationPackage")
    }
}

<#
.SYNOPSIS
Runs each clean-up step, also after one fails, and returns the failure to throw: the given one, which the test already
has, or else the first failure of a step. What isn't there (HTTP status 404) counts as deleted. The failure of a step
with Guarded set, a package or application delete, is what Get-SafeFailure gives: its error can repeat the service's text
too.
#>
function Invoke-CleanUp
{
    param($failure, [hashtable[]] $steps)

    foreach ($step in $steps)
    {
        try
        {
            & $step.Run | Out-Null
        }
        catch
        {
            if ($null -eq $failure -and (Get-ServiceStatus $_) -ne 404)
            {
                if ($step.Guarded)
                {
                    $failure = Get-SafeFailure $_ $step.Call
                }
                else
                {
                    $failure = $_
                }
            }
        }
    }

    return $failure
}

<#
.SYNOPSIS
Tests uploading an application package.
#>
function Test-UploadApplicationPackage
{
    param([string] $applicationName, [string] $applicationVersion, [string]$filePath)

    # Setup
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $addAppPack = Invoke-WithoutSasInError { New-AzBatchApplicationPackage -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -Format "zip" -FilePath $filePath -ErrorAction Stop -Debug:$false }
    $subId = $context.Subscription
    $resourceGroup = $context.ResourceGroupName
    $batchAccountName = $context.AccountName

    Assert-AreEqual "/subscriptions/$subId/resourceGroups/$resourceGroup/providers/Microsoft.Batch/batchAccounts/$batchAccountName/applications/$applicationName/versions/$applicationVersion" $addAppPack.Id
    Assert-AreEqual $applicationVersion $addAppPack.Name
}

<#
.SYNOPSIS
Tests uploading an application package.
#>
function Test-UploadApplicationPackageActivateOnly
{
    param([string] $applicationName, [string] $applicationVersion, [string]$filePath)

    # Setup
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $addAppPack = Invoke-WithoutSasInError { New-AzBatchApplicationPackage -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -Format "zip" -ActivateOnly -ErrorAction Stop -Debug:$false }
    $subId = $context.Subscription
    $resourceGroup = $context.ResourceGroupName
    $batchAccountName = $context.AccountName

    Assert-AreEqual "/subscriptions/$subId/resourceGroups/$resourceGroup/providers/Microsoft.Batch/batchAccounts/$batchAccountName/applications/$applicationName/versions/$applicationVersion" $addAppPack.Id
    Assert-AreEqual $applicationVersion $addAppPack.Name
}

<#
.SYNOPSIS
Tests can update an application settings
#>
function Test-UpdateApplicationPackage
{
    param([string] $applicationName, [string] $applicationVersion, [string]$filePath)

    # Setup
    $newDisplayName = "application-display-name"
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $beforeUpdateApp = Get-AzBatchApplication -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName

    $addAppPack = Invoke-WithoutSasInError { New-AzBatchApplicationPackage -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -Format "zip" -ActivateOnly -ErrorAction Stop -Debug:$false }
    Set-AzBatchApplication -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName -displayName $newDisplayName -defaultVersion $applicationVersion

    $afterUpdateApp = Get-AzBatchApplication -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName

    Assert-AreEqual $afterUpdateApp.DefaultVersion $applicationVersion
    Assert-AreNotEqual $afterUpdateApp.DefaultVersion $beforeUpdateApp.DefaultVersion
    Assert-AreEqual $afterUpdateApp.AllowUpdates $true
}

<#
.SYNOPSIS
Tests create pool with an application package.
#>
function Test-CreatePoolWithApplicationPackage
{
    param([string] $applicationName, [string] $applicationVersion, [string] $poolId, [string]$filePath)

    # Setup
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $failure = $null
    try
    {
        $addAppPack = Invoke-WithoutSasInError { New-AzBatchApplicationPackage -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -Format "zip" -ActivateOnly -ErrorAction Stop -Debug:$false }

        Assert-AreEqual $applicationVersion $addAppPack.Name

        $apr1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSApplicationPackageReference
        $apr1.ApplicationId = $applicationName
        $apr1.Version = $applicationVersion
        $apr = [Microsoft.Azure.Commands.Batch.Models.PSApplicationPackageReference[]]$apr1

        # Create a pool with application package reference
        $vmSize = "standard_d2ds_v5"
        $publisher = "canonical"
        $offer = "ubuntu-24_04-lts"
        $osSKU = "server"
        $nodeAgent = "batch.node.ubuntu 24.04"
        $imageRef = New-Object Microsoft.Azure.Commands.Batch.Models.PSImageReference -ArgumentList @($offer, $publisher, $osSKU)
        $iaasConfiguration = New-Object Microsoft.Azure.Commands.Batch.Models.PSVirtualMachineConfiguration -ArgumentList @($imageRef, $nodeAgent)
        New-AzBatchPool -Id $poolId -VirtualMachineSize $vmSize -TargetDedicated 0 -TargetLowPriorityComputeNodes 0 -VirtualMachineConfiguration $iaasConfiguration -BatchContext $context -ApplicationPackageReferences $apr
    }
    catch
    {
        $failure = $_
    }

    # The deletes of the package and the application stay out of the debug stream too.
    $failure = Invoke-CleanUp $failure @(
        @{ Call = "Remove-AzBatchApplicationPackage"; Guarded = $true; Run = { Remove-AzBatchApplicationPackage -AccountName $context.AccountName -ApplicationName $applicationName -ResourceGroupName $context.ResourceGroupName -ApplicationVersion $applicationVersion -ErrorAction Stop -Debug:$false } }
        @{ Call = "Remove-AzBatchApplication"; Guarded = $true; Run = { Remove-AzBatchApplication  -AccountName $context.AccountName -ApplicationName $applicationName -ResourceGroupName $context.ResourceGroupName -ErrorAction Stop -Debug:$false } }
        @{ Call = "Remove-AzBatchPool"; Guarded = $false; Run = { Remove-AzBatchPool -Id $poolId -Force -BatchContext $context -ErrorAction Stop } }
    )
    if ($null -ne $failure)
    {
        throw $failure
    }
}

<#
.SYNOPSIS
Tests update pool with an application package.
#>
function Test-UpdatePoolWithApplicationPackage
{
    param([string] $applicationName, [string] $applicationVersion, [string] $poolId, [string]$filePath)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $addAppPack = Invoke-WithoutSasInError { New-AzBatchApplicationPackage -ResourceGroupName $context.ResourceGroupName -AccountName $context.AccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -Format "zip" -ActivateOnly -ErrorAction Stop -Debug:$false }

    Assert-AreEqual $applicationVersion $addAppPack.Name

    $getPool = Get-AzBatchPool -Id $poolId -BatchContext $context

    # update pool with application package references
    $apr1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSApplicationPackageReference
    $apr1.ApplicationId = $applicationName
    $apr1.Version = $applicationVersion
    $apr = [Microsoft.Azure.Commands.Batch.Models.PSApplicationPackageReference[]]$apr1

    $getPool.ApplicationPackageReferences = $apr
    $getPool | Set-AzBatchPool -BatchContext $context

    $getPoolWithAPR = get-AzBatchPool -Id $poolId -BatchContext $context
    # pool has application package references
    Assert-AreNotEqual $getPoolWithAPR.ApplicationPackageReferences $null
}

<#
.SYNOPSIS
Tests getting an application package, and all the packages of an application.
#>
function Test-GetApplicationPackage
{
    param([string] $applicationName, [string] $applicationVersion)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
    $subId = $context.Subscription
    $resourceGroup = $context.ResourceGroupName
    $batchAccountName = $context.AccountName

    # What a failed call below gives. Outside playback the calls go to the service (recorded or not), and any text from
    # the service, its error code too, can repeat the package's storage URL or its signature: the failure then has only
    # the call, the error type and the HTTP status, and not the caught error or its inner exception. In playback it's the
    # caught error, unchanged: the recording has a placeholder for the URL, and its error (for example a request that
    # isn't in the recording) is the one to see.
    function SafeFailure([System.Management.Automation.ErrorRecord]$errorRecord, [string]$call)
    {
        if ([Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -ne [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Playback)
        {
            # The management SDK's CloudException, which can be the inner exception of the caught one, has the status
            # (Response.StatusCode).
            $cloudError = $errorRecord.Exception
            while ($null -ne $cloudError -and -not ($cloudError.PSObject.Properties['Response'] -and $cloudError.PSObject.Properties['Body']))
            {
                $cloudError = $cloudError.InnerException
            }
            $status = "(none)"
            if ($null -ne $cloudError -and $null -ne $cloudError.Response.StatusCode)
            {
                $status = [int]$cloudError.Response.StatusCode
            }
            return "$call failed with $($errorRecord.Exception.GetType().Name): HTTP status $status."
        }
        return $errorRecord
    }

    $failure = $null
    try
    {
        # The answers to these calls carry the package's storage URL, with a SAS that allows writing. The test framework
        # turns on the debug stream, where Azure PowerShell writes each request and response with its body, and prints it
        # and the error when a test fails: -Debug:$false keeps these calls out of the debug stream. The packages stay in
        # variables, out of the output.
        $call = "New-AzBatchApplicationPackage"
        $addAppPack = New-AzBatchApplicationPackage -ResourceGroupName $resourceGroup -AccountName $batchAccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -Format "zip" -ActivateOnly -ErrorAction Stop -Debug:$false
        $call = "Get-AzBatchApplicationPackage"
        $appPack = Get-AzBatchApplicationPackage -ResourceGroupName $resourceGroup -AccountName $batchAccountName -ApplicationName $applicationName -ApplicationVersion $applicationVersion -ErrorAction Stop -Debug:$false
        # Without a version, all the packages of the application
        $appPacks = @(Get-AzBatchApplicationPackage -ResourceGroupName $resourceGroup -AccountName $batchAccountName -ApplicationName $applicationName -ErrorAction Stop -Debug:$false)
        $call = $null

        # A failed check names the field, not the value that the service gave.
        Assert-AreEqual $applicationVersion $addAppPack.Name "The activated package's Name isn't the version."

        Assert-AreEqual "/subscriptions/$subId/resourceGroups/$resourceGroup/providers/Microsoft.Batch/batchAccounts/$batchAccountName/applications/$applicationName/versions/$applicationVersion" $appPack.Id "The package's Id isn't the expected one."
        Assert-AreEqual $applicationVersion $appPack.Name "The package's Name isn't the version."
        Assert-AreEqual 'Active' $appPack.State "The package's State isn't Active."
        Assert-AreEqual 'zip' $appPack.Format "The package's Format isn't zip."

        Assert-AreEqual 1 $appPacks.Count "The application doesn't have 1 package."
        Assert-AreEqual $applicationVersion $appPacks[0].Name "The listed package's Name isn't the version."
        Assert-AreEqual 'Active' $appPacks[0].State "The listed package's State isn't Active."
    }
    catch
    {
        # A failed assertion has only the test's own text.
        if ($call)
        {
            $failure = SafeFailure $_ $call
        }
        else
        {
            $failure = $_
        }
    }

    # Both deletes run, each on its own, and a package or application that isn't there counts as deleted. The first
    # failure is the one thrown.
    $deletes = [ordered]@{
        "Remove-AzBatchApplicationPackage" = { Remove-AzBatchApplicationPackage -AccountName $batchAccountName -ApplicationName $applicationName -ResourceGroupName $resourceGroup -ApplicationVersion $applicationVersion -ErrorAction Stop -Debug:$false }
        "Remove-AzBatchApplication" = { Remove-AzBatchApplication -AccountName $batchAccountName -ApplicationName $applicationName -ResourceGroupName $resourceGroup -ErrorAction Stop -Debug:$false }
    }
    foreach ($call in $deletes.Keys)
    {
        try
        {
            & $deletes[$call]
        }
        catch
        {
            if ($null -eq $failure -and -not (Test-NotFound $_))
            {
                $failure = SafeFailure $_ $call
            }
        }
    }

    if ($null -ne $failure)
    {
        throw $failure
    }
}
