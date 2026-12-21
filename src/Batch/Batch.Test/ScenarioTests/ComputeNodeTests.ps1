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
Tests removing compute nodes from a pool
#>
function Test-RemoveComputeNodes
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # Remove nodes
    $computeNodes = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNodes[0].Id
    $computeNodeId2 = $computeNodes[1].Id
    Remove-AzBatchComputeNode -PoolId $poolId @($computeNodeId, $computeNodeId2) -Force -BatchContext $context

    # State transition isn't immediate. A removed node is leaving the pool, or already gone from the list.
    $removedIds = @($computeNodeId, $computeNodeId2)
    $select = "id,state"
    $computeNodes = Get-AzBatchComputeNode -PoolId $poolId -Select $select -BatchContext $context
    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 60
    $end = $start.AddSeconds($timeout)
    while ($true)
    {
        # The checks below filter by Id, so first check that every node in this response has one.
        foreach ($computeNode in $computeNodes)
        {
            Assert-NotNullOrEmpty $computeNode.Id "Get-AzBatchComputeNode returned a compute node without an Id"
        }

        if (@($computeNodes | Where-Object { $removedIds -contains $_.Id -and $_.State -ne 'LeavingPool' }).Count -eq 0)
        {
            break
        }

        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for compute nodes to enter LeavingPool state"
        }
        Start-TestSleep -Seconds 1
        $computeNodes = Get-AzBatchComputeNode -PoolId $poolId -Select $select -BatchContext $context
    }

    foreach ($computeNode in @($computeNodes | Where-Object { $removedIds -contains $_.Id }))
    {
        Assert-AreEqual 'LeavingPool' $computeNode.State
    }
}

<#
.SYNOPSIS
Tests rebooting and reimaging a compute node
#>
function Test-RebootAndReimageComputeNode
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $computeNodes = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNodes[0].Id
    $computeNodeId2 = $computeNodes[1].Id

    WaitForIdleComputeNode $context $poolId $computeNodeId
    WaitForIdleComputeNode $context $poolId $computeNodeId2

    $rebootOption = ([Microsoft.Azure.Batch.Common.ComputeNodeRebootOption]::Terminate)

    # Reboot a node
    Get-AzBatchComputeNode $poolId $computeNodeId -BatchContext $context | Restart-AzBatchComputeNode -RebootOption $rebootOption -BatchContext $context
    $computeNode = Get-AzBatchComputeNode -PoolId $poolId $computeNodeId -BatchContext $context
    Assert-AreEqual 'Rebooting' $computeNode.State
}

<#
.SYNOPSIS
Tests disabling and enabling compute node scheduling
#>
function Test-DisableAndEnableComputeNodeScheduling
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $computeNodes = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNodes[0].Id

    WaitForIdleComputeNode $context $poolId $computeNodeId

    $disableOption = ([Microsoft.Azure.Batch.Common.DisableComputeNodeSchedulingOption]::Terminate)
    Get-AzBatchComputeNode $poolId $computeNodeId -BatchContext $context | Disable-AzBatchComputeNodeScheduling -DisableSchedulingOption $disableOption -BatchContext $context

    $computeNode = Get-AzBatchComputeNode -PoolId $poolId $computeNodeId -Select "id,schedulingState" -BatchContext $context
    Assert-AreEqual 'Disabled' $computeNode.SchedulingState

    $computeNode | Enable-AzBatchComputeNodeScheduling -BatchContext $context

    $computeNode = Get-AzBatchComputeNode -PoolId $poolId $computeNodeId -Select "id,schedulingState" -BatchContext $context
    Assert-AreEqual 'Enabled' $computeNode.SchedulingState
}

<#
.SYNOPSIS
Tests getting remote login settings from compute node 
#>
function Test-GetRemoteLoginSettings
{
    param([string]$poolId)
    
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $computeNodes = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNodes[0].Id

    $remoteLoginSettings = Get-AzBatchComputeNode $poolId $computeNodeId -BatchContext $context | Get-AzBatchRemoteLoginSettings -BatchContext $context

    Assert-AreNotEqual $null $remoteLoginSettings.IPAddress
    Assert-AreNotEqual $null $remoteLoginSettings.Port
}

