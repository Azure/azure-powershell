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
Tests CRUD operations on Batch Pools
#>
function Test-PoolCRUD
{
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
    
    $poolId1 = "pool1"
    $poolId2 = "pool2"

    try
    {
        # Create 2 pools
        $osFamily = "4"
        $targetOSVersion = "*"
        $targetDedicated = 0
       
        $vmSize = "standard_d2ds_v5"
        $publisher = "microsoft-dsvm"
        $offer = "ubuntu-hpc"
        $osSKU = "2404"
        $nodeAgent = "batch.node.ubuntu 24.04"
        $imageRef = New-Object Microsoft.Azure.Commands.Batch.Models.PSImageReference -ArgumentList @($offer, $publisher, $osSKU)
        $iaasConfiguration = New-Object Microsoft.Azure.Commands.Batch.Models.PSVirtualMachineConfiguration -ArgumentList @($imageRef, $nodeAgent)
        $iaasConfiguration.ContainerConfiguration = New-Object Microsoft.Azure.Commands.Batch.Models.PSContainerConfiguration
        $iaasConfiguration.ContainerConfiguration.ContainerImageNames = New-Object System.Collections.Generic.List[string]
        $iaasConfiguration.ContainerConfiguration.ContainerImageNames.Add("test1")
        $iaasConfiguration.ContainerConfiguration.type = "dockerCompatible"
        
        New-AzBatchPool $poolId1 -VirtualMachineConfiguration $iaasConfiguration -TargetDedicated $targetDedicated -VirtualMachineSize $vmSize -BatchContext $context


        $vmSize = "standard_d2ds_v5"
        $publisher = "microsoft-dsvm"
        $offer = "ubuntu-hpc"
        $osSKU = "2404"
        $nodeAgent = "batch.node.ubuntu 24.04"
        $imageRef = New-Object Microsoft.Azure.Commands.Batch.Models.PSImageReference -ArgumentList @($offer, $publisher, $osSKU)
        $iaasConfiguration = New-Object Microsoft.Azure.Commands.Batch.Models.PSVirtualMachineConfiguration -ArgumentList @($imageRef, $nodeAgent)
        $iaasConfiguration.ContainerConfiguration = New-Object Microsoft.Azure.Commands.Batch.Models.PSContainerConfiguration
        $iaasConfiguration.ContainerConfiguration.ContainerImageNames = New-Object System.Collections.Generic.List[string]
        $iaasConfiguration.ContainerConfiguration.ContainerImageNames.Add("test2")
        $iaasConfiguration.ContainerConfiguration.type = "dockerCompatible"

        New-AzBatchPool $poolId2 -VirtualMachineConfiguration $iaasConfiguration -TargetDedicated $targetDedicated -VirtualMachineSize $vmSize -BatchContext $context

        # List the pools to ensure they were created
        $pools = Get-AzBatchPool -Filter "id eq '$poolId1' or id eq '$poolId2'" -BatchContext $context
        $pool1 = $pools | Where-Object { $_.Id -eq $poolId1 }
        $pool2 = $pools | Where-Object { $_.Id -eq $poolId2 }
        Assert-NotNull $pool1
        Assert-NotNull $pool2

        # Ensure that some of the properties were set correctly
        Assert-NotNull $pool2.VirtualMachineConfiguration.ContainerConfiguration
        Assert-NotNull $pool2.VirtualMachineConfiguration.ContainerConfiguration.ContainerImageNames
        Assert-AreEqual "test2" $pool2.VirtualMachineConfiguration.ContainerConfiguration.ContainerImageNames[0]

        # Update a pool
        $startTaskCmd = "/bin/bash -c 'echo start task'"
        $startTask = New-Object Microsoft.Azure.Commands.Batch.Models.PSStartTask -ArgumentList @($startTaskCmd)
        $pool2.StartTask = $startTask
        $pool2 | Set-AzBatchPool -BatchContext $context
        $updatedPool = Get-AzBatchPool $poolId2 -BatchContext $context
        Assert-AreEqual $startTaskCmd $updatedPool.StartTask.CommandLine
    }
    finally
    {
        # Delete the pools
        Remove-AzBatchPool -Id $poolId1 -Force -BatchContext $context
        Remove-AzBatchPool -Id $poolId2 -Force -BatchContext $context

        # Verify the pools were deleted
        foreach ($p in Get-AzBatchPool -BatchContext $context)
        {
            Assert-True { ($p.Id -ne $poolId1 -and $p.Id -ne $poolId2) -or ($p.State.ToString().ToLower() -eq 'deleting') }
        }
    }
}

