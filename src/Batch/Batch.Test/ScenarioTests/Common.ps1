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

function Compute-TestTimeout($seconds)
{
    if ([Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -eq [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Playback)
    {
        # Timeout of 3 hours, to deal with long delays in recording framework
        return 60 * 24 * 3
    }
    else
    {
        return $seconds
    }
}

<#
.SYNOPSIS
Gets a Batch account name for testing.
#>
function Get-BatchAccountName
{
    return getAssetName
}

<#
.SYNOPSIS
Gets a resource group name for testing.
#>
function Get-ResourceGroupName
{
    return getAssetName
}

<#
.SYNOPSIS
Gets the location for the Batch account provider. Default to West US if none found.
#>
function Get-BatchAccountProviderLocation($index)
{
    if ([Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -ne [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Playback)
    {
        $namespace = "Microsoft.Batch"
        $type = "batchAccounts"
        $r = Get-AzResourceProvider -ProviderNamespace $namespace | where {$_.ResourceTypes[0].ResourceTypeName -eq $type}
        $location = $r.Locations

        if ($location -eq $null)
        {
            return "westus2"
        }
        else
        {
            if ($index -eq $null)
            {
                return "westus2"
            }
            else
            {
                return $location[$index]
            }
        }
    }

    return "westus2"
}

<#
.SYNOPSIS
Fails if the service already has something with the ID, so that a test doesn't use or delete what it didn't create.
$found is what a list call filtered on the ID returned. The check doesn't keep the ID for the test: see New-TestResource.
#>
function Assert-IdIsFree
{
    param([string]$kind, [string]$id, $found)

    if ($null -ne $found)
    {
        throw "A $kind with the ID '$id' is already there, so the test stops before creating anything. Delete it, or wait until it is deleted, and run the test again."
    }
}

<#
.SYNOPSIS
The HTTP status of the service's answer in an error, or $null if the error has no answer of the service.
#>
function Get-HttpStatus
{
    param([System.Management.Automation.ErrorRecord]$errorRecord)

    for ($exception = $errorRecord.Exception; $null -ne $exception; $exception = $exception.InnerException)
    {
        # A Batch service error has RequestInformation, a Resource Manager error Response.
        if ($exception.PSObject.Properties['RequestInformation'] -and $null -ne $exception.RequestInformation.HttpStatusCode)
        {
            return [int]$exception.RequestInformation.HttpStatusCode
        }
        if ($exception.PSObject.Properties['Response'] -and $null -ne $exception.Response.StatusCode)
        {
            return [int]$exception.Response.StatusCode
        }
    }
    return $null
}

<#
.SYNOPSIS
Tells whether an error is the service's answer that what the call asked for isn't there (HTTP status 404).
#>
function Test-NotFound
{
    param([System.Management.Automation.ErrorRecord]$errorRecord)

    return (Get-HttpStatus $errorRecord) -eq 404
}

<#
.SYNOPSIS
Runs the create of a resource with the ID, and adds the ID to $created if the clean-up must delete what has it: when
the create works, and when it fails in a way that leaves open whether the service made it (no answer of the service, as
after a timeout or a lost answer, or a server error, HTTP status 5xx). A conflict (HTTP status 409, for example
PoolExists or JobExists) means that what has the ID isn't the test's: it stays out of $created, and the test fails with
a fixed message. After any other answer of the service (another 4xx status), there's nothing to delete.
#>
function New-TestResource
{
    param([System.Collections.Generic.HashSet[string]]$created, [string]$kind, [string]$id, [scriptblock]$create)

    try
    {
        & $create | Out-Null
    }
    catch
    {
        $status = Get-HttpStatus $_
        if ($status -eq 409)
        {
            throw "Creating the $kind '$id' got a conflict, so what has that ID isn't this test's. The test stops without deleting it."
        }
        if ($null -eq $status -or $status -ge 500)
        {
            $null = $created.Add($id)
        }
        throw
    }
    $null = $created.Add($id)
}

<#
.SYNOPSIS
Runs a delete. Something that isn't there counts as deleted.
#>
function Invoke-DeleteIgnoringNotFound
{
    param([scriptblock]$delete)

    try
    {
        & $delete
    }
    catch
    {
        if (-not (Test-NotFound $_))
        {
            throw
        }
    }
}