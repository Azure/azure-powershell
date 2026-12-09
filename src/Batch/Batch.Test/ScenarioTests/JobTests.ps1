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
Tests basic CRUD operations on Batch jobs
#>
function Test-JobCRUD
{
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $jobId1 = "job1"
    $jobId2 = "job2"

    try
    {
        $poolInfo1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $poolInfo1.PoolId = "testPool"
        $envSettings = @{
            "ThisIsAString" = "Hello world";
            # Make sure CommonEnvironmentSettings allows null values
            "ThisIsNull" = $null
        }
        New-AzBatchJob -Id $jobId1 -PoolInformation $poolInfo1 -CommonEnvironmentSettings $envSettings -BatchContext $context

        $poolInfo2 = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $poolInfo2.PoolId = "testPool2"
        New-AzBatchJob -Id $jobId2 -PoolInformation $poolInfo2 -Priority 3 -BatchContext $context

        # List the jobs to ensure they were created
        $jobs = Get-AzBatchJob -Filter "id eq '$jobId1' or id eq '$jobId2'" -BatchContext $context
        $job1 = $jobs | Where-Object { $_.Id -eq $jobId1 }
        $job2 = $jobs | Where-Object { $_.Id -eq $jobId2 }
        Assert-NotNull $job1
        Assert-NotNull $job2

        # Update a job
        $job2.Priority = $newPriority = $job2.Priority + 2
        $job2 | Set-AzBatchJob -BatchContext $context
        $updatedJob = Get-AzBatchJob -Id $jobId2 -BatchContext $context
        Assert-AreEqual $newPriority $updatedJob.Priority
    }
    finally
    {
        # Delete the jobs
        Remove-AzBatchJob -Id $jobId1 -Force -BatchContext $context
        Remove-AzBatchJob -Id $jobId2 -Force -BatchContext $context

        foreach ($job in Get-AzBatchJob -BatchContext $context)
        {
            Assert-True { ($job.Id -ne $jobId1 -and $job.Id -ne $jobId2) -or ($job.State.ToString().ToLower() -eq 'deleting') }
        }
    }
}