<#
.SYNOPSIS
Tests resizing a pool and stopping the resize
#>
function Test-ResizeAndStopResizePool
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # Get the initial TargetDedicated count
    $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
    $initialTargetDedicated = $pool.TargetDedicatedComputeNodes

    $newTargetDedicated = $initialTargetDedicated + 1
    Start-AzBatchPoolResize -Id $poolId -TargetDedicatedComputeNodes $newTargetDedicated -BatchContext $context

    # Verify the TargetDedicatedComputeNodes property was updated
    $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
    Assert-AreEqual $newTargetDedicated $pool.TargetDedicatedComputeNodes

    # Stop the resize
    $pool | Stop-AzBatchPoolResize -BatchContext $context

    # Verify the AllocationState changed to Stopping
    $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
    Assert-AreEqual 'Stopping' $pool.AllocationState
}

<#
.SYNOPSIS
Tests autoscale actions
#>
function Test-AutoScaleActions
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $formula = '$TargetDedicatedNodes=0'
    $interval = ([TimeSpan]::FromMinutes(8))

    # Verify pool starts with autoscale disabled
    $pool = Get-AzBatchPool $poolId -BatchContext $context
    Assert-False { $pool.AutoScaleEnabled }

    $pool | Enable-AzBatchAutoScale -AutoScaleFormula $formula -AutoScaleEvaluationInterval $interval -BatchContext $context

    # Verify that autoscale was enabled. 
    # Use a filter because it seems that the recorder sometimes gets confused when two identical URLs are sent too close together
    $pool = Get-AzBatchPool -Filter "id eq '$poolId'" -BatchContext $context
    Assert-True { $pool.AutoScaleEnabled }
    Assert-AreEqual $interval $pool.AutoScaleEvaluationInterval

    # Try to evaluate a test formula
    $testFormula = '$TargetDedicatedNodes=1'
    $evalResult = Test-AzBatchAutoScale $poolId $testFormula -BatchContext $context

    # Verify that the evaluation result matches expectation
    Assert-True { $evalResult.Results.Contains($testFormula) }

    # Disable autoscale
    $pool | Disable-AzBatchAutoScale -BatchContext $context

    # Verify that autoscale was disabled
    $pool = Get-AzBatchPool $poolId -BatchContext $context
    Assert-False { $pool.AutoScaleEnabled }
}

<#
.SYNOPSIS
Tests getting the node counts of a pool with no nodes
#>
function Test-GetPoolNodeCounts
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # The node counts can lag behind the pool, so wait until the new pool is listed.
    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 300
    $end = $start.AddSeconds($timeout)
    $poolNodeCounts = Get-AzBatchPoolNodeCount -PoolId $poolId -BatchContext $context
    while ($null -eq $poolNodeCounts)
    {
        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for the node counts of pool $poolId"
        }
        Start-TestSleep -Seconds 5
        $poolNodeCounts = Get-AzBatchPoolNodeCount -PoolId $poolId -BatchContext $context
    }

    # 0 nodes in every state
    Assert-AreEqual $poolId $poolNodeCounts.PoolId
    Assert-NotNull $poolNodeCounts.Dedicated
    Assert-NotNull $poolNodeCounts.LowPriority
    foreach ($property in $poolNodeCounts.Dedicated.PSObject.Properties)
    {
        Assert-AreEqual 0 $property.Value "Dedicated nodes in state $($property.Name): $($property.Value)"
    }
    foreach ($property in $poolNodeCounts.LowPriority.PSObject.Properties)
    {
        Assert-AreEqual 0 $property.Value "Low-priority nodes in state $($property.Name): $($property.Value)"
    }

    # The recording fits both SDKs, so check that the new one got the counts. Get-AzBatchPool below opens the old one's client too
    Assert-True { $context.UsedTrack2 }
    Assert-False { $context.UsedTrack1 }

    # Verify pipeline also works
    $poolNodeCounts = Get-AzBatchPool -Id $poolId -BatchContext $context | Get-AzBatchPoolNodeCount -BatchContext $context
    Assert-AreEqual $poolId $poolNodeCounts.PoolId
    Assert-AreEqual 0 $poolNodeCounts.Dedicated.Total
    Assert-AreEqual 0 $poolNodeCounts.LowPriority.Total
}

<#
.SYNOPSIS
Tests creating a pool with autoscale, with a formula that keeps it at 0 nodes
#>
function Test-CreatePoolWithAutoScale
{
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $poolId = "createPoolWithAutoScale"

    $vmSize = "standard_d2ds_v5"
    $publisher = "canonical"
    $offer = "ubuntu-24_04-lts"
    $osSKU = "server"
    $nodeAgent = "batch.node.ubuntu 24.04"
    $imageRef = New-Object Microsoft.Azure.Commands.Batch.Models.PSImageReference -ArgumentList @($offer, $publisher, $osSKU)
    $iaasConfiguration = New-Object Microsoft.Azure.Commands.Batch.Models.PSVirtualMachineConfiguration -ArgumentList @($imageRef, $nodeAgent)

    # The formula always gives 0 nodes, so no node starts.
    $formula = '$TargetDedicatedNodes = 0; $TargetLowPriorityNodes = 0;'
    $interval = ([TimeSpan]::FromMinutes(10))

    Assert-IdIsFree 'pool' $poolId (Get-AzBatchPool -Filter "id eq '$poolId'" -BatchContext $context)

    # What the clean-up deletes (see New-TestResource)
    $created = [System.Collections.Generic.HashSet[string]]::new()
    try
    {
        New-TestResource $created 'pool' $poolId { New-AzBatchPool -Id $poolId -VirtualMachineSize $vmSize -VirtualMachineConfiguration $iaasConfiguration -AutoScaleFormula $formula -AutoScaleEvaluationInterval $interval -BatchContext $context }

        # Wait for the first run of the formula and for the pool to reach its size.
        $start = [DateTime]::Now
        $timeout = Compute-TestTimeout 300
        $end = $start.AddSeconds($timeout)
        $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
        while ($null -eq $pool.AutoScaleRun -or $pool.AllocationState -ne 'Steady')
        {
            if ([DateTime]::Now -gt $end)
            {
                throw [System.TimeoutException] "Timed out waiting for the first autoscale run of pool $poolId"
            }
            Start-TestSleep -Seconds 5
            $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
        }

        Assert-True { $pool.AutoScaleEnabled }
        Assert-AreEqual $formula $pool.AutoScaleFormula
        Assert-AreEqual $interval $pool.AutoScaleEvaluationInterval
        Assert-AreEqual $vmSize $pool.VirtualMachineSize

        Assert-Null $pool.AutoScaleRun.Error
        $results = $pool.AutoScaleRun.Results -split ';'
        Assert-True { $results -contains '$TargetDedicatedNodes=0' } "Autoscale results: $($pool.AutoScaleRun.Results)"
        Assert-True { $results -contains '$TargetLowPriorityNodes=0' } "Autoscale results: $($pool.AutoScaleRun.Results)"

        Assert-AreEqual 0 $pool.TargetDedicatedComputeNodes
        Assert-AreEqual 0 $pool.TargetLowPriorityComputeNodes
        Assert-AreEqual 0 $pool.CurrentDedicatedComputeNodes
        Assert-AreEqual 0 $pool.CurrentLowPriorityComputeNodes
    }
    finally
    {
        if ($created.Contains($poolId))
        {
            Invoke-DeleteIgnoringNotFound { Remove-AzBatchPool -Id $poolId -Force -BatchContext $context }
        }
    }
}

<#
.SYNOPSIS
Tests resizing a pool with a resize timeout and a node deallocation option, from 0 to 0 nodes
#>
function Test-ResizePoolWithOptions
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $resizeTimeout = ([TimeSpan]::FromMinutes(12))
    $deallocationOption = ([Microsoft.Azure.Batch.Common.ComputeNodeDeallocationOption]::TaskCompletion)

    Start-AzBatchPoolResize -Id $poolId -TargetDedicatedComputeNodes 0 -TargetLowPriorityComputeNodes 0 -ResizeTimeout $resizeTimeout -ComputeNodeDeallocationOption $deallocationOption -BatchContext $context

    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 300
    $end = $start.AddSeconds($timeout)
    $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
    while ($pool.AllocationState -ne 'Steady')
    {
        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for steady allocation of pool $poolId"
        }
        Start-TestSleep -Seconds 5
        $pool = Get-AzBatchPool -Id $poolId -BatchContext $context
    }

    # A pool doesn't show the deallocation option, and a resize from 0 to 0 nodes can leave its resize timeout
    # unchanged. The request check in playback compares both values with the recording.
    Assert-AreEqual 0 $pool.TargetDedicatedComputeNodes
    Assert-AreEqual 0 $pool.TargetLowPriorityComputeNodes
    Assert-AreEqual 0 $pool.CurrentDedicatedComputeNodes
    Assert-AreEqual 0 $pool.CurrentLowPriorityComputeNodes
}