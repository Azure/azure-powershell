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
Tests Task CRUD operations
#>
function Test-TaskCRUD
{
    param([string]$jobId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $taskId1 = "task1"
    $taskId2 = "task2"

    try
    {
        # Create 2 tasks
        New-AzBatchTask -Id $taskId1 -JobId $jobId -CommandLine "cmd /c echo task1" -BatchContext $context
        New-AzBatchTask -Id $taskId2 -JobId $jobId -CommandLine "cmd /c echo task2" -BatchContext $context

        # List the tasks to ensure they were created
        $tasks = Get-AzBatchTask -JobId $jobId -Filter "id eq '$taskId1' or id eq '$taskId2'" -BatchContext $context
        $task1 = $tasks | Where-Object { $_.Id -eq $taskId1 }
        $task2 = $tasks | Where-Object { $_.Id -eq $taskId2 }
        Assert-NotNull $task1
        Assert-NotNull $task2

        # Update a task
        $maxTaskRetryCount = 3
        $task2.Constraints = New-Object Microsoft.Azure.Commands.Batch.Models.PSTaskConstraints -ArgumentList @($null, $null, 3)
        $task2 | Set-AzBatchTask -BatchContext $context
        $updatedTask = Get-AzBatchTask -JobId $jobId -Id $taskId2 -BatchContext $context
        Assert-AreEqual $maxTaskRetryCount $updatedTask.Constraints.MaxTaskRetryCount
    }
    finally
    {
        # Delete the tasks
        Get-AzBatchTask -JobId $jobId -BatchContext $context | Remove-AzBatchTask -Force -BatchContext $context

        # Verify the tasks were deleted
        $tasks = Get-AzBatchTask -JobId $jobId -BatchContext $context
        Assert-Null $tasks
    }
}

<#
.SYNOPSIS
Tests creating a collection of tasks
#>
function Test-CreateTaskCollection
{
    param([string]$jobId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $taskId1 = "simple1"
    $taskId2 = "simple2"

    $cmd = "cmd /c dir /s"

    $task1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSCloudTask($taskId1, $cmd)
    $task2 = New-Object Microsoft.Azure.Commands.Batch.Models.PSCloudTask($taskId2, $cmd)

    $taskCollection = @($task1, $task2)

    # Create a simple task collection and verify pipeline
    Get-AzBatchJob -Id $jobId -BatchContext $context | New-AzBatchTask -Tasks $taskCollection -BatchContext $context
    $task1 = Get-AzBatchTask -JobId $jobId -Id $taskId1 -BatchContext $context
    $task2 = Get-AzBatchTask -JobId $jobId -Id $taskId2 -BatchContext $context

    # Verify created task matches expectations
    Assert-AreEqual $taskId1 $task1.Id
    Assert-AreEqual $cmd $task1.CommandLine
    Assert-AreEqual $taskId2 $task2.Id
    Assert-AreEqual $cmd $task2.CommandLine

    # Create a complicated task collection
    $affinityId = "affinityId"
    $affinityInfo = New-Object Microsoft.Azure.Commands.Batch.Models.PSAffinityInformation -ArgumentList @($affinityId)

    $taskConstraints = New-Object Microsoft.Azure.Commands.Batch.Models.PSTaskConstraints -ArgumentList @([TimeSpan]::FromDays(1),[TimeSpan]::FromDays(2),5)
    $maxWallClockTime = $taskConstraints.MaxWallClockTime
    $retentionTime = $taskConstraints.RetentionTime
    $maxRetryCount = $taskConstraints.MaxRetryCount

    $resourceFiles = New-Object System.Collections.Generic.List``1[Microsoft.Azure.Commands.Batch.Models.PSResourceFile]
    $file = New-AzBatchResourceFile -HttpUrl "https://testacct.blob.core.windows.net/" -FilePath "file1"
    $resourceFiles.Add($file)

    $envSettings = @{ env1 = "value1"; env2 = "value2" }
    $numInstances = 3
    $multiInstanceSettings = New-Object Microsoft.Azure.Commands.Batch.Models.PSMultiInstanceSettings -ArgumentList @("cmd /c echo coordinating", $numInstances)
    $coordinationCommandLine = $multiInstanceSettings.CoordinationCommandLine
    $multiInstanceSettings.CommonResourceFiles = New-Object System.Collections.Generic.List``1[Microsoft.Azure.Commands.Batch.Models.PSResourceFile]
    $commonResourceBlob = "https://common.blob.core.windows.net/"
    $commonResourceFile = "common.exe"
    $commonResource = New-AzBatchResourceFile -HttpUrl $commonResourceBlob -FilePath $commonResourceFile
    $multiInstanceSettings.CommonResourceFiles.Add($commonResource)

    $taskId3 = "complex1"
    $taskId4 = "simple3"

    $task3 = New-Object Microsoft.Azure.Commands.Batch.Models.PSCloudTask($taskId3, $cmd)
    $task4 = New-Object Microsoft.Azure.Commands.Batch.Models.PSCloudTask($taskId4, $cmd)

    $task3.AffinityInformation = $affinityInfo
    $task3.Constraints = $taskConstraints
    $task3.MultiInstanceSettings = $multiInstanceSettings
    $task3.EnvironmentSettings = $envSettings
    $task3.ResourceFiles = $resourceFiles

    $taskCollection = @($task3, $task4)

    # Create a task collection with the job id
    New-AzBatchTask -JobId $jobId -Tasks $taskCollection -BatchContext $context

    $task3 = Get-AzBatchTask -JobId $jobId -Id $taskId3 -BatchContext $context
    $task4 = Get-AzBatchTask -JobId $jobId -Id $taskId4 -BatchContext $context

    # Verify created task matches expectations
    Assert-AreEqual $taskId3 $task3.Id
    Assert-AreEqual $cmd $task3.CommandLine
    Assert-AreEqual $affinityId $task3.AffinityInformation.AffinityId
    Assert-AreEqual $maxWallClockTime $task3.Constraints.MaxWallClockTime
    Assert-AreEqual $retentionTime $task3.Constraints.RetentionTime
    Assert-AreEqual $maxRetryCount $task3.Constraints.MaxRetryCount
    Assert-AreEqual $resourceFiles.Count $task3.ResourceFiles.Count

    Assert-AreEqual $envSettings.Count $task3.EnvironmentSettings.Count
    Assert-AreEqual $numInstances $task3.MultiInstanceSettings.NumberOfInstances
    Assert-AreEqual $coordinationCommandLine $task3.MultiInstanceSettings.CoordinationCommandLine
    Assert-AreEqual 1 $task3.MultiInstanceSettings.CommonResourceFiles.Count
    Assert-AreEqual $commonResourceBlob $task3.MultiInstanceSettings.CommonResourceFiles[0].HttpUrl
    Assert-AreEqual $commonResourceFile $task3.MultiInstanceSettings.CommonResourceFiles[0].FilePath

    Assert-AreEqual $taskId4 $task4.Id
    Assert-AreEqual $cmd $task4.CommandLine
}

<#
.SYNOPSIS
Tests terminating a task
#>
function Test-TerminateTask
{
    param([string]$jobId, [string]$taskId1, [string]$taskId2)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    Stop-AzBatchTask $jobId $taskId1 -BatchContext $context
    Get-AzBatchTask $jobId $taskId2 -BatchContext $context | Stop-AzBatchTask -BatchContext $context

    # Verify the tasks were terminated
    foreach ($task in Get-AzBatchTask $jobId -BatchContext $context)
    {
        Assert-AreEqual 'completed' $task.State.ToString().ToLower()
    }
}

<#
.SYNOPSIS
Tests querying for all subtasks under a task
#>
function Test-ListAllSubtasks
{
    param([string] $jobId, [string]$taskId, [string]$numInstances)

    $numSubTasksExpected = $numInstances - 1

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext
    $subtasks = Get-AzBatchSubtask $jobId $taskId -BatchContext $context

    Assert-AreEqual $numSubTasksExpected $subtasks.Length

    # Verify pipeline also works
    $subtasks = Get-AzBatchTask $jobId $taskId -BatchContext $context | Get-AzBatchSubtask -BatchContext $context

    Assert-AreEqual $numSubTasksExpected $subtasks.Length
}

<#
.SYNOPSIS
Tests reactivating a failed task
#>
function Test-ReactivateTask
{
    param([string]$jobId, [string]$taskId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # The first run failed
    $task = Get-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $context
    Assert-AreEqual 'Completed' $task.State
    Assert-AreEqual 'Failure' $task.ExecutionInformation.Result
    Assert-AreEqual 3 $task.ExecutionInformation.ExitCode
    $firstRunEndTime = $task.ExecutionInformation.EndTime

    Enable-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $context

    # The task runs again. Wait for a run that started after the first one ended.
    $start = [DateTime]::Now
    $timeout = Compute-TestTimeout 300
    $end = $start.AddSeconds($timeout)
    $task = Get-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $context
    while ($task.State -ne 'Completed' -or $task.ExecutionInformation.StartTime -le $firstRunEndTime)
    {
        if ([DateTime]::Now -gt $end)
        {
            throw [System.TimeoutException] "Timed out waiting for the reactivated task to complete"
        }
        Start-TestSleep -Seconds 5
        $task = Get-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $context
    }

    Assert-AreEqual 'Success' $task.ExecutionInformation.Result
    Assert-AreEqual 0 $task.ExecutionInformation.ExitCode
}

<#
.SYNOPSIS
Tests getting the task counts and task slot counts of a job whose tasks never run
#>
function Test-GetTaskCounts
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $jobId = "taskCountsJob"
    Assert-IdIsFree 'job' $jobId (Get-AzBatchJob -Filter "id eq '$jobId'" -BatchContext $context)

    # What the clean-up deletes (see New-TestResource)
    $created = [System.Collections.Generic.HashSet[string]]::new()
    try
    {
        $poolInfo = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $poolInfo.PoolId = $poolId
        New-TestResource $created 'job' $jobId { New-AzBatchJob -Id $jobId -PoolInformation $poolInfo -BatchContext $context }

        # The pool has no nodes, so both tasks stay active. Task 2 asks for 2 slots, so the slot counts differ from the
        # task counts.
        $cmd = "/bin/bash -c 'echo task'"
        $task1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSCloudTask("task1", $cmd)
        $task2 = New-Object Microsoft.Azure.Commands.Batch.Models.PSCloudTask("task2", $cmd)
        $task2.RequiredSlots = 2
        New-AzBatchTask -JobId $jobId -Tasks @($task1, $task2) -BatchContext $context

        # The counts can lag behind the tasks, so wait until both tasks are counted.
        $start = [DateTime]::Now
        $timeout = Compute-TestTimeout 300
        $end = $start.AddSeconds($timeout)
        $taskCounts = Get-AzBatchTaskCount -JobId $jobId -BatchContext $context
        $taskSlotCounts = Get-AzBatchTaskSlotCount -JobId $jobId -BatchContext $context
        while ($taskCounts.Active -ne 2 -or $taskSlotCounts.Active -ne 3)
        {
            if ([DateTime]::Now -gt $end)
            {
                throw [System.TimeoutException] "Timed out waiting for the task counts of job $jobId ($($taskCounts.Active) active tasks, $($taskSlotCounts.Active) active task slots)"
            }
            Start-TestSleep -Seconds 5
            $taskCounts = Get-AzBatchTaskCount -JobId $jobId -BatchContext $context
            $taskSlotCounts = Get-AzBatchTaskSlotCount -JobId $jobId -BatchContext $context
        }

        Assert-AreEqual 2 $taskCounts.Active
        Assert-AreEqual 0 $taskCounts.Running
        Assert-AreEqual 0 $taskCounts.Completed
        Assert-AreEqual 0 $taskCounts.Succeeded
        Assert-AreEqual 0 $taskCounts.Failed

        Assert-AreEqual 3 $taskSlotCounts.Active
        Assert-AreEqual 0 $taskSlotCounts.Running
        Assert-AreEqual 0 $taskSlotCounts.Completed
        Assert-AreEqual 0 $taskSlotCounts.Succeeded
        Assert-AreEqual 0 $taskSlotCounts.Failed

        # Verify pipeline also works
        $job = Get-AzBatchJob -Id $jobId -BatchContext $context
        $taskCounts = $job | Get-AzBatchTaskCount -BatchContext $context
        Assert-AreEqual 2 $taskCounts.Active
        $taskSlotCounts = $job | Get-AzBatchTaskSlotCount -BatchContext $context
        Assert-AreEqual 3 $taskSlotCounts.Active
    }
    finally
    {
        if ($created.Contains($jobId))
        {
            Invoke-DeleteIgnoringNotFound { Remove-AzBatchJob -Id $jobId -Force -BatchContext $context }
        }
    }
}

<#
.SYNOPSIS
Tests a task that depends on other tasks, in a job that uses task dependencies
#>
function Test-TaskDependencies
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $jobId = "taskDependenciesJob"
    Assert-IdIsFree 'job' $jobId (Get-AzBatchJob -Filter "id eq '$jobId'" -BatchContext $context)

    # What the clean-up deletes (see New-TestResource)
    $created = [System.Collections.Generic.HashSet[string]]::new()
    try
    {
        $poolInfo = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $poolInfo.PoolId = $poolId
        New-TestResource $created 'job' $jobId { New-AzBatchJob -Id $jobId -PoolInformation $poolInfo -UsesTaskDependencies -BatchContext $context }

        $cmd = "/bin/bash -c 'echo task'"
        foreach ($taskId in @("1", "2", "3"))
        {
            New-AzBatchTask -JobId $jobId -Id $taskId -CommandLine $cmd -BatchContext $context
        }

        # Task 4 depends on task 1 by its id, and on tasks 2 and 3 by an id range.
        $taskIdRange = New-Object Microsoft.Azure.Batch.TaskIdRange -ArgumentList @(2, 3)
        $dependsOn = New-Object Microsoft.Azure.Batch.TaskDependencies -ArgumentList @([string[]]@("1"), [Microsoft.Azure.Batch.TaskIdRange[]]@($taskIdRange))
        New-AzBatchTask -JobId $jobId -Id "4" -CommandLine $cmd -DependsOn $dependsOn -BatchContext $context

        $job = Get-AzBatchJob -Id $jobId -BatchContext $context
        Assert-True { $job.UsesTaskDependencies }

        $task = Get-AzBatchTask -JobId $jobId -Id "4" -BatchContext $context
        Assert-AreEqual 1 $task.DependsOn.TaskIds.Count
        Assert-AreEqual "1" $task.DependsOn.TaskIds[0]
        Assert-AreEqual 1 $task.DependsOn.TaskIdRanges.Count
        Assert-AreEqual 2 $task.DependsOn.TaskIdRanges[0].Start
        Assert-AreEqual 3 $task.DependsOn.TaskIdRanges[0].End

        # The pool has no nodes, so tasks 1 to 3 never run and task 4 keeps waiting.
        Assert-AreEqual 'Active' $task.State
    }
    finally
    {
        if ($created.Contains($jobId))
        {
            Invoke-DeleteIgnoringNotFound { Remove-AzBatchJob -Id $jobId -Force -BatchContext $context }
        }
    }
}