<#
.SYNOPSIS
Tests disabling, enabling, and terminating a job
#>
function Test-DisableEnableTerminateJob
{
    param([string]$jobId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    Disable-AzBatchJob $jobId Terminate -BatchContext $context

    # Sleep a bit in Record mode since the job doesn't immediately switch to Disabled.
    Start-TestSleep -Seconds 10

    # Verify the job was Disabled
    $job = Get-AzBatchJob $jobId -BatchContext $context
    Assert-AreEqual 'Disabled' $job.State

    $job | Enable-AzBatchJob -BatchContext $context

    # Verify the job is Active
    $job = Get-AzBatchJob -Filter "id eq '$jobId'" -BatchContext $context
    Assert-AreEqual 'Active' $job.State

    # Terminate the job
    $job | Stop-AzBatchJob -BatchContext $context

    # Verify the job was terminated
    $job = Get-AzBatchJob $jobId -BatchContext $context
    Assert-True { ($job.State.ToString().ToLower() -eq 'terminating') -or ($job.State.ToString().ToLower() -eq 'completed') }
}

<#
.SYNOPSIS
Tests create job completes when any task fails
#>
function IfJobSetsAutoFailure-ItCompletesWhenAnyTaskFails
{
    param([string]$poolId, [string]$jobId, [string]$taskId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $osFamily = 4
    $targetOS = "*"
    $cmd = "cmd /c exit 3"

    $poolInformation = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
    $poolInformation.PoolId = $poolId

    $ExitConditions = New-Object Microsoft.Azure.Commands.Batch.Models.PSExitConditions
    $ExitOptions = New-Object Microsoft.Azure.Commands.Batch.Models.PSExitOptions
    $ExitOptions.JobAction =  [Microsoft.Azure.Batch.Common.JobAction]::Terminate
    $ExitCodeRangeMapping = New-Object Microsoft.Azure.Commands.Batch.Models.PSExitCodeRangeMapping -ArgumentList @(2, 4, $ExitOptions)
    $ExitConditions.ExitCodeRanges = [Microsoft.Azure.Commands.Batch.Models.PSExitCodeRangeMapping[]]$ExitCodeRangeMapping

    New-AzBatchJob -Id $jobId -BatchContext $context -PoolInformation $poolInformation -OnTaskFailure PerformExitOptionsJobAction
    New-AzBatchTask -Id $taskId -CommandLine $cmd -BatchContext $context -JobId $jobId -ExitConditions $ExitConditions
}

<#
.SYNOPSIS
Tests getting the status of a job's preparation and release tasks on the node that ran them
#>
function Test-GetJobPreparationAndReleaseTaskStatus
{
    param([string]$poolId, [string]$jobId, [string]$taskId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $poolInformation = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
    $poolInformation.PoolId = $poolId
    $jobPreparationTask = New-Object Microsoft.Azure.Commands.Batch.Models.PSJobPreparationTask -ArgumentList @("/bin/bash -c 'echo preparation'")
    $jobReleaseTask = New-Object Microsoft.Azure.Commands.Batch.Models.PSJobReleaseTask -ArgumentList @("/bin/bash -c 'echo release'")

    # The job is deleted only after a create that worked. When the script passes, the C# clean-up deletes it.
    try
    {
        New-AzBatchJob -Id $jobId -PoolInformation $poolInformation -JobPreparationTask $jobPreparationTask -JobReleaseTask $jobReleaseTask -BatchContext $context
    }
    catch
    {
        $createStatus = Get-HttpStatus $_
        if ($null -eq $createStatus -or $createStatus -ge 500)
        {
            Write-Warning "Creating the job '$jobId' failed without a clear answer, so the job may be there. Delete it only if you can confirm this run created it; otherwise leave it."
        }
        throw
    }

    try
    {
        # The preparation task runs on a node before the job's first task there. The timeout includes starting the node.
        New-AzBatchTask -JobId $jobId -Id $taskId -CommandLine "/bin/bash -c 'echo task'" -BatchContext $context
        $start = [DateTime]::Now
        $timeout = Compute-TestTimeout 900
        $end = $start.AddSeconds($timeout)
        $task = Get-AzBatchTask -JobId $jobId -Id $taskId -Select "id,state" -BatchContext $context
        while ($task.State -ne 'Completed')
        {
            if ([DateTime]::Now -gt $end)
            {
                throw [System.TimeoutException] "Timed out waiting for the task to complete"
            }
            Start-TestSleep -Seconds 10
            $task = Get-AzBatchTask -JobId $jobId -Id $taskId -Select "id,state" -BatchContext $context
        }
        $task = Get-AzBatchTask -JobId $jobId -Id $taskId -BatchContext $context

        $status = Get-AzBatchJobPreparationAndReleaseTaskStatus -Id $jobId -BatchContext $context
        Assert-AreEqual 1 @($status).Count
        Assert-AreEqual $poolId $status.PoolId
        Assert-AreEqual $task.ComputeNodeInformation.ComputeNodeId $status.ComputeNodeId
        Assert-AreEqual 'Completed' $status.JobPreparationTaskExecutionInformation.State
        Assert-AreEqual 'Success' $status.JobPreparationTaskExecutionInformation.Result
        Assert-AreEqual 0 $status.JobPreparationTaskExecutionInformation.ExitCode
        # The release task runs only when the job ends.
        Assert-Null $status.JobReleaseTaskExecutionInformation

        Stop-AzBatchJob -Id $jobId -BatchContext $context

        $start = [DateTime]::Now
        $timeout = Compute-TestTimeout 300
        $end = $start.AddSeconds($timeout)
        $status = Get-AzBatchJob -Id $jobId -BatchContext $context | Get-AzBatchJobPreparationAndReleaseTaskStatus -BatchContext $context
        while ($status.JobReleaseTaskExecutionInformation.State -ne 'Completed')
        {
            if ([DateTime]::Now -gt $end)
            {
                throw [System.TimeoutException] "Timed out waiting for the job release task to complete"
            }
            Start-TestSleep -Seconds 5
            $status = Get-AzBatchJob -Id $jobId -BatchContext $context | Get-AzBatchJobPreparationAndReleaseTaskStatus -BatchContext $context
        }

        Assert-AreEqual $task.ComputeNodeInformation.ComputeNodeId $status.ComputeNodeId
        Assert-AreEqual 'Success' $status.JobReleaseTaskExecutionInformation.Result
        Assert-AreEqual 0 $status.JobReleaseTaskExecutionInformation.ExitCode
    }
    catch
    {
        $failure = $_
        try
        {
            Invoke-DeleteIgnoringNotFound { Remove-AzBatchJob -Id $jobId -Force -BatchContext $context }
        }
        catch
        {
            Write-Warning "The test failed, and deleting job '$jobId' failed too: $($_.Exception.Message) Delete it by hand."
        }
        throw $failure
    }
}

<#
.SYNOPSIS
Tests listing the jobs of a job schedule, given the job schedule object
#>
function Test-ListJobsUnderSchedule
{
    param([string]$poolId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $jobScheduleId = "listJobsUnderSchedule"
    $otherJobId = "jobNotUnderSchedule"
    Assert-IdIsFree 'job' $otherJobId (Get-AzBatchJob -Filter "id eq '$otherJobId'" -BatchContext $context)
    Assert-IdIsFree 'job schedule' $jobScheduleId (Get-AzBatchJobSchedule -Filter "id eq '$jobScheduleId'" -BatchContext $context)

    # What the clean-up deletes (see New-TestResource)
    $created = [System.Collections.Generic.HashSet[string]]::new()
    try
    {
        # A job outside the job schedule, which the list must leave out
        $poolInfo = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $poolInfo.PoolId = $poolId
        New-TestResource $created 'job' $otherJobId { New-AzBatchJob -Id $otherJobId -PoolInformation $poolInfo -BatchContext $context }

        # Without a recurrence interval, the job schedule creates one job right away.
        $jobSpec = New-Object Microsoft.Azure.Commands.Batch.Models.PSJobSpecification
        $jobSpec.PoolInformation = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $jobSpec.PoolInformation.PoolId = $poolId
        $schedule = New-Object Microsoft.Azure.Commands.Batch.Models.PSSchedule
        New-TestResource $created 'job schedule' $jobScheduleId { New-AzBatchJobSchedule -Id $jobScheduleId -JobSpecification $jobSpec -Schedule $schedule -BatchContext $context }

        $start = [DateTime]::Now
        $timeout = Compute-TestTimeout 120
        $end = $start.AddSeconds($timeout)
        $jobSchedule = Get-AzBatchJobSchedule -Id $jobScheduleId -BatchContext $context
        while ($null -eq $jobSchedule.ExecutionInformation.RecentJob)
        {
            if ([DateTime]::Now -gt $end)
            {
                throw [System.TimeoutException] "Timed out waiting for job schedule $jobScheduleId to create its job"
            }
            Start-TestSleep -Seconds 5
            $jobSchedule = Get-AzBatchJobSchedule -Id $jobScheduleId -BatchContext $context
        }
        $recentJobId = $jobSchedule.ExecutionInformation.RecentJob.Id

        $jobs = @(Get-AzBatchJob -JobSchedule $jobSchedule -BatchContext $context)
        Assert-AreEqual 1 $jobs.Count
        Assert-AreEqual $recentJobId $jobs[0].Id
        Assert-AreEqual $poolId $jobs[0].PoolInformation.PoolId
        Assert-AreEqual 'Active' $jobs[0].State

        # Verify pipeline also works
        $jobs = @($jobSchedule | Get-AzBatchJob -BatchContext $context)
        Assert-AreEqual 1 $jobs.Count
        Assert-AreEqual $recentJobId $jobs[0].Id
    }
    finally
    {
        # Both deletes run, each only for what the test created or may have created.
        try
        {
            if ($created.Contains($jobScheduleId))
            {
                # Deleting the job schedule also deletes its job.
                Invoke-DeleteIgnoringNotFound { Remove-AzBatchJobSchedule -Id $jobScheduleId -Force -BatchContext $context }
            }
        }
        finally
        {
            if ($created.Contains($otherJobId))
            {
                Invoke-DeleteIgnoringNotFound { Remove-AzBatchJob -Id $otherJobId -Force -BatchContext $context }
            }
        }
    }
}