<#
.SYNOPSIS
Tests reimaging a compute node
#>
function Test-ReimageComputeNode
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $computeNode = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNode.Id
    WaitForIdleComputeNode $context $poolId $computeNodeId
    $before = Get-AzBatchComputeNode -PoolId $poolId -Id $computeNodeId -Select "id,state,lastBootTime" -BatchContext $context

    Reset-AzBatchComputeNode -PoolId $poolId -Id $computeNodeId -ReimageOption Terminate -BatchContext $context

    # The node can pass through Reimaging between two reads, so accept Reimaging or a newer boot time.
    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 600
    $end = $start.AddSeconds($timeout)
    $computeNode = Get-AzBatchComputeNode -PoolId $poolId -Id $computeNodeId -Select "id,state,lastBootTime" -BatchContext $context
    while (-not ($computeNode.State -eq 'Reimaging' -or ($null -ne $before.LastBootTime -and $null -ne $computeNode.LastBootTime -and $computeNode.LastBootTime -gt $before.LastBootTime)))
    {
        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for the compute node to reimage"
        }
        Start-TestSleep -Seconds 2
        $computeNode = Get-AzBatchComputeNode -PoolId $poolId -Id $computeNodeId -Select "id,state,lastBootTime" -BatchContext $context
    }

    Assert-True { $computeNode.State -eq 'Reimaging' -or ($null -ne $before.LastBootTime -and $null -ne $computeNode.LastBootTime -and $computeNode.LastBootTime -gt $before.LastBootTime) }
}

<#
.SYNOPSIS
Tests getting the VM extensions of a compute node
#>
function Test-GetComputeNodeExtension
{
    param([string]$poolId, [string]$extensionName, [string]$publisher, [string]$type)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $computeNode = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNode.Id
    WaitForIdleComputeNode $context $poolId $computeNodeId

    # The extension can still be installing when the node is idle.
    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 300
    $end = $start.AddSeconds($timeout)
    $extension = Get-AzBatchComputeNodeExtension -PoolId $poolId -ComputeNodeId $computeNodeId -Name $extensionName -BatchContext $context
    while ($extension.ProvisioningState -ne 'Succeeded' -and $extension.ProvisioningState -ne 'Failed')
    {
        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for the compute node extension to be installed"
        }
        Start-TestSleep -Seconds 5
        $extension = Get-AzBatchComputeNodeExtension -PoolId $poolId -ComputeNodeId $computeNodeId -Name $extensionName -BatchContext $context
    }

    Assert-AreEqual 'Succeeded' $extension.ProvisioningState
    Assert-AreEqual $extensionName $extension.VmExtension.Name
    Assert-AreEqual $publisher $extension.VmExtension.Publisher
    Assert-AreEqual $type $extension.VmExtension.Type
    Assert-AreEqual $extensionName $extension.InstanceView.Name

    # List all the node's extensions
    $extensions = Get-AzBatchComputeNodeExtension -PoolId $poolId -ComputeNodeId $computeNodeId -BatchContext $context
    $extension = $extensions | Where-Object { $_.VmExtension.Name -eq $extensionName }
    Assert-AreEqual $publisher $extension.VmExtension.Publisher
    Assert-AreEqual $type $extension.VmExtension.Type
    Assert-AreEqual 'Succeeded' $extension.ProvisioningState
}

<#
.SYNOPSIS
Tests uploading the Batch service logs of a compute node to a storage container
#>
function Test-UploadComputeNodeServiceLogs
{
    param([string]$poolId, [string]$containerUrlVariable)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # Recording needs a container URL with a SAS that allows writing. The recording has "Sanitized" instead of the URL,
    # so playback works with any URL. Only a recording reads the variable.
    $containerUrl = $null
    if (-not [string]::IsNullOrEmpty($containerUrlVariable) -and [Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -eq [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Record)
    {
        $containerUrl = [Environment]::GetEnvironmentVariable($containerUrlVariable)
    }
    if ([string]::IsNullOrEmpty($containerUrl))
    {
        $containerUrl = "https://placeholder.blob.core.windows.net/batch-service-logs"
    }

    $computeNode = Get-AzBatchComputeNode -PoolId $poolId -BatchContext $context
    $computeNodeId = $computeNode.Id
    WaitForIdleComputeNode $context $poolId $computeNodeId

    # Upload the logs since the node was allocated. The time comes from a recorded response, so playback sends the
    # same request.
    $computeNode = Get-AzBatchComputeNode -PoolId $poolId -Id $computeNodeId -BatchContext $context
    Assert-NotNull $computeNode.AllocationTime
    $result = Start-AzBatchComputeNodeServiceLogUpload -PoolId $poolId -ComputeNodeId $computeNodeId -ContainerUrl $containerUrl -StartTime $computeNode.AllocationTime -BatchContext $context

    Assert-True { $result.NumberOfFilesUploaded -gt 0 }
    # The service names the folder after the pool, the node and a unique id.
    Assert-True { $result.VirtualDirectoryName -like "*$poolId*" }
}

function WaitForIdleComputeNode
{
    param([Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext]$context, [string]$poolId, [string]$computeNodeId)

    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 600
    $end = $start.AddSeconds($timeout)

    $computeNode = Get-AzBatchComputeNode -Id $computeNodeId -PoolId $poolId -BatchContext $context -Select "id,state"
    while ($computeNode.State -ne 'idle')
    {
        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for idle compute node"
        }
        Start-TestSleep -Seconds 5
        $computeNode = Get-AzBatchComputeNode -Id $computeNodeId -PoolId $poolId -BatchContext $context -Select "id,state"
    }
}