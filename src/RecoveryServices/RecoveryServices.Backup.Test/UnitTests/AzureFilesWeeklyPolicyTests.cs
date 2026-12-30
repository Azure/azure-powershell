// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.Models;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.ProviderModel;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Helpers;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Test.ScenarioTests;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Xunit;

namespace Microsoft.Azure.Commands.RecoveryServices.Backup.Test.UnitTests
{
    public class AzureFilesWeeklyPolicyTests
    {
        private const string AzureStorageBackupManagementType = "AzureStorage";
        private static AzureFilesPsBackupProvider CreateProvider(
            ScheduleRunType frequency,
            BackupTierType backupTier = 0)
        {
            var provider = new AzureFilesPsBackupProvider();
            var data = new Dictionary<Enum, object>
            {
                { PolicyParams.ScheduleRunFrequency, frequency },
                { PolicyParams.BackupTier, backupTier }
            };
            provider.Initialize(data, null);
            return provider;
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureFS)]
        public void WeeklyOperationalDefaultScheduleAndRetentionAreValid()
        {
            var provider = CreateProvider(ScheduleRunType.Weekly);

            var schedule = Assert.IsType<SimpleSchedulePolicy>(provider.GetDefaultSchedulePolicyObject());
            Assert.Equal(ScheduleRunType.Weekly, schedule.ScheduleRunFrequency);
            Assert.NotNull(schedule.ScheduleRunTimes);
            Assert.Single(schedule.ScheduleRunTimes);
            Assert.NotNull(schedule.ScheduleRunDays);
            Assert.Equal(new List<DayOfWeek> { DayOfWeek.Sunday }, schedule.ScheduleRunDays);

            var retention = Assert.IsType<LongTermRetentionPolicy>(provider.GetDefaultRetentionPolicyObject());
            Assert.False(retention.IsDailyScheduleEnabled);
            Assert.True(retention.IsWeeklyScheduleEnabled);
            Assert.NotNull(retention.WeeklySchedule);
            Assert.Equal(new List<DayOfWeek> { DayOfWeek.Sunday }, retention.WeeklySchedule.DaysOfTheWeek);

            var helper = new AzureWorkloadProviderHelper(null);
            helper.ValidateSimpleSchedulePolicy(schedule, AzureStorageBackupManagementType);
            helper.ValidateLongTermRetentionPolicy(retention, AzureStorageBackupManagementType, ScheduleRunType.Weekly);
            helper.CopyScheduleTimeToRetentionTimes(retention, schedule);
            PolicyHelpers.ValidateLongTermRetentionPolicyWithSimpleSchedulePolicy(retention, schedule);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureFS)]
        public void WeeklyVaultStandardDefaultRetentionUsesAtLeastSevenDaySnapshotRetention()
        {
            var provider = CreateProvider(ScheduleRunType.Weekly, BackupTierType.VaultStandard);

            var schedule = Assert.IsType<SimpleSchedulePolicy>(provider.GetDefaultSchedulePolicyObject());
            var retention = Assert.IsType<VaultRetentionPolicy>(provider.GetDefaultRetentionPolicyObject());
            Assert.False(retention.IsDailyScheduleEnabled);
            Assert.True(retention.IsWeeklyScheduleEnabled);
            Assert.True(retention.SnapshotRetentionInDays >= 7);

            var helper = new AzureWorkloadProviderHelper(null);
            helper.ValidateSimpleSchedulePolicy(schedule, AzureStorageBackupManagementType);
            helper.ValidateVaultRetentionPolicy(retention, AzureStorageBackupManagementType, ScheduleRunType.Weekly);
            helper.CopyScheduleTimeToRetentionTimes(retention, schedule);
            PolicyHelpers.ValidateLongTermRetentionPolicyWithSimpleSchedulePolicy(retention, schedule);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureFS)]
        public void DailyDefaultRetentionRemainsUnchanged()
        {
            var provider = CreateProvider(ScheduleRunType.Daily);

            var schedule = Assert.IsType<SimpleSchedulePolicy>(provider.GetDefaultSchedulePolicyObject());
            Assert.Equal(ScheduleRunType.Daily, schedule.ScheduleRunFrequency);
            Assert.Single(schedule.ScheduleRunTimes);

            var retention = Assert.IsType<LongTermRetentionPolicy>(provider.GetDefaultRetentionPolicyObject());
            Assert.True(retention.IsDailyScheduleEnabled);
            Assert.False(retention.IsWeeklyScheduleEnabled);
            Assert.NotNull(retention.DailySchedule);
        }
    }
}
