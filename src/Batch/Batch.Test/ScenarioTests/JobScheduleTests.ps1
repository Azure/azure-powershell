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
Tests basic CRUD operations on Batch job schedules
#>
function Test-JobScheduleCRUD
{
    param([string]$poolId1, [string]$poolId2)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    $jsId1 = "jobSchedule1"
    $jsId2 = "jobSchedule2"

    # The test uses and deletes only job schedules it creates: if one already has an ID, it stops before creating anything.
    $existing = @(Get-AzBatchJobSchedule -Filter "id eq '$jsId1' or id eq '$jsId2'" -BatchContext $context)
    foreach ($jsId in @($jsId1, $jsId2))
    {
        if (@($existing | Where-Object { $_.Id -eq $jsId }).Count -gt 0)
        {
            throw "A job schedule with the ID '$jsId' is already there, so the test stops before creating anything. Delete it, or wait until it is deleted, and run the test again."
        }
    }

    # The service rejects a DoNotRunUntil less than 5 minutes from now, and it accepted dates about one and two months
    # ahead when this test was recorded on Oct 29, 2025. So a live run takes 30 and 60 days from today, at 12:30 UTC
    # (whole minutes keep the request bodies and the date check stable), and saves both with the recording; playback
    # sends the recorded values. GetVariable would fall back to dates computed on the playback day if the recording
    # didn't have them, so playback first checks that it does.
    if ([Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Mode -eq [Microsoft.Azure.Test.HttpRecorder.HttpRecorderMode]::Playback)
    {
        foreach ($name in @("doNotRunUntil", "newDoNotRunUntil"))
        {
            Assert-True { [Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::Variables.ContainsKey($name) } "The recording has no '$name' variable, so playback would use a date computed today. Record the test again."
        }
    }
    $today = [DateTime]::UtcNow.Date
    $doNotRunUntil = [Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::GetVariable("doNotRunUntil", $today.AddDays(30).AddHours(12).AddMinutes(30).ToString("o"))
    $doNotRunUntil = [DateTime]::Parse($doNotRunUntil, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind)
    $newDoNotRunUntil = [Microsoft.Azure.Test.HttpRecorder.HttpMockServer]::GetVariable("newDoNotRunUntil", $today.AddDays(60).AddHours(12).AddMinutes(30).ToString("o"))
    $newDoNotRunUntil = [DateTime]::Parse($newDoNotRunUntil, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind)

    # How each create ended, by job schedule ID: 'created'; 'conflict' (HTTP status 409, for example JobScheduleExists):
    # what has the ID isn't this test's; 'rejected' after another answer from 400 to 499: there's nothing to delete;
    # 'unknown' after no answer of the service, a server error (5xx) or another unexpected answer, which leave open
    # whether the service made the job schedule. A job schedule whose create wasn't tried has no entry. The clean-up
    # deletes only 'created' and 'unknown' ones. The client sends a create again after a server error, so if the first
    # try made the job schedule, the second gets JobScheduleExists and the test leaves its own job schedule behind until
    # someone deletes it; it runs no tasks, so it costs nothing.
    $createResults = @{}
    function New-TestJobSchedule([string]$id, $jobSpecification, $schedule)
    {
        try
        {
            New-AzBatchJobSchedule -Id $id -JobSpecification $jobSpecification -Schedule $schedule -BatchContext $context -ErrorAction Stop
        }
        catch
        {
            $status = $null
            for ($e = $_.Exception; $null -ne $e -and $null -eq $status; $e = $e.InnerException)
            {
                $status = $e.RequestInformation.HttpStatusCode
            }

            if ($null -ne $status -and [int]$status -eq 409)
            {
                $createResults[$id] = 'conflict'
                throw "Creating the job schedule '$id' got a conflict, so what has that ID isn't this test's. The test stops without deleting it."
            }

            if ($null -ne $status -and [int]$status -ge 400 -and [int]$status -lt 500)
            {
                $createResults[$id] = 'rejected'
            }
            else
            {
                $createResults[$id] = 'unknown'
            }
            throw
        }
        $createResults[$id] = 'created'
    }

    $testPassed = $false
    try
    {
        # Create 2 job schedules
        $jobSpec1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSJobSpecification
        $jobSpec1.PoolInformation = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $jobSpec1.PoolInformation.PoolId = $poolId1
        $schedule1 = New-Object Microsoft.Azure.Commands.Batch.Models.PSSchedule
        New-TestJobSchedule $jsId1 $jobSpec1 $schedule1

        $jobSpec2 = New-Object Microsoft.Azure.Commands.Batch.Models.PSJobSpecification
        $jobSpec2.PoolInformation = New-Object Microsoft.Azure.Commands.Batch.Models.PSPoolInformation
        $jobSpec2.PoolInformation.PoolId = $poolId2
        $schedule2 = New-Object Microsoft.Azure.Commands.Batch.Models.PSSchedule
        $schedule2.DoNotRunUntil = $doNotRunUntil
        New-TestJobSchedule $jsId2 $jobSpec2 $schedule2

        # List the job schedules to ensure they were created
        $jobSchedules = Get-AzBatchJobSchedule -Filter "id eq '$jsId1' or id eq '$jsId2'" -BatchContext $context
        $jobSchedule1 = $jobSchedules | Where-Object { $_.Id -eq $jsId1 }
        $jobSchedule2 = $jobSchedules | Where-Object { $_.Id -eq $jsId2 }
        Assert-NotNull $jobSchedule1
        Assert-NotNull $jobSchedule2

        # Update a job schedule
        $jobSchedule2.Schedule.DoNotRunUntil = $newDoNotRunUntil
        $jobSchedule2 | Set-AzBatchJobSchedule -BatchContext $context
        $updatedJobSchedule = Get-AzBatchJobSchedule -Id $jsId2 -BatchContext $context
        Assert-AreEqual $newDoNotRunUntil $updatedJobSchedule.Schedule.DoNotRunUntil

        $testPassed = $true
    }
    finally
    {
        # Delete each job schedule this test created or may have created, on its own, so a failed delete doesn't skip
        # the other. JobScheduleNotFound means the schedule is already gone.
        $toDelete = @(@($jsId1, $jsId2) | Where-Object { $createResults[$_] -in 'created', 'unknown' })
        $cleanupErrors = @()
        foreach ($jsId in $toDelete)
        {
            try
            {
                Remove-AzBatchJobSchedule -Id $jsId -Force -BatchContext $context -ErrorAction Stop
            }
            catch
            {
                if ($_.Exception.RequestInformation.BatchError.Code -ne 'JobScheduleNotFound')
                {
                    $cleanupErrors += "Could not delete job schedule '$jsId': $($_.Exception.Message)"
                }
            }
        }

        if ($toDelete.Count -gt 0 -and $cleanupErrors.Count -eq 0)
        {
            try
            {
                foreach ($js in (Get-AzBatchJobSchedule -BatchContext $context -ErrorAction Stop))
                {
                    Assert-True { ($js.Id -notin $toDelete) -or ($js.State.ToString().ToLower() -eq 'deleting') }
                }
            }
            catch
            {
                $cleanupErrors += "Could not confirm the job schedules were deleted: $($_.Exception.Message)"
            }
        }

        if ($cleanupErrors.Count -gt 0)
        {
            if ($testPassed)
            {
                throw ("Clean-up failed. " + ($cleanupErrors -join " "))
            }

            # The test already failed. Throwing here would replace its error, so this one is reported as a warning.
            Write-Warning ("Clean-up also failed. " + ($cleanupErrors -join " "))
        }
    }
}

<#
.SYNOPSIS
Tests disabling, enabling, and terminating a job schedule
#>
function Test-DisableEnableTerminateJobSchedule
{
    param([string]$jobScheduleId)

    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    Disable-AzBatchJobSchedule $jobScheduleId -BatchContext $context

    # Verify the job schedule was Disabled
    $jobSchedule = Get-AzBatchJobSchedule $jobScheduleId -BatchContext $context
    Assert-AreEqual 'Disabled' $jobSchedule.State

    $jobSchedule | Enable-AzBatchJobSchedule -BatchContext $context

    # Verify the job schedule is Active
    $jobSchedule = Get-AzBatchJobSchedule -Filter "id eq '$jobScheduleId'" -BatchContext $context
    Assert-AreEqual 'Active' $jobSchedule.State

    # Terminate the job schedule
    $jobSchedule | Stop-AzBatchJobSchedule -BatchContext $context

    # Verify the job schedule was terminated
    $jobSchedule = Get-AzBatchJobSchedule $jobScheduleId -BatchContext $context
    Assert-True { ($jobSchedule.State.ToString().ToLower() -eq 'terminating') -or ($jobSchedule.State.ToString().ToLower() -eq 'completed') }
}