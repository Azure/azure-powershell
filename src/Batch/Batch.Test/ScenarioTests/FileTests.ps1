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
Tests downloading node file contents by task
#>
function Test-GetNodeFileContentByTask
{
    param([string]$jobId, [string]$taskId, [string]$nodeFilePath, [string]$fileContent)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
    $stream = New-Object System.IO.MemoryStream 

    try
    {
        $nodeFile = Get-AzBatchNodeFile -JobId $jobId -TaskId $taskId -Path $nodeFilePath -BatchContext $context
        Assert-AreEqual $nodeFilePath $nodeFile.Path
        Assert-False { $nodeFile.IsDirectory }
        Assert-True { $nodeFile.Properties.ContentLength -gt 0 }

        $nodeFile | Get-AzBatchNodeFileContent -BatchContext $context -DestinationStream $stream
        
        $stream.Position = 0
        $sr = New-Object System.IO.StreamReader $stream
        $downloadedContents = $sr.ReadToEnd()

        # Don't do strict equality check since extra newline characters get added to the end of the file
        Assert-True { $downloadedContents.Contains($fileContent) }
        Assert-True { $context.UsedTrack2 }
        Assert-False { $context.UsedTrack1 }
    }
    finally
    {
        if ($sr -ne $null)
        {
            $sr.Dispose()
        }
        $stream.Dispose()
    }
}

<#
.SYNOPSIS
Tests downloading node file contents by compute node
#>
function Test-GetNodeFileContentByComputeNode
{
    param([string]$poolId, [string]$jobId, [string]$taskId, [string]$taskFilePath, [string]$fileContent)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
    $stream = New-Object System.IO.MemoryStream 

    try
    {
        # Use a separate context so reading the task cannot affect the SDK check for the file.
        $taskContext = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
        $task = Get-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $taskContext
        Assert-AreEqual $poolId $task.ComputeNodeInformation.PoolId
        $computeNodeId = $task.ComputeNodeInformation.ComputeNodeId
        $nodeFilePath = "$($task.ComputeNodeInformation.TaskRootDirectory)/$taskFilePath"

        $nodeFile = Get-AzBatchNodeFile -PoolId $poolId -ComputeNodeId $computeNodeId -Path $nodeFilePath -BatchContext $context
        Assert-AreEqual $nodeFilePath $nodeFile.Path
        Assert-False { $nodeFile.IsDirectory }
        Assert-True { $nodeFile.Properties.ContentLength -gt 0 }

        $nodeFile | Get-AzBatchNodeFileContent -BatchContext $context -DestinationStream $stream
        
        $stream.Position = 0
        $sr = New-Object System.IO.StreamReader $stream
        $downloadedContents = $sr.ReadToEnd()

        # Don't do strict equality check since extra newline characters get added to the end of the file
        Assert-True { $downloadedContents.Contains($fileContent) }
        Assert-True { $context.UsedTrack2 }
        Assert-False { $context.UsedTrack1 }
    }
    finally
    {
        if ($sr -ne $null)
        {
            $sr.Dispose()
        }
        $stream.Dispose()
    }
}

<#
.SYNOPSIS
Tests deleting a node file associated with a task
#>
function Test-DeleteNodeFileByTask 
{
    param([string]$jobId, [string]$taskId, [string]$filePath)
    
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # List with a filter, which returns nothing instead of a 404 once the file is gone
    $filter = "startswith(name,'$filePath')"
    $files = Get-AzBatchNodeFile -JobId $jobId -TaskId $taskId -Filter $filter -Recursive -BatchContext $context
    Assert-AreEqual $filePath $files.Path
    Assert-True { $context.UsedTrack2 }
    Assert-False { $context.UsedTrack1 }

    Get-AzBatchNodeFile -JobId $jobId -TaskId $taskId -Path $filePath -BatchContext $context | Remove-AzBatchNodeFile -Force -BatchContext $context
    
    $files = Get-AzBatchNodeFile -JobId $jobId -TaskId $taskId -Filter $filter -Recursive -BatchContext $context
    Assert-Null $files
}

<#
.SYNOPSIS
Tests deleting a node file from a compute node
#>
function Test-DeleteNodeFileByComputeNode 
{
    param([string]$poolId, [string]$jobId, [string]$taskId, [string]$taskFilePath)
    
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # Use a separate context so reading the task cannot affect the SDK check for the file.
    $taskContext = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
    $task = Get-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $taskContext
    Assert-AreEqual $poolId $task.ComputeNodeInformation.PoolId
    $computeNodeId = $task.ComputeNodeInformation.ComputeNodeId
    $filePath = "$($task.ComputeNodeInformation.TaskRootDirectory)/$taskFilePath"

    # List with a filter, which returns nothing instead of a 404 once the file is gone
    $filter = "startswith(name,'$filePath')"
    $files = Get-AzBatchNodeFile $poolId $computeNodeId -Filter $filter -Recursive -BatchContext $context
    Assert-AreEqual $filePath $files.Path
    Assert-True { $context.UsedTrack2 }
    Assert-False { $context.UsedTrack1 }

    Get-AzBatchNodeFile $poolId $computeNodeId $filePath -BatchContext $context | Remove-AzBatchNodeFile -Force -BatchContext $context

    $files = Get-AzBatchNodeFile $poolId $computeNodeId -Filter $filter -Recursive -BatchContext $context
    Assert-Null $files
}