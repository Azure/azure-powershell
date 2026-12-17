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

using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Xunit;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.Models;
using Microsoft.WindowsAzure.Commands.Utilities.Common;

namespace Microsoft.Azure.Commands.RecoveryServices.Backup.Test.ScenarioTests
{
    public partial class ItemTests : RecoveryServicesBackupTestRunner
    {
        private readonly string _IaasVmcommonModule = $"ScenarioTests/{PsBackupProviderTypes.IaasVm}/Common.ps1";
        private readonly string _IaasVmtestModule = $"ScenarioTests/{PsBackupProviderTypes.IaasVm}/ItemTests.ps1";

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMGetItems()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMGetItems"
             );
        }

        [Fact(Skip = "Skipping for this release because backup job is taking hours of time.")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMProtection()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMProtection"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMBackup()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMBackup"
            );
        }

        [Fact(Skip = "Skipping for this release because backup job is taking hours of time.")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMGetRPs()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMGetRPs"
            );
        }

        [Fact(Skip = "Skipping for this release because backup job is taking hours of time.")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMFullRestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMFullRestore"
            );
        }

        [Fact(Skip = "To re-record in next release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureUnmanagedVMFullRestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureUnmanagedVMFullRestore"
            );
        }

        [Fact(Skip = "To be fixed in upcoming release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMSoftDelete()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMSoftDelete"
            );
        }

        // Exercises the dedicated listInstantItemRecoveryOperationResult mount-script path
        // (MSRC-114273 CHAP redaction). Recorded live at api-version 2026-08-01 against a
        // pre-provisioned ILR-capable vault; see Test-AzureVMRPMountScript in ItemTests.ps1
        // for the setup subscription/vault/VM and re-record instructions.
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMRPMountScript()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMRPMountScript");
        }

        [Fact(Skip = "Skipping for this release because backup job is taking hours of time.")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMSetVaultContext()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMSetVaultContext"
            );
        }

        [Fact(Skip = "To be fixed in upcoming release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMSetVaultProperty()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMSetVaultProperty"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMDiskExclusion()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMDiskExclusion"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMSelectiveDiskRestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMSelectiveDiskRestore"
            );
        }

        [Fact(Skip = "CCY region is down and the testing for DS Move is restricted")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureBackupDataMove()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureBackupDataMove"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureRSVaultMSI()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureRSVaultMSI"
            );
        }

        [Fact(Skip = "to be recorded in next release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMCrossRegionRestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMCrossRegionRestore"
            );
        }

        [Fact(Skip = "Todo hiaga: to be recorded in next release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMRestoreWithMSI()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMRestoreWithMSI"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureRSVaultCMK()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureRSVaultCMK"
            );
        }

        [Fact(Skip = "Todo hiaga: to be recorded in next release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureManagedVMRestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureManagedVMRestore"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMMUA()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMMUA"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureMonitorAlerts()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureMonitorAlerts"
            );
        }
                
        [Fact(Skip = "To record in next release. Similar test case is already recorded.")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureCrossZonalRestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureCrossZonalRestore"
            );
        }

        [Fact(Skip = "sub is depricated because of recent cleanup activities. sgholap to fix this.")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureCrossZonalRestoreToNoZone()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureCrossZonalRestoreToNoZone"
            );
        }

        [Fact(Skip = "to be recorded in next release")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMCRRWithDES()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMCRRWithDES"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVaultPublicNetworkAccess()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVaultPublicNetworkAccess"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVaultImmutability()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVaultImmutability"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVaultSoftDelete()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVaultSoftDelete"
            );
        }

        [Fact(Skip = "setup issue, need new setup to re-record")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzurePERestore()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzurePERestore"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureRestoreWithCVMOsDiskEncryptionSetId()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureRestoreWithCVMOsDiskEncryptionSetId"
            );
        }
        
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMRedoProtection()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMRedoProtection"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMCSBProtection()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMCSBProtection"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMCSBRestoreOLR()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMCSBRestoreOLR"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVaultSourceScan()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVaultSourceScan"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMSourceScan()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMSourceScan"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [Trait(TestConstants.Workload, TestConstants.AzureVM)]
        public void TestAzureVMSourceScanRecoveryPoints()
        {
            TestRunner.RunTestScript(
                $"Import-Module {_IaasVmcommonModule.AsAbsoluteLocation()}",
                $"Import-Module {_IaasVmtestModule.AsAbsoluteLocation()}",
                "Test-AzureVMSourceScanRecoveryPoints"
            );
        }
    }
}
