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

using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.Models;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.ProviderModel;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.ServiceClientAdapterNS;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Helpers;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Properties;
using Microsoft.Azure.Management.Internal.Resources.Models;
using Microsoft.Azure.Management.RecoveryServices.Backup.Models;
using Microsoft.Rest.Azure.OData;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using BackupManagementType = Microsoft.Azure.Management.RecoveryServices.Backup.Models.BackupManagementType;
using CmdletModel = Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.Models;
using CrrModel = Microsoft.Azure.Management.RecoveryServices.Backup.CrossRegionRestore.Models;
using RestAzureNS = Microsoft.Rest.Azure;
using ServiceClientModel = Microsoft.Azure.Management.RecoveryServices.Backup.Models;

namespace Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.ProviderModel
{
    /// <summary>
    /// This class implements methods for azure files backup provider
    /// </summary>
    public class AzureFilesPsBackupProvider : IPsBackupProvider
    {
        private const int defaultOperationStatusRetryTimeInMilliSec = 5 * 1000; // 5 sec
        private const string separator = ";";
        private const CmdletModel.RetentionDurationType defaultFileRetentionType =
            CmdletModel.RetentionDurationType.Days;
        private const int defaultSnapshotRetentionInDays = 5;
        private const int defaultFileRetentionCount = 30;
        private const int defaultDailyRetentionCountForHourly = 5;
        private const int defaultWeeklyRetentionCount = 12;
        private const int defaultMonthlyRetentionCount = 60;
        private const int defaultYearlyRetentionCount = 10;

        Dictionary<Enum, object> ProviderData { get; set; }

        ServiceClientAdapter ServiceClientAdapter { get; set; }

        AzureWorkloadProviderHelper AzureWorkloadProviderHelper { get; set; }

        /// <summary>
        /// Initializes the provider with the data received from the cmdlet layer
        /// </summary>
        /// <param name="providerData">Data from the cmdlet layer intended for the provider</param>
        /// <param name="serviceClientAdapter">Service client adapter for communicating with the backend service</param>
        public void Initialize(
            Dictionary<Enum, object> providerData, ServiceClientAdapter serviceClientAdapter)
        {
            ProviderData = providerData;
            ServiceClientAdapter = serviceClientAdapter;
            AzureWorkloadProviderHelper = new AzureWorkloadProviderHelper(ServiceClientAdapter);
        }

        /// <summary>
        /// Triggers the enable protection operation for the given item
        /// </summary>
        /// <returns>The job response returned from the service</returns>
        public RestAzureNS.AzureOperationResponse<ProtectedItemResource> EnableProtection()
        {
            return EnableOrModifyProtection();
        }

        /// <summary>
        /// Triggers the disable protection operation for the given item
        /// </summary>
        /// <returns>The job response returned from the service</returns>
        public RestAzureNS.AzureOperationResponse<ProtectedItemResource> DisableProtection()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string vaultResourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            bool deleteBackupData = ProviderData.ContainsKey(ItemParams.DeleteBackupData) ?
                (bool)ProviderData[ItemParams.DeleteBackupData] : false;
            string auxiliaryAccessToken = ProviderData.ContainsKey(ResourceGuardParams.Token) ? (string)ProviderData[ResourceGuardParams.Token] : null;

            ItemBase itemBase = (ItemBase)ProviderData[ItemParams.Item];

            AzureFileShareItem item = (AzureFileShareItem)ProviderData[ItemParams.Item];

            AzureFileshareProtectedItem properties = new AzureFileshareProtectedItem();
                        
            return EnableOrModifyProtection(disableWithRetentionData: true);

        }

        public RestAzureNS.AzureOperationResponse DisableProtectionWithDeleteData()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string vaultResourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            bool deleteBackupData = ProviderData.ContainsKey(ItemParams.DeleteBackupData) ?
                (bool)ProviderData[ItemParams.DeleteBackupData] : false;
            string auxiliaryAccessToken = ProviderData.ContainsKey(ResourceGuardParams.Token) ? (string)ProviderData[ResourceGuardParams.Token]: null;
            ItemBase itemBase = (ItemBase)ProviderData[ItemParams.Item];

            AzureFileShareItem item = (AzureFileShareItem)ProviderData[ItemParams.Item];

            string containerUri = "";
            string protectedItemUri = "";
            AzureFileshareProtectedItem properties = new AzureFileshareProtectedItem();

            ValidateAzureFileShareDisableProtectionRequest(itemBase);

            Dictionary<UriEnums, string> keyValueDict = HelperUtils.ParseUri(item.Id);
            containerUri = HelperUtils.GetContainerUri(keyValueDict, item.Id);
            protectedItemUri = HelperUtils.GetProtectedItemUri(keyValueDict, item.Id);

            return ServiceClientAdapter.DeleteProtectedItem(
                                containerUri,
                                protectedItemUri,
                                vaultName: vaultName,
                                resourceGroupName: vaultResourceGroupName,
                                auxiliaryAccessToken,
                                item.Id);
        }

        public RestAzureNS.AzureOperationResponse<ProtectedItemResource> SuspendBackup()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string resourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];

            ItemBase itemBase = (ItemBase)ProviderData[ItemParams.Item];

            string auxiliaryAccessToken = ProviderData.ContainsKey(ResourceGuardParams.Token) ? (string)ProviderData[ResourceGuardParams.Token] : null;
            bool isMUAProtected = true;

            // do validations
            ValidateAzureFileShareDisableProtectionRequest(itemBase);

            Dictionary<UriEnums, string> keyValueDict = HelperUtils.ParseUri(itemBase.Id);
            string containerUri = HelperUtils.GetContainerUri(keyValueDict, itemBase.Id);
            string protectedItemUri = HelperUtils.GetProtectedItemUri(keyValueDict, itemBase.Id);

            AzureFileshareProtectedItem properties = new AzureFileshareProtectedItem();

            properties.ProtectionState = ProtectionState.BackupsSuspended;
            properties.SourceResourceId = itemBase.SourceResourceId;

            ProtectedItemResource serviceClientRequest = new ProtectedItemResource()
            {
                Properties = properties,
            };

            return ServiceClientAdapter.CreateOrUpdateProtectedItem(
                containerUri,
                protectedItemUri,
                serviceClientRequest,
                vaultName: vaultName,
                resourceGroupName: resourceGroupName,
                auxiliaryAccessToken,
                isMUAProtected,
                true);
        }

        public RestAzureNS.AzureOperationResponse<ProtectedItemResource> UndeleteProtection()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string resourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            AzureFileShareItem item = (AzureFileShareItem)ProviderData[ItemParams.Item];

            // Undo (rehydrate) is only valid for an item currently in the soft-deleted state.
            // Guard client-side so a friendly error is thrown instead of a cryptic service rejection.
            if (item.DeleteState != ItemDeleteState.ToBeDeleted)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileShareUndeleteItemNotInSoftDeletedState, item.FriendlyName));
            }

            Dictionary<UriEnums, string> keyValueDict = HelperUtils.ParseUri(item.Id);
            string containerUri = HelperUtils.GetContainerUri(keyValueDict, item.Id);
            string protectedItemUri = HelperUtils.GetProtectedItemUri(keyValueDict, item.Id);

            AzureFileshareProtectedItem properties = new AzureFileshareProtectedItem();
            properties.PolicyId = null;
            properties.ProtectionState = ProtectionState.ProtectionStopped;
            properties.SourceResourceId = item.SourceResourceId;
            properties.IsRehydrate = true;

            ProtectedItemResource serviceClientRequest = new ProtectedItemResource()
            {
                Properties = properties,
            };

            return ServiceClientAdapter.CreateOrUpdateProtectedItem(
                containerUri,
                protectedItemUri,
                serviceClientRequest,
                vaultName: vaultName,
                resourceGroupName: resourceGroupName);
        }

        public List<ContainerBase> ListProtectionContainers()
        {
            CmdletModel.BackupManagementType? backupManagementTypeNullable =
                (CmdletModel.BackupManagementType?)
                    ProviderData[ContainerParams.BackupManagementType];

            if (backupManagementTypeNullable.HasValue)
            {
                ValidateAzureStorageBackupManagementType(backupManagementTypeNullable.Value);
            }

            return AzureWorkloadProviderHelper.ListProtectionContainers(
                ProviderData,
                ServiceClientModel.BackupManagementType.AzureStorage);
        }

        public RestAzureNS.AzureOperationResponse TriggerBackup()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string vaultResourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            ItemBase item = (ItemBase)ProviderData[ItemParams.Item];
            DateTime? expiryDateTime = (DateTime?)ProviderData[ItemParams.ExpiryDateTimeUTC];
            AzureFileShareItem azureFileShareItem = item as AzureFileShareItem;
            BackupRequestResource triggerBackupRequest = new BackupRequestResource();
            AzureFileShareBackupRequest azureFileShareBackupRequest = new AzureFileShareBackupRequest();
            azureFileShareBackupRequest.RecoveryPointExpiryTimeInUtc = expiryDateTime;
            triggerBackupRequest.Properties = azureFileShareBackupRequest;

            return ServiceClientAdapter.TriggerBackup(
               IdUtils.GetValueByName(azureFileShareItem.Id, IdUtils.IdNames.ProtectionContainerName),
               IdUtils.GetValueByName(azureFileShareItem.Id, IdUtils.IdNames.ProtectedItemName),
               triggerBackupRequest,
               vaultName: vaultName,
               resourceGroupName: vaultResourceGroupName);
        }

        public RestAzureNS.AzureOperationResponse TriggerRestore()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string resourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            string vaultLocation = (string)ProviderData[VaultParams.VaultLocation];
            CmdletModel.AzureFileShareRecoveryPoint recoveryPoint = ProviderData[RestoreBackupItemParams.RecoveryPoint]
                as CmdletModel.AzureFileShareRecoveryPoint;
            string copyOptions = (string)ProviderData[RestoreFSBackupItemParams.ResolveConflict];
            string sourceFilePath = ProviderData.ContainsKey(RestoreFSBackupItemParams.SourceFilePath) ?
                (string)ProviderData[RestoreFSBackupItemParams.SourceFilePath] : null;
            string sourceFileType = ProviderData.ContainsKey(RestoreFSBackupItemParams.SourceFileType) ?
                (string)ProviderData[RestoreFSBackupItemParams.SourceFileType] : null;
            string targetStorageAccountName =
                ProviderData.ContainsKey(RestoreFSBackupItemParams.TargetStorageAccountName) ?
                (string)ProviderData[RestoreFSBackupItemParams.TargetStorageAccountName] : null;
            string targetFileShareName = ProviderData.ContainsKey(RestoreFSBackupItemParams.TargetFileShareName) ?
                (string)ProviderData[RestoreFSBackupItemParams.TargetFileShareName] : null;
            string targetFolder = ProviderData.ContainsKey(RestoreFSBackupItemParams.TargetFolder) ?
                (string)ProviderData[RestoreFSBackupItemParams.TargetFolder] : null;
            string[] multipleSourceFilePaths = ProviderData.ContainsKey(RestoreFSBackupItemParams.MultipleSourceFilePath) ?
                (string[])ProviderData[RestoreFSBackupItemParams.MultipleSourceFilePath] : null;
            string auxiliaryAccessToken = ProviderData.ContainsKey(ResourceGuardParams.Token) ? (string)ProviderData[ResourceGuardParams.Token] : null;
            bool isMUAOperation = ProviderData.ContainsKey(ResourceGuardParams.IsMUAOperation) ? (bool)ProviderData[ResourceGuardParams.IsMUAOperation] : false;
            bool useSecondaryRegion = (bool)ProviderData[CRRParams.UseSecondaryRegion];
            string secondaryRegion = useSecondaryRegion ? (string)ProviderData[CRRParams.SecondaryRegion] : null;

            // Azure Files identity-based restore (MSI) + Cross-Subscription Restore (CSR) inputs.
            bool restoreWithSystemAssignedIdentity = ProviderData.ContainsKey(RestoreFSBackupItemParams.IsSystemAssignedIdentity) &&
                (bool)ProviderData[RestoreFSBackupItemParams.IsSystemAssignedIdentity];
            string restoreUserAssignedIdentityArmUrl = ProviderData.ContainsKey(RestoreFSBackupItemParams.UserAssignedIdentityArmUrl) ?
                (string)ProviderData[RestoreFSBackupItemParams.UserAssignedIdentityArmUrl] : null;
            string targetSubscriptionId = ProviderData.ContainsKey(RestoreFSBackupItemParams.TargetSubscriptionId) ?
                (string)ProviderData[RestoreFSBackupItemParams.TargetSubscriptionId] : null;

            if (!string.IsNullOrEmpty(targetSubscriptionId) && string.IsNullOrEmpty(targetStorageAccountName))
            {
                throw new ArgumentException(Resources.AzureFileTargetSubscriptionRequiresStorageAccount);
            }

            //validate file recovery request
            ValidateFileRestoreRequest(sourceFilePath, sourceFileType, multipleSourceFilePaths);

            // CRR supports only Full Share Restore for AFS; item-level restore is not supported cross-region
            if (useSecondaryRegion && (sourceFilePath != null || multipleSourceFilePaths != null))
            {
                throw new ArgumentException(Resources.AzureFileShareCrossRegionRestoreItemLevelNotSupported);
            }

            // CRR supports only Alternate Location Restore for AFS; both target storage account and target file share are required
            if (useSecondaryRegion && (string.IsNullOrEmpty(targetStorageAccountName) || targetFileShareName == null))
            {
                throw new ArgumentException(Resources.AzureFileShareCrossRegionRestoreAlrOnly);
            }

            if (useSecondaryRegion &&
                (restoreWithSystemAssignedIdentity ||
                 !string.IsNullOrEmpty(restoreUserAssignedIdentityArmUrl)))
            {
                throw new ArgumentException(Resources.AzureFileShareCrossRegionRestoreIdentityNotSupported);
            }

            //validate alternate location restore request
            ValidateLocationRestoreRequest(targetFileShareName, targetStorageAccountName, targetFolder);

            if (targetFileShareName != null && targetStorageAccountName != null && targetFolder == null)
            {
                targetFolder = "/";
            }

            GenericResource storageAccountResource = ServiceClientAdapter.GetStorageAccountResource(recoveryPoint.ContainerName.Split(';')[2]);
            GenericResource targetStorageAccountResource = null;
            string targetStorageAccountLocation = null;
            if (!string.IsNullOrEmpty(targetStorageAccountName))
            {                
                // For Cross-Subscription Restore (CSR), resolve the target storage account in the target subscription.
                targetStorageAccountResource = ServiceClientAdapter.GetStorageAccountResource(targetStorageAccountName, targetSubscriptionId);
                
                if(targetStorageAccountResource == null)
                {
                    throw new ArgumentException(string.Format(Resources.InvalidTargetStorageAccount));
                }

                targetStorageAccountLocation = targetStorageAccountResource.Location;
            }

            List<RestoreFileSpecs> restoreFileSpecs = null;
            TargetAFSRestoreInfo targetDetails = null;
            RestoreFileSpecs restoreFileSpec = new RestoreFileSpecs();
            AzureFileShareRestoreRequest restoreRequest = new AzureFileShareRestoreRequest();
            restoreRequest.CopyOptions = copyOptions;

            restoreRequest.SourceResourceId = storageAccountResource.Id;
            if (sourceFilePath != null)
            {
                restoreFileSpec.Path = sourceFilePath;
                restoreFileSpec.FileSpecType = sourceFileType;
                restoreRequest.RestoreRequestType = RestoreRequestType.ItemLevelRestore;
                if (targetFolder != null)
                {
                    //scenario : item level restore for alternate location
                    restoreFileSpec.TargetFolderPath = targetFolder;
                    targetDetails = new TargetAFSRestoreInfo();
                    targetDetails.Name = targetFileShareName;
                    targetDetails.TargetResourceId = targetStorageAccountResource.Id;
                    restoreRequest.RecoveryType = RecoveryType.AlternateLocation;
                }
                else
                {
                    //scenario : item level restore for original location
                    restoreFileSpec.TargetFolderPath = null;
                    restoreRequest.RecoveryType = RecoveryType.OriginalLocation;
                }

                restoreFileSpecs = new List<RestoreFileSpecs>();
                restoreFileSpecs.Add(restoreFileSpec);
            }
            else if(multipleSourceFilePaths != null)
            {
                restoreFileSpecs = new List<RestoreFileSpecs>();
                foreach (string filepath in multipleSourceFilePaths)
                {
                    RestoreFileSpecs fileSpec = new RestoreFileSpecs();
                    fileSpec.Path = filepath;
                    fileSpec.FileSpecType = sourceFileType;
                    restoreRequest.RestoreRequestType = RestoreRequestType.ItemLevelRestore;
                    if(targetFolder != null)
                    {
                        fileSpec.TargetFolderPath = targetFolder;
                        targetDetails = new TargetAFSRestoreInfo();
                        targetDetails.Name = targetFileShareName;
                        targetDetails.TargetResourceId = targetStorageAccountResource.Id;
                        restoreRequest.RecoveryType = RecoveryType.AlternateLocation;
                    }
                    else
                    {
                        fileSpec.TargetFolderPath = null;
                        restoreRequest.RecoveryType = RecoveryType.OriginalLocation;
                    }
                    restoreFileSpecs.Add(fileSpec);
                }
            }
            else
            {
                restoreRequest.RestoreRequestType = RestoreRequestType.FullShareRestore;
                if (targetFolder != null)
                {
                    //scenario : full level restore for alternate location
                    restoreFileSpec.Path = null;
                    restoreFileSpec.TargetFolderPath = targetFolder;
                    restoreFileSpec.FileSpecType = null;
                    restoreFileSpecs = new List<RestoreFileSpecs>();
                    restoreFileSpecs.Add(restoreFileSpec);
                    targetDetails = new TargetAFSRestoreInfo();
                    targetDetails.Name = targetFileShareName;
                    targetDetails.TargetResourceId = targetStorageAccountResource.Id;
                    restoreRequest.RecoveryType = RecoveryType.AlternateLocation;
                }
                else
                {
                    //scenario : full level restore for original location
                    restoreRequest.RecoveryType = RecoveryType.OriginalLocation;
                }
            }

            restoreRequest.RestoreFileSpecs = restoreFileSpecs;
            restoreRequest.TargetDetails = targetDetails;

            // Identity-based restore (MSI): the restore identity may differ from the one on the storage account.
            if (restoreWithSystemAssignedIdentity || !string.IsNullOrEmpty(restoreUserAssignedIdentityArmUrl))
            {
                IdentityInfo restoreIdentityInfo = new IdentityInfo();
                if (restoreWithSystemAssignedIdentity)
                {
                    restoreIdentityInfo.IsSystemAssignedIdentity = true;
                }
                else
                {
                    restoreIdentityInfo.IsSystemAssignedIdentity = false;
                    restoreIdentityInfo.ManagedIdentityResourceId = restoreUserAssignedIdentityArmUrl;
                }
                restoreRequest.IdentityInfo = restoreIdentityInfo;
            }

            RestoreRequestResource triggerRestoreRequest = new RestoreRequestResource();
            triggerRestoreRequest.Properties = restoreRequest;

            // check for MUA
            bool isMUAProtected = isMUAOperation;

            // CRR path: serialize restoreRequest to CRR model and trigger cross-region restore
            if (useSecondaryRegion)
            {
                var restoreRequestSerialized = JsonConvert.SerializeObject(restoreRequest);
                CrrModel.AzureFileShareRestoreRequest restoreRequestCrr =
                    JsonConvert.DeserializeObject<CrrModel.AzureFileShareRestoreRequest>(restoreRequestSerialized);

                // The two model types are bridged via JSON, so guard against a silently-dropped payload
                // and confirm the key fields survived the round-trip before triggering the restore.
                if (restoreRequestCrr == null ||
                    restoreRequestCrr.TargetDetails == null ||
                    string.IsNullOrEmpty(restoreRequestCrr.SourceResourceId))
                {
                    throw new ArgumentException(Resources.AzureFileShareCrossRegionRestoreRequestBuildFailed);
                }

                CrrModel.CrrAccessToken accessToken = ServiceClientAdapter.GetCRRAccessToken(
                    recoveryPoint, secondaryRegion,
                    vaultName: vaultName, resourceGroupName: resourceGroupName,
                    backupManagementType: ServiceClientModel.BackupManagementType.AzureStorage);

                CrrModel.CrossRegionRestoreRequest crrRestoreRequest = new CrrModel.CrossRegionRestoreRequest();
                crrRestoreRequest.CrossRegionRestoreAccessDetails = accessToken;
                crrRestoreRequest.RestoreRequest = restoreRequestCrr;

                return ServiceClientAdapter.RestoreDiskSecondryRegion(
                    recoveryPoint,
                    crrRestoreRequest,
                    targetStorageAccountLocation,
                    secondaryRegion: secondaryRegion);
            }

            var response = ServiceClientAdapter.RestoreDisk(
                recoveryPoint,
                targetStorageAccountLocation = targetStorageAccountLocation ?? storageAccountResource.Location,
                triggerRestoreRequest,
                vaultName: vaultName,
                resourceGroupName: resourceGroupName,
                vaultLocation: vaultLocation ?? ServiceClientAdapter.BmsAdapter.GetResourceLocation(),
                auxiliaryAccessToken,
                isMUAProtected);
            return response;
        }

        public ProtectedItemResource GetProtectedItem()
        {
            throw new NotImplementedException();
        }

        public RecoveryPointBase GetRecoveryPointDetails()
        {
            return AzureWorkloadProviderHelper.GetRecoveryPointDetails(ProviderData);
        }

        public List<RecoveryPointBase> ListRecoveryPoints()
        {
            return AzureWorkloadProviderHelper.ListRecoveryPoints(ProviderData);
        }

        public ProtectionPolicyResource CreatePolicy()
        {
            return CreateorModifyPolicy().Body;
        }

        public RestAzureNS.AzureOperationResponse<ProtectionPolicyResource> ModifyPolicy()
        {
            return CreateorModifyPolicy();
        }

        private RestAzureNS.AzureOperationResponse<ProtectionPolicyResource> CreateorModifyPolicy()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string resourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            string policyName = ProviderData.ContainsKey(PolicyParams.PolicyName) ?
                (string)ProviderData[PolicyParams.PolicyName] : null;

            string auxiliaryAccessToken = ProviderData.ContainsKey(ResourceGuardParams.Token) ? (string)ProviderData[ResourceGuardParams.Token] : null;
            bool isMUAOperation = ProviderData.ContainsKey(ResourceGuardParams.IsMUAOperation) ? (bool)ProviderData[ResourceGuardParams.IsMUAOperation] : false;
            ProtectionPolicyResource existingPolicy = ProviderData.ContainsKey(PolicyParams.ExistingPolicy) ? (ProtectionPolicyResource)ProviderData[PolicyParams.ExistingPolicy] : null;

            RetentionPolicyBase retentionPolicy =
                ProviderData.ContainsKey(PolicyParams.RetentionPolicy) ?
                (RetentionPolicyBase)ProviderData[PolicyParams.RetentionPolicy] :
                null;
            SchedulePolicyBase schedulePolicy =
                ProviderData.ContainsKey(PolicyParams.SchedulePolicy) ?
                (SchedulePolicyBase)ProviderData[PolicyParams.SchedulePolicy] :
                null;
            PolicyBase policy =
                ProviderData.ContainsKey(PolicyParams.ProtectionPolicy) ?
                (PolicyBase)ProviderData[PolicyParams.ProtectionPolicy] :
                null;

            CmdletModel.ScheduleRunType ScheduleRunFrequency = (schedulePolicy != null) ? ((CmdletModel.SimpleSchedulePolicy)schedulePolicy).ScheduleRunFrequency :
                ((policy != null) ? ((CmdletModel.SimpleSchedulePolicy)((AzureFileSharePolicy)policy).SchedulePolicy).ScheduleRunFrequency : 0);


            if (schedulePolicy != null && ScheduleRunFrequency == CmdletModel.ScheduleRunType.Hourly &&
                ((CmdletModel.SimpleSchedulePolicy)schedulePolicy).ScheduleWindowStartTime != null)
            {
                ((CmdletModel.SimpleSchedulePolicy)schedulePolicy).ScheduleWindowStartTime = ((DateTime)(((CmdletModel.SimpleSchedulePolicy)schedulePolicy).ScheduleWindowStartTime)).ToUniversalTime();
            }

            ProtectionPolicyResource serviceClientRequest = new ProtectionPolicyResource();
            
            if (policy != null) // modify policy
            {                
                // do validations
                ValidateAzureFileProtectionPolicy(policy);
                Logger.Instance.WriteDebug("Validation of Protection Policy is successful");
                
                // RetentionPolicy and SchedulePolicy both should not be empty
                if (retentionPolicy == null && schedulePolicy == null)
                {
                    throw new ArgumentException(Resources.BothRetentionAndSchedulePoliciesEmpty);
                }

                // validate RetentionPolicy and SchedulePolicy
                if (schedulePolicy != null)
                {
                    AzureWorkloadProviderHelper.ValidateSimpleSchedulePolicy(schedulePolicy, BackupManagementType.AzureStorage);
                    ((AzureFileSharePolicy)policy).SchedulePolicy = schedulePolicy;
                    Logger.Instance.WriteDebug("Validation of Schedule policy is successful");
                }
                                
                if (retentionPolicy != null)
                {
                    if (ProviderData.TryGetValue(PolicyParams.RetentionPolicy, out var retentionPolicyObj) && retentionPolicyObj != null)
                    {
                        if (retentionPolicyObj.GetType() == typeof(CmdletModel.VaultRetentionPolicy))
                        {
                            AzureWorkloadProviderHelper.ValidateVaultRetentionPolicy((CmdletModel.VaultRetentionPolicy)retentionPolicyObj, BackupManagementType.AzureStorage, ScheduleRunFrequency);
                            ((AzureFileSharePolicy)policy).RetentionPolicy = retentionPolicy;
                            Logger.Instance.WriteDebug("Validation of Retention policy is successful");
                        }
                        else if (retentionPolicyObj.GetType() == typeof(CmdletModel.LongTermRetentionPolicy))
                        {
                            AzureWorkloadProviderHelper.ValidateLongTermRetentionPolicy((CmdletModel.LongTermRetentionPolicy)retentionPolicyObj, BackupManagementType.AzureStorage, ScheduleRunFrequency);
                            ((AzureFileSharePolicy)policy).RetentionPolicy = retentionPolicy;
                            Logger.Instance.WriteDebug("Validation of Retention policy is successful");
                        }
                    }
                }

                // copy the backupSchedule time to retentionPolicy after converting to UTC
                AzureWorkloadProviderHelper.CopyScheduleTimeToRetentionTimes(
                    (CmdletModel.LongTermRetentionPolicy)((AzureFileSharePolicy)policy).RetentionPolicy,
                    (CmdletModel.SimpleSchedulePolicy)((AzureFileSharePolicy)policy).SchedulePolicy);
                Logger.Instance.WriteDebug("Copy of RetentionTime from with SchedulePolicy to RetentionPolicy is successful");

                // Now validate both RetentionPolicy and SchedulePolicy matches or not
                PolicyHelpers.ValidateLongTermRetentionPolicyWithSimpleSchedulePolicy(
                    (CmdletModel.LongTermRetentionPolicy)((AzureFileSharePolicy)policy).RetentionPolicy,
                    (CmdletModel.SimpleSchedulePolicy)((AzureFileSharePolicy)policy).SchedulePolicy);
                Logger.Instance.WriteDebug("Validation of Retention policy with Schedule policy is successful");

                // construct Service Client policy request                           
                AzureFileShareProtectionPolicy azureFileShareProtectionPolicy = new AzureFileShareProtectionPolicy();
                azureFileShareProtectionPolicy.SchedulePolicy = PolicyHelpers.GetServiceClientSimpleSchedulePolicy(
                                (CmdletModel.SimpleSchedulePolicy)((AzureFileSharePolicy)policy).SchedulePolicy);
                
                if (((AzureFileSharePolicy)policy).RetentionPolicy is CmdletModel.VaultRetentionPolicy)
                {
                    int SnapshotRetentionInDays = ((CmdletModel.VaultRetentionPolicy)((AzureFileSharePolicy)policy).RetentionPolicy).SnapshotRetentionInDays;
                    ServiceClientModel.RetentionPolicy retPol = PolicyHelpers.GetServiceClientLongTermRetentionPolicy(
                                                    (CmdletModel.LongTermRetentionPolicy)((AzureFileSharePolicy)policy).RetentionPolicy);
                    azureFileShareProtectionPolicy.VaultRetentionPolicy = new ServiceClientModel.VaultRetentionPolicy(retPol, SnapshotRetentionInDays);
                    azureFileShareProtectionPolicy.RetentionPolicy = null;
                }
                else
                {
                    azureFileShareProtectionPolicy.RetentionPolicy = PolicyHelpers.GetServiceClientLongTermRetentionPolicy(
                                                    (CmdletModel.LongTermRetentionPolicy)((AzureFileSharePolicy)policy).RetentionPolicy);
                    azureFileShareProtectionPolicy.VaultRetentionPolicy = null;
                }

                // timeZone should be customizable                
                string timeZone = ((CmdletModel.SimpleSchedulePolicy)((AzureFileSharePolicy)policy).SchedulePolicy).ScheduleRunTimeZone;
                if (timeZone != null)
                {
                    azureFileShareProtectionPolicy.TimeZone = timeZone;
                }
                else
                {
                    azureFileShareProtectionPolicy.TimeZone = DateTimeKind.Utc.ToString().ToUpper();
                }

                azureFileShareProtectionPolicy.WorkLoadType = ConversionUtils.GetServiceClientWorkloadType(policy.WorkloadType.ToString());
                
                

                serviceClientRequest.Properties = azureFileShareProtectionPolicy;
            }
            else
            {                
                CmdletModel.WorkloadType workloadType =
                (CmdletModel.WorkloadType)ProviderData[PolicyParams.WorkloadType];
                
                // do validations
                ValidateAzureFilesWorkloadType(workloadType);
                
                AzureWorkloadProviderHelper.ValidateSimpleSchedulePolicy(schedulePolicy, BackupManagementType.AzureStorage);                
                Logger.Instance.WriteDebug("Validation of Schedule policy is successful");

                // validate RetentionPolicy
                if (ProviderData.TryGetValue(PolicyParams.RetentionPolicy, out var retentionPolicyObj) && retentionPolicyObj != null)
                {
                    if (retentionPolicyObj.GetType() == typeof(CmdletModel.VaultRetentionPolicy))
                    {
                        AzureWorkloadProviderHelper.ValidateVaultRetentionPolicy((CmdletModel.VaultRetentionPolicy)retentionPolicyObj, BackupManagementType.AzureStorage, ScheduleRunFrequency);
                        Logger.Instance.WriteDebug("Validation of Retention policy is successful");
                    }
                    else if (retentionPolicyObj.GetType() == typeof(CmdletModel.LongTermRetentionPolicy))
                    {
                        AzureWorkloadProviderHelper.ValidateLongTermRetentionPolicy((CmdletModel.LongTermRetentionPolicy)retentionPolicyObj, BackupManagementType.AzureStorage, ScheduleRunFrequency);
                        Logger.Instance.WriteDebug("Validation of Retention policy is successful");
                    }
                }
                
                // update the retention times from backupSchedule to retentionPolicy after converting to UTC           
                AzureWorkloadProviderHelper.CopyScheduleTimeToRetentionTimes((CmdletModel.LongTermRetentionPolicy)retentionPolicy,
                                                 (CmdletModel.SimpleSchedulePolicy)schedulePolicy);
                Logger.Instance.WriteDebug("Copy of RetentionTime from with SchedulePolicy to RetentionPolicy is successful");

                // Now validate both RetentionPolicy and SchedulePolicy together
                PolicyHelpers.ValidateLongTermRetentionPolicyWithSimpleSchedulePolicy(
                                    (CmdletModel.LongTermRetentionPolicy)retentionPolicy,
                                    (CmdletModel.SimpleSchedulePolicy)schedulePolicy);
                Logger.Instance.WriteDebug("Validation of Retention policy with Schedule policy is successful");

                // construct Service Client policy request                            
                AzureFileShareProtectionPolicy azureFileShareProtectionPolicy = new AzureFileShareProtectionPolicy();
                azureFileShareProtectionPolicy.SchedulePolicy = PolicyHelpers.GetServiceClientSimpleSchedulePolicy(
                                                    (CmdletModel.SimpleSchedulePolicy)schedulePolicy);
                
                if (retentionPolicy is CmdletModel.VaultRetentionPolicy)
                {
                    int SnapshotRetentionInDays = ((CmdletModel.VaultRetentionPolicy)retentionPolicy).SnapshotRetentionInDays;
                    ServiceClientModel.RetentionPolicy retPol = PolicyHelpers.GetServiceClientLongTermRetentionPolicy(
                                                    (CmdletModel.LongTermRetentionPolicy)retentionPolicy);
                    azureFileShareProtectionPolicy.VaultRetentionPolicy = new ServiceClientModel.VaultRetentionPolicy(retPol, SnapshotRetentionInDays);
                    azureFileShareProtectionPolicy.RetentionPolicy = null;
                }
                else
                {
                    azureFileShareProtectionPolicy.RetentionPolicy = PolicyHelpers.GetServiceClientLongTermRetentionPolicy(
                                                    (CmdletModel.LongTermRetentionPolicy)retentionPolicy);
                    azureFileShareProtectionPolicy.VaultRetentionPolicy = null;
                }

                // timeZone should be customizable                
                string timeZone = ((CmdletModel.SimpleSchedulePolicy)schedulePolicy).ScheduleRunTimeZone;
                if (timeZone != null)
                {
                    azureFileShareProtectionPolicy.TimeZone = timeZone;
                }
                else
                {
                    azureFileShareProtectionPolicy.TimeZone = DateTimeKind.Utc.ToString().ToUpper();
                }

                azureFileShareProtectionPolicy.WorkLoadType = ConversionUtils.GetServiceClientWorkloadType(workloadType.ToString());


                serviceClientRequest.Properties = azureFileShareProtectionPolicy;
            }

            // check for MUA
            bool isMUAProtected = false;
            if (existingPolicy != null)
            {
                isMUAProtected = AzureWorkloadProviderHelper.checkMUAForModifyPolicy(existingPolicy, serviceClientRequest, isMUAOperation);
            }

            return ServiceClientAdapter.CreateOrUpdateProtectionPolicy(
                policyName = policyName ?? policy.Name,
                serviceClientRequest,
                vaultName: vaultName,
                resourceGroupName: resourceGroupName,
                auxiliaryAccessToken,
                isMUAProtected);
        }

        public RPMountScriptDetails ProvisionItemLevelRecoveryAccess()

        {
            throw new NotImplementedException();
        }

        public void RevokeItemLevelRecoveryAccess()

        {
            throw new NotImplementedException();
        }

        public List<CmdletModel.BackupEngineBase> ListBackupManagementServers()
        {
            throw new NotImplementedException();
        }

        public ProtectionPolicyResource GetPolicy()
        {
            throw new NotImplementedException();
        }

        public void DeletePolicy()
        {
            throw new NotImplementedException();
        }

        private WorkloadProtectableItemResource GetAzureFileShareProtectableObject(
            string azureFileShareName,
            string storageAccountName,
            string accessType = null,
            IdentityInfo requestedIdentityInfo = null,
            bool forceReregister = false,
            Func<bool> confirmReregister = null,
            string vaultName = null,
            string vaultResourceGroupName = null)
        {   
            //get registered storage accounts
            bool isRegistered = false;            
            string storageContainerName = null;
            List<ContainerBase> registeredStorageAccounts =
                GetRegisteredStorageAccounts(vaultName, vaultResourceGroupName);
            ContainerBase registeredStorageAccount = registeredStorageAccounts.Find(
                storageAccount => string.Compare(
                    storageAccount.Name.Split(';').Last(),
                    storageAccountName,
                    true) == 0);
            if (registeredStorageAccount != null)
            {
                isRegistered = true;
                storageContainerName = "StorageContainer;" + registeredStorageAccount.Name;
                Logger.Instance.WriteDebug("Storage account was already registered");

                // If identity-based access (or an explicit access type) was requested, compare it against the
                // existing registration and re-register the storage account when it differs.
                if (!string.IsNullOrEmpty(accessType))
                {
                    ReregisterStorageAccount(
                        registeredStorageAccount,
                        storageAccountName,
                        accessType,
                        requestedIdentityInfo,
                        forceReregister,
                        confirmReregister,
                        vaultName,
                        vaultResourceGroupName);
                }
            }

            //get unregistered storage account, trigger discovery if not found.
            bool isBreak = false;
            bool isRefreshed = false; // have we triggered discovery yet
            while (!isRegistered && !isBreak )
            {                   
                List<ProtectableContainerResource> unregisteredStorageAccounts =
                    GetUnRegisteredStorageAccounts(vaultName, vaultResourceGroupName);
                ProtectableContainerResource unregisteredStorageAccount = unregisteredStorageAccounts.Find(
                    storageAccount => string.Compare(
                        storageAccount.Name.Split(';').Last(),
                        storageAccountName,
                        true) == 0);

                // refresh containers as the given storage account is not found
                if (unregisteredStorageAccount == null && !isRefreshed)
                {
                    ODataQuery<BMSRefreshContainersQueryObject> queryParam = new ODataQuery<BMSRefreshContainersQueryObject>(
                        q => q.BackupManagementType == ServiceClientModel.BackupManagementType.AzureStorage);
                    AzureWorkloadProviderHelper.RefreshContainer(vaultName, vaultResourceGroupName, queryParam);

                    isRefreshed = true;
                    Logger.Instance.WriteDebug("Triggered container discovery");
                }
                else {
                    isBreak = true; // we explicitly break while loop after second execution
                }                

                if (unregisteredStorageAccount != null)
                {
                    //unregistered
                    //check for source Id for storageAccountId in ProtectionContainerResource
                    storageContainerName = unregisteredStorageAccount.Name;
                    ProtectionContainerResource protectionContainerResource =
                        new ProtectionContainerResource(unregisteredStorageAccount.Id,
                        unregisteredStorageAccount.Name);
                    AzureStorageContainer azureStorageContainer = new AzureStorageContainer(
                        friendlyName: storageAccountName,
                        backupManagementType: ServiceClientModel.BackupManagementType.AzureStorage,
                        sourceResourceId: unregisteredStorageAccount.Properties.ContainerId,
                        resourceGroup: vaultResourceGroupName);

                    // Identity-based access (MSI): stamp the access type + identity on the register request.
                    if (!string.IsNullOrEmpty(accessType))
                    {
                        azureStorageContainer.AccessType = accessType;
                        azureStorageContainer.IdentityInfo = requestedIdentityInfo;
                    }

                    protectionContainerResource.Properties = azureStorageContainer;
                    AzureWorkloadProviderHelper.RegisterContainer(unregisteredStorageAccount.Name,
                        protectionContainerResource,
                        vaultName,
                        vaultResourceGroupName);

                    isRegistered = true;
                    Logger.Instance.WriteDebug("Registered a new storage account");
                }                
            }

            //get protectable item, trigger inquiry if item not found
            bool isInquired =false;
            isBreak = false;
            WorkloadProtectableItemResource protectableObjectResource = null;
            while (!isBreak) 
            {
                protectableObjectResource = GetProtectableItem(vaultName, vaultResourceGroupName, azureFileShareName, storageAccountName);
                
                //inquiry
                if (protectableObjectResource == null  && !isInquired)
                {
                    AzureWorkloadProviderHelper.TriggerInquiry(vaultName, vaultResourceGroupName,
                        storageContainerName, ServiceClientModel.WorkloadType.AzureFileShare);
                    
                    isInquired = true;
                    Logger.Instance.WriteDebug("Triggered protectable item inquiry");
                }
                else
                {
                    isBreak = true;
                }
            }

            if (protectableObjectResource == null)
            {
                // Container is not discovered. Throw exception
                string errorMessage = string.Format(
                    Resources.AFSDiscoveryFailure,
                    azureFileShareName,
                    vaultResourceGroupName);
                Logger.Instance.WriteDebug(errorMessage);
                Logger.Instance.WriteError(
                    new ErrorRecord(new Exception(Resources.FileShareNotDiscovered),
                        string.Empty, ErrorCategory.InvalidArgument, null));
            }

            return protectableObjectResource;
        }

        /// <summary>
        /// Builds the <see cref="IdentityInfo"/> for identity-based Azure Files access from the supplied params.
        /// Returns null for key-based access (no identity).
        /// </summary>
        private static IdentityInfo BuildAfsIdentityInfo(string accessType, bool isSystemAssignedIdentity, string userAssignedIdentityArmUrl)
        {
            if (string.IsNullOrEmpty(accessType) ||
                !string.Equals(accessType, ServiceClientModel.AccessType.IdentityBased, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            IdentityInfo identityInfo = new IdentityInfo();
            if (isSystemAssignedIdentity)
            {
                identityInfo.IsSystemAssignedIdentity = true;
            }
            else
            {
                identityInfo.IsSystemAssignedIdentity = false;
                identityInfo.ManagedIdentityResourceId = userAssignedIdentityArmUrl;
            }
            return identityInfo;
        }

        /// <summary>
        /// Compares the requested access type / identity against the existing registration and re-registers the
        /// storage account (operationType = Reregister) when they differ. When nothing changed this is a no-op.
        /// A change requires -Force (acts as the re-registration confirmation gate).
        /// </summary>
        private void ReregisterStorageAccount(
            ContainerBase registeredStorageAccount,
            string storageAccountName,
            string accessType,
            IdentityInfo requestedIdentityInfo,
            bool forceReregister,
            Func<bool> confirmReregister,
            string vaultName,
            string vaultResourceGroupName)
        {
            AzureFileShareContainer container = (AzureFileShareContainer)registeredStorageAccount;

            string existingAccessType = container.AccessType;
            IdentityInfo existingIdentity = container.IdentityInfo;

            bool accessTypeChanged = !string.Equals(
                existingAccessType ?? ServiceClientModel.AccessType.KeyBased,
                accessType,
                StringComparison.OrdinalIgnoreCase);

            bool identityChanged = !AreIdentitiesEqual(existingIdentity, requestedIdentityInfo);

            if (!accessTypeChanged && !identityChanged)
            {
                // Same access type + identity: nothing to do.
                Logger.Instance.WriteDebug("Storage account already registered with the requested access type / identity; skipping re-registration.");
                return;
            }

            if (!forceReregister &&
                (confirmReregister == null || !confirmReregister()))
            {
                throw new ArgumentException(Resources.AFSReregisterCanceled);
            }

            string containerUri = HelperUtils.GetContainerUri(
                HelperUtils.ParseUri(container.Id), container.Id);

            ProtectionContainerResource protectionContainerResource =
                new ProtectionContainerResource(container.Id, containerUri);

            AzureStorageContainer storageContainer = new AzureStorageContainer(
                friendlyName: storageAccountName,
                backupManagementType: ServiceClientModel.BackupManagementType.AzureStorage,
                sourceResourceId: container.SourceResourceId,
                resourceGroup: vaultResourceGroupName,
                operationType: ServiceClientModel.OperationType.Reregister,
                accessType: accessType,
                identityInfo: requestedIdentityInfo);

            protectionContainerResource.Properties = storageContainer;

            AzureWorkloadProviderHelper.RegisterContainer(
                containerUri,
                protectionContainerResource,
                vaultName,
                vaultResourceGroupName);

            Logger.Instance.WriteDebug("Re-registered storage account with new access type / identity.");
        }

        private static bool AreIdentitiesEqual(IdentityInfo a, IdentityInfo b)
        {
            if (a == null && b == null)
            {
                return true;
            }
            if (a == null || b == null)
            {
                return false;
            }

            bool aSystem = a.IsSystemAssignedIdentity ?? false;
            bool bSystem = b.IsSystemAssignedIdentity ?? false;
            if (aSystem != bSystem)
            {
                return false;
            }

            return string.Equals(
                a.ManagedIdentityResourceId ?? string.Empty,
                b.ManagedIdentityResourceId ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }

        private WorkloadProtectableItemResource GetProtectableItem(string vaultName, string vaultResourceGroupName,
            string azureFileShareName, string storageAccountName)
        {
            WorkloadProtectableItemResource protectableObjectResource = null;
            ODataQuery<BmspoQueryObject> queryParam = new ODataQuery<BmspoQueryObject>(
                q => q.BackupManagementType
                     == ServiceClientModel.BackupManagementType.AzureStorage);

            var protectableItemList = ServiceClientAdapter.ListProtectableItem(
                queryParam,
                vaultName: vaultName,
                resourceGroupName: vaultResourceGroupName);

            if (protectableItemList.Count == 0)
            {
                //Container is not discovered
                Logger.Instance.WriteDebug(Resources.ContainerNotDiscovered);
            }

            foreach (var protectableItem in protectableItemList)
            {
                AzureFileShareProtectableItem azureFileShareProtectableItem =
                    (AzureFileShareProtectableItem)protectableItem.Properties;
                if (azureFileShareProtectableItem != null &&
                    string.Compare(azureFileShareProtectableItem.FriendlyName, azureFileShareName, true) == 0 &&
                    string.Compare(azureFileShareProtectableItem.ParentContainerFriendlyName, storageAccountName, true) == 0)
                {
                    protectableObjectResource = protectableItem;
                    break;
                }
            }
            return protectableObjectResource;
        }

        private List<ContainerBase> GetRegisteredStorageAccounts(
            string vaultName = null,
            string vaultResourceGroupName = null)
        {
            ODataQuery<BMSContainerQueryObject> queryParams =
                new ODataQuery<BMSContainerQueryObject>(
                    q => q.BackupManagementType == ServiceClientModel.BackupManagementType.AzureStorage);

            var listResponse = ServiceClientAdapter.ListContainers(
                queryParams,
                vaultName: vaultName,
                resourceGroupName: vaultResourceGroupName);

            return ConversionHelpers.GetContainerModelList(listResponse);
        }

        private List<ProtectableContainerResource> GetUnRegisteredStorageAccounts(
            string vaultName = null,
            string vaultResourceGroupName = null)
        {
            ODataQuery<BMSContainerQueryObject> queryParams =
                new ODataQuery<BMSContainerQueryObject>(
                    q => q.BackupManagementType == ServiceClientModel.BackupManagementType.AzureStorage);

            var listResponse = ServiceClientAdapter.ListUnregisteredContainers(
                queryParams,
                vaultName: vaultName,
                resourceGroupName: vaultResourceGroupName);

            return listResponse.ToList();
        }

        private ContainerBase GetRegisteredStorageAccount(
            string storageAccountName,
            string vaultName = null,
            string vaultResourceGroupName = null)
        {
            ODataQuery<BMSContainerQueryObject> queryParams =
                new ODataQuery<BMSContainerQueryObject>(
                    q => q.BackupManagementType == ServiceClientModel.BackupManagementType.AzureStorage &&
                         q.FriendlyName == storageAccountName);

            var listResponse = ServiceClientAdapter.ListContainers(
                queryParams,
                vaultName: vaultName,
                resourceGroupName: vaultResourceGroupName);

            List<ContainerBase> containerModels = ConversionHelpers.GetContainerModelList(listResponse);

            return containerModels.FirstOrDefault(
                storageAccount => string.Equals(
                    storageAccount.Name.Split(';').Last(),
                    storageAccountName,
                    StringComparison.OrdinalIgnoreCase));
        }

        private ProtectableContainerResource GetUnregisteredStorageAccount(
            string storageAccountName,
            string vaultName = null,
            string vaultResourceGroupName = null)
        {
            ODataQuery<BMSContainerQueryObject> queryParams =
                new ODataQuery<BMSContainerQueryObject>(
                    q => q.BackupManagementType == ServiceClientModel.BackupManagementType.AzureStorage &&
                         q.FriendlyName == storageAccountName);

            var listResponse = ServiceClientAdapter.ListUnregisteredContainers(
                queryParams,
                vaultName: vaultName,
                resourceGroupName: vaultResourceGroupName);

            return listResponse.FirstOrDefault(
                storageAccount => string.Equals(
                    storageAccount.Name.Split(';').Last(),
                    storageAccountName,
                    StringComparison.OrdinalIgnoreCase));
        }

        public SchedulePolicyBase GetDefaultSchedulePolicyObject()
        {
            CmdletModel.ScheduleRunType scheduleRunFrequency = (CmdletModel.ScheduleRunType)ProviderData[PolicyParams.ScheduleRunFrequency];

            CmdletModel.SimpleSchedulePolicy defaultSchedule = new CmdletModel.SimpleSchedulePolicy();
            defaultSchedule.ScheduleRunFrequency = scheduleRunFrequency;

            if (scheduleRunFrequency == CmdletModel.ScheduleRunType.Daily)
            {
                DateTime scheduleTime = AzureWorkloadProviderHelper.GenerateRandomScheduleTime();
                defaultSchedule.ScheduleRunTimes = new List<DateTime>();
                defaultSchedule.ScheduleRunTimes.Add(scheduleTime);
            }
            else if (scheduleRunFrequency == CmdletModel.ScheduleRunType.Weekly)
            {
                DateTime scheduleTime = AzureWorkloadProviderHelper.GenerateRandomScheduleTime();
                defaultSchedule.ScheduleRunTimes = new List<DateTime>();
                defaultSchedule.ScheduleRunTimes.Add(scheduleTime);
                defaultSchedule.ScheduleRunDays = new List<System.DayOfWeek>();
                defaultSchedule.ScheduleRunDays.Add(System.DayOfWeek.Sunday);
            }
            else if(scheduleRunFrequency == CmdletModel.ScheduleRunType.Hourly)
            {
                int hour = 08, minute = 00;
                DateTime scheduleTime = new DateTime(DateTime.Now.Year, DateTime.Now.Month,
                    DateTime.Now.Day, hour, minute, 00, 00, DateTimeKind.Utc);
                defaultSchedule.ScheduleWindowStartTime = scheduleTime;
                defaultSchedule.ScheduleInterval = 4;
                defaultSchedule.ScheduleWindowDuration = 12;
                defaultSchedule.ScheduleRunTimeZone = DateTimeKind.Utc.ToString().ToUpper(); 
            }

            return defaultSchedule;
        }

        public RetentionPolicyBase GetDefaultRetentionPolicyObject()
        {
            CmdletModel.ScheduleRunType scheduleRunFrequency = (CmdletModel.ScheduleRunType)ProviderData[PolicyParams.ScheduleRunFrequency];

            string backupManagementType = Management.RecoveryServices.Backup.Models.BackupManagementType.AzureStorage;
            CmdletModel.LongTermRetentionPolicy defaultRetention = new CmdletModel.LongTermRetentionPolicy();
            DateTime retentionTime = AzureWorkloadProviderHelper.GenerateRandomScheduleTime();

            //Backup Tier
            CmdletModel.BackupTierType backupTier = (CmdletModel.BackupTierType)ProviderData[PolicyParams.BackupTier];

            

            //Daily Retention policy
            if (scheduleRunFrequency != CmdletModel.ScheduleRunType.Weekly)
            {
                defaultRetention.IsDailyScheduleEnabled = true;
                defaultRetention.DailySchedule = new CmdletModel.DailyRetentionSchedule();
                defaultRetention.DailySchedule.DurationCountInDays = (scheduleRunFrequency == CmdletModel.ScheduleRunType.Hourly) ? defaultDailyRetentionCountForHourly : defaultFileRetentionCount;
                defaultRetention.DailySchedule.BackupManagementType = backupManagementType;

                if (scheduleRunFrequency != CmdletModel.ScheduleRunType.Hourly)
                {
                    defaultRetention.DailySchedule.RetentionTimes = new List<DateTime>();
                    defaultRetention.DailySchedule.RetentionTimes.Add(retentionTime);
                }
            }
            else
            {
                defaultRetention.IsDailyScheduleEnabled = false;
            }

            // Weekly Retention Policy
            defaultRetention.IsWeeklyScheduleEnabled = (scheduleRunFrequency == CmdletModel.ScheduleRunType.Weekly);
            defaultRetention.WeeklySchedule = new CmdletModel.WeeklyRetentionSchedule();
            defaultRetention.WeeklySchedule.DaysOfTheWeek = new List<System.DayOfWeek>();
            defaultRetention.WeeklySchedule.DaysOfTheWeek.Add(System.DayOfWeek.Sunday);
            defaultRetention.WeeklySchedule.DurationCountInWeeks = defaultWeeklyRetentionCount;
            defaultRetention.WeeklySchedule.BackupManagementType = backupManagementType;

            if (scheduleRunFrequency != CmdletModel.ScheduleRunType.Hourly)
            {
                defaultRetention.WeeklySchedule.RetentionTimes = new List<DateTime>();
                defaultRetention.WeeklySchedule.RetentionTimes.Add(retentionTime);
            }            

            //Monthly retention policy
            defaultRetention.IsMonthlyScheduleEnabled = false;
            defaultRetention.MonthlySchedule = new CmdletModel.MonthlyRetentionSchedule();
            defaultRetention.MonthlySchedule.DurationCountInMonths = defaultMonthlyRetentionCount;            
            defaultRetention.MonthlySchedule.RetentionScheduleFormatType =
                CmdletModel.RetentionScheduleFormat.Weekly;
            defaultRetention.MonthlySchedule.BackupManagementType = backupManagementType;            

            if (scheduleRunFrequency != CmdletModel.ScheduleRunType.Hourly)
            {
                defaultRetention.MonthlySchedule.RetentionTimes = new List<DateTime>();
                defaultRetention.MonthlySchedule.RetentionTimes.Add(retentionTime);
            }

            //Initialize day based schedule
            defaultRetention.MonthlySchedule.RetentionScheduleDaily = AzureWorkloadProviderHelper.GetDailyRetentionFormat();

            //Initialize Week based schedule
            defaultRetention.MonthlySchedule.RetentionScheduleWeekly = AzureWorkloadProviderHelper.GetWeeklyRetentionFormat();

            //Yearly retention policy
            defaultRetention.IsYearlyScheduleEnabled = false;
            defaultRetention.YearlySchedule = new CmdletModel.YearlyRetentionSchedule();
            defaultRetention.YearlySchedule.DurationCountInYears = defaultYearlyRetentionCount;
            defaultRetention.YearlySchedule.RetentionScheduleFormatType =
                CmdletModel.RetentionScheduleFormat.Weekly; 
            defaultRetention.YearlySchedule.MonthsOfYear = new List<Month>();
            defaultRetention.YearlySchedule.MonthsOfYear.Add(Month.January);
            defaultRetention.YearlySchedule.RetentionScheduleDaily = AzureWorkloadProviderHelper.GetDailyRetentionFormat();
            defaultRetention.YearlySchedule.RetentionScheduleWeekly = AzureWorkloadProviderHelper.GetWeeklyRetentionFormat();
            defaultRetention.YearlySchedule.BackupManagementType = backupManagementType;

            if (scheduleRunFrequency != CmdletModel.ScheduleRunType.Hourly)
            {
                defaultRetention.YearlySchedule.RetentionTimes = new List<DateTime>();
                defaultRetention.YearlySchedule.RetentionTimes.Add(retentionTime);
            }

            defaultRetention.BackupManagementType = backupManagementType;

            if (backupTier == CmdletModel.BackupTierType.VaultStandard)
            {
                CmdletModel.VaultRetentionPolicy vaultRetention = new CmdletModel.VaultRetentionPolicy();
                CopyProperties(source: defaultRetention, target: vaultRetention);
                vaultRetention.SnapshotRetentionInDays = (scheduleRunFrequency == CmdletModel.ScheduleRunType.Weekly)
                    ? Math.Max(defaultSnapshotRetentionInDays, 7)
                    : defaultSnapshotRetentionInDays;
                return vaultRetention;
            }

            return defaultRetention;
        }

        public List<ItemBase> ListProtectedItems()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string resourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            ContainerBase container =
                (ContainerBase)ProviderData[ItemParams.Container];
            string itemName = (string)ProviderData[ItemParams.ItemName];
            ItemProtectionStatus protectionStatus =
                (ItemProtectionStatus)ProviderData[ItemParams.ProtectionStatus];
            ItemProtectionState status =
                (ItemProtectionState)ProviderData[ItemParams.ProtectionState];
            CmdletModel.WorkloadType workloadType =
                (CmdletModel.WorkloadType)ProviderData[ItemParams.WorkloadType];
            ItemDeleteState deleteState =
                (ItemDeleteState)ProviderData[ItemParams.DeleteState];
            PolicyBase policy = (PolicyBase)ProviderData[PolicyParams.ProtectionPolicy];
            string friendlyName = (string)ProviderData[ItemParams.FriendlyName];
            bool useSecondaryRegion = (bool)ProviderData[CRRParams.UseSecondaryRegion];

            if( itemName != null && isFriendlyName(itemName) )
            {
                Logger.Instance.WriteWarning(Resources.FriendlyNamePassedWarning);
            }

            List<ItemBase> itemModels = null;

            if (useSecondaryRegion)
            {
                // 1. Filter by container from secondary region
                List<CrrModel.ProtectedItemResource> protectedItemsCrr = AzureWorkloadProviderHelper.ListProtectedItemsByContainerCrr(
                    vaultName,
                    resourceGroupName,
                    container,
                    policy,
                    ServiceClientModel.BackupManagementType.AzureStorage,
                    DataSourceType.AzureFileShare);

                // 2. Filter by item name from secondary region
                itemModels = AzureWorkloadProviderHelper.ListProtectedItemsByItemNameCrr(
                    protectedItemsCrr,
                    itemName,
                    vaultName,
                    resourceGroupName,
                    (itemModel, protectedItemGetResponse) =>
                    {
                        AzureFileShareItemExtendedInfo extendedInfo = new AzureFileShareItemExtendedInfo();
                        var serviceClientExtendedInfo = ((AzureFileshareProtectedItem)protectedItemGetResponse.Properties).ExtendedInfo;
                        if (serviceClientExtendedInfo.OldestRecoveryPoint.HasValue)
                        {
                            extendedInfo.OldestRecoveryPoint = serviceClientExtendedInfo.OldestRecoveryPoint;
                        }
                        extendedInfo.PolicyState = serviceClientExtendedInfo.PolicyState.ToString();
                        extendedInfo.RecoveryPointCount =
                            (int)(serviceClientExtendedInfo.RecoveryPointCount.HasValue ?
                                serviceClientExtendedInfo.RecoveryPointCount : 0);
                        ((AzureFileShareItem)itemModel).ExtendedInfo = extendedInfo;
                    }, friendlyName);
            }
            else
            {
                // 1. Filter by container
                List<ProtectedItemResource> protectedItems = AzureWorkloadProviderHelper.ListProtectedItemsByContainer(
                    vaultName,
                    resourceGroupName,
                    container,
                    policy,
                    ServiceClientModel.BackupManagementType.AzureStorage,
                    DataSourceType.AzureFileShare);

                // 2. Filter by item name
                itemModels = AzureWorkloadProviderHelper.ListProtectedItemsByItemName(
                    protectedItems,
                    itemName,
                    vaultName,
                    resourceGroupName,
                    (itemModel, protectedItemGetResponse) =>
                    {
                        AzureFileShareItemExtendedInfo extendedInfo = new AzureFileShareItemExtendedInfo();
                        var serviceClientExtendedInfo = ((AzureFileshareProtectedItem)protectedItemGetResponse.Properties).ExtendedInfo;
                        if (serviceClientExtendedInfo.OldestRecoveryPoint.HasValue)
                        {
                            extendedInfo.OldestRecoveryPoint = serviceClientExtendedInfo.OldestRecoveryPoint;
                        }
                        extendedInfo.PolicyState = serviceClientExtendedInfo.PolicyState.ToString();
                        extendedInfo.RecoveryPointCount =
                            (int)(serviceClientExtendedInfo.RecoveryPointCount.HasValue ?
                                serviceClientExtendedInfo.RecoveryPointCount : 0);
                        ((AzureFileShareItem)itemModel).ExtendedInfo = extendedInfo;
                    }, friendlyName);
            }

            // 3. Filter by item's Protection Status
            if (protectionStatus != 0)
            {
                itemModels = itemModels.Where(itemModel =>
                {
                    return ((AzureFileShareItem)itemModel).ProtectionStatus == protectionStatus;
                }).ToList();
            }

            // 4. Filter by item's Protection State
            if (status != 0)
            {
                itemModels = itemModels.Where(itemModel =>
                {
                    return ((AzureFileShareItem)itemModel).ProtectionState == status;
                }).ToList();
            }

            // 5. Filter by workload type
            if (workloadType != 0)
            {
                itemModels = itemModels.Where(itemModel =>
                {
                    return itemModel.WorkloadType == workloadType;
                }).ToList();
            }

            // 6. Filter by Delete State
            if (deleteState != 0)
            {
                itemModels = itemModels.Where(itemModel =>
                {
                    return ((AzureFileShareItem)itemModel).DeleteState == deleteState;
                }).ToList();
            }

            return itemModels;
        }

        public void RegisterContainer()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string vaultResourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            string storageAccountName = ProviderData.ContainsKey(ContainerParams.Name) ?
                (string)ProviderData[ContainerParams.Name] : null;

            string accessType = ProviderData.ContainsKey(ItemParams.AccessType) ? (string)ProviderData[ItemParams.AccessType] : null;
            bool isSystemAssignedIdentity = ProviderData.ContainsKey(ItemParams.IsSystemAssignedIdentity) && (bool)ProviderData[ItemParams.IsSystemAssignedIdentity];
            string userAssignedIdentityArmUrl = ProviderData.ContainsKey(ItemParams.UserAssignedIdentityArmUrl) ? (string)ProviderData[ItemParams.UserAssignedIdentityArmUrl] : null;
            bool forceReregister = ProviderData.ContainsKey(ItemParams.ForceReregister) && (bool)ProviderData[ItemParams.ForceReregister];
            Func<bool> confirmReregister = ProviderData.ContainsKey(ItemParams.ConfirmReregister) ?
                (Func<bool>)ProviderData[ItemParams.ConfirmReregister] : null;

            IdentityInfo requestedIdentityInfo = BuildAfsIdentityInfo(accessType, isSystemAssignedIdentity, userAssignedIdentityArmUrl);

            // Already registered? Compare + (re)register with the requested access type / identity.
            ContainerBase registeredStorageAccount = GetRegisteredStorageAccount(
                storageAccountName,
                vaultName,
                vaultResourceGroupName);
            if (registeredStorageAccount != null)
            {
                if (!string.IsNullOrEmpty(accessType))
                {
                    ReregisterStorageAccount(
                        registeredStorageAccount, storageAccountName, accessType, requestedIdentityInfo,
                        forceReregister, confirmReregister, vaultName, vaultResourceGroupName);
                }
                Logger.Instance.WriteDebug("Storage account already registered; ensured requested access type / identity.");
                return;
            }

            // Not registered yet: discover + register (with access type / identity if provided).
            bool isRegistered = false, isBreak = false, isRefreshed = false;
            while (!isRegistered && !isBreak)
            {
                ProtectableContainerResource unregisteredStorageAccount =
                    GetUnregisteredStorageAccount(
                        storageAccountName,
                        vaultName,
                        vaultResourceGroupName);

                if (unregisteredStorageAccount == null && !isRefreshed)
                {
                    ODataQuery<BMSRefreshContainersQueryObject> queryParam = new ODataQuery<BMSRefreshContainersQueryObject>(
                        q => q.BackupManagementType == ServiceClientModel.BackupManagementType.AzureStorage);
                    AzureWorkloadProviderHelper.RefreshContainer(vaultName, vaultResourceGroupName, queryParam);
                    isRefreshed = true;
                }
                else
                {
                    isBreak = true;
                }

                if (unregisteredStorageAccount != null)
                {
                    ProtectionContainerResource protectionContainerResource =
                        new ProtectionContainerResource(unregisteredStorageAccount.Id, unregisteredStorageAccount.Name);
                    AzureStorageContainer azureStorageContainer = new AzureStorageContainer(
                        friendlyName: storageAccountName,
                        backupManagementType: ServiceClientModel.BackupManagementType.AzureStorage,
                        sourceResourceId: unregisteredStorageAccount.Properties.ContainerId,
                        resourceGroup: vaultResourceGroupName);
                    if (!string.IsNullOrEmpty(accessType))
                    {
                        azureStorageContainer.AccessType = accessType;
                        azureStorageContainer.IdentityInfo = requestedIdentityInfo;
                    }
                    protectionContainerResource.Properties = azureStorageContainer;
                    AzureWorkloadProviderHelper.RegisterContainer(unregisteredStorageAccount.Name,
                        protectionContainerResource, vaultName, vaultResourceGroupName);
                    isRegistered = true;
                    Logger.Instance.WriteDebug("Registered a new storage account");
                }
            }

            if (!isRegistered)
            {
                throw new ArgumentException(string.Format(Resources.AFSDiscoveryFailure, storageAccountName, vaultResourceGroupName));
            }
        }
        public void UndeleteContainer()
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string vaultResourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            string containerName = (string)ProviderData[ContainerParams.Name];
            string backupManagementType = (string)ProviderData[ContainerParams.BackupManagementType];
            string workloadType = (string)ProviderData[ContainerParams.ContainerType];

            AzureFileShareContainer container = (AzureFileShareContainer)ProviderData[ContainerParams.Container];

            string containerUri = HelperUtils.GetContainerUri(
                HelperUtils.ParseUri(container.Id),
                container.Id);

            ProtectionContainerResource protectionContainerResource = null;
            protectionContainerResource = new ProtectionContainerResource(container.Id, containerUri);

            AzureStorageContainer storageContainer = new AzureStorageContainer(
                backupManagementType: backupManagementType,
                sourceResourceId: container.SourceResourceId,
                operationType: "Rehydrate");

            protectionContainerResource.Properties = storageContainer;

            AzureWorkloadProviderHelper.UndeleteContainer(containerUri,
            protectionContainerResource,
            vaultName,
            vaultResourceGroupName);
        }

        public static void CopyProperties<TSource, TTarget>(TSource source, TTarget target)
        {
            var sourceProperties = typeof(TSource).GetProperties();
            var targetProperties = typeof(TTarget).GetProperties();

            foreach (var sourceProperty in sourceProperties)
            {
                var targetProperty = targetProperties.FirstOrDefault(p => p.Name == sourceProperty.Name && p.PropertyType == sourceProperty.PropertyType);
                if (targetProperty != null && targetProperty.CanWrite)
                {
                    targetProperty.SetValue(target, sourceProperty.GetValue(source));
                }
            }
        }

        private RestAzureNS.AzureOperationResponse<ProtectedItemResource> EnableOrModifyProtection(bool disableWithRetentionData = false)
        {
            string vaultName = (string)ProviderData[VaultParams.VaultName];
            string vaultResourceGroupName = (string)ProviderData[VaultParams.ResourceGroupName];
            string azureFileShareName = ProviderData.ContainsKey(ItemParams.ItemName) ?
                (string)ProviderData[ItemParams.ItemName] : null;
            string storageAccountName = ProviderData.ContainsKey(ItemParams.StorageAccountName) ?
                (string)ProviderData[ItemParams.StorageAccountName] : null;
            string parameterSetName = ProviderData.ContainsKey(ItemParams.ParameterSetName) ?
                (string)ProviderData[ItemParams.ParameterSetName] : null;

            PolicyBase policy = ProviderData.ContainsKey(ItemParams.Policy) ?
                (PolicyBase)ProviderData[ItemParams.Policy] : null;

            ItemBase itemBase = ProviderData.ContainsKey(ItemParams.Item) ? (ItemBase)ProviderData[ItemParams.Item] : null;

            AzureFileShareItem item = (AzureFileShareItem)ProviderData[ItemParams.Item];

            string auxiliaryAccessToken = ProviderData.ContainsKey(ResourceGuardParams.Token) ? (string)ProviderData[ResourceGuardParams.Token] : null;
            bool isMUAOperation = ProviderData.ContainsKey(ResourceGuardParams.IsMUAOperation) ? (bool)ProviderData[ResourceGuardParams.IsMUAOperation] : false;

            // Azure Files identity-based access (MSI) inputs.
            string accessType = ProviderData.ContainsKey(ItemParams.AccessType) ? (string)ProviderData[ItemParams.AccessType] : null;
            bool isSystemAssignedIdentity = ProviderData.ContainsKey(ItemParams.IsSystemAssignedIdentity) && (bool)ProviderData[ItemParams.IsSystemAssignedIdentity];
            string userAssignedIdentityArmUrl = ProviderData.ContainsKey(ItemParams.UserAssignedIdentityArmUrl) ? (string)ProviderData[ItemParams.UserAssignedIdentityArmUrl] : null;
            bool forceReregister = ProviderData.ContainsKey(ItemParams.ForceReregister) && (bool)ProviderData[ItemParams.ForceReregister];
            Func<bool> confirmReregister = ProviderData.ContainsKey(ItemParams.ConfirmReregister) ?
                (Func<bool>)ProviderData[ItemParams.ConfirmReregister] : null;

            IdentityInfo requestedIdentityInfo = BuildAfsIdentityInfo(accessType, isSystemAssignedIdentity, userAssignedIdentityArmUrl);

            ProtectionPolicyResource oldPolicy = null;
            ProtectionPolicyResource newPolicy = null;
            
            if (parameterSetName != null && parameterSetName.Contains("Modify") && policy != null && policy.Id != null && item.PolicyId != null)
            {
                Dictionary<UriEnums, string> keyValueDict = HelperUtils.ParseUri(item.PolicyId);
                string oldPolicyName = HelperUtils.GetPolicyNameFromPolicyId(keyValueDict, item.PolicyId);

                keyValueDict = HelperUtils.ParseUri(policy.Id);
                string newPolicyName = HelperUtils.GetPolicyNameFromPolicyId(keyValueDict, policy.Id);

                // fetch old and new Policy 
                oldPolicy = ServiceClientAdapter.GetProtectionPolicy(
                    oldPolicyName,
                    vaultName: vaultName,
                    resourceGroupName: vaultResourceGroupName);

                newPolicy = ServiceClientAdapter.GetProtectionPolicy(
                    newPolicyName,
                    vaultName: vaultName,
                    resourceGroupName: vaultResourceGroupName);
            }

            string containerUri = "";
            string protectedItemUri = "";
            string sourceResourceId = null;
            AzureFileshareProtectedItem properties = new AzureFileshareProtectedItem();

            if (itemBase == null)
            {
                //Enable protection
                ValidateAzureFilesWorkloadType(policy.WorkloadType);

                ValidateFileShareEnableProtectionRequest(
                    azureFileShareName,
                    storageAccountName);

                WorkloadProtectableItemResource protectableObjectResource =
                    GetAzureFileShareProtectableObject(
                        azureFileShareName,
                        storageAccountName,
                        accessType,
                        requestedIdentityInfo,
                        forceReregister,
                        confirmReregister,
                        vaultName: vaultName,
                        vaultResourceGroupName: vaultResourceGroupName);

                Dictionary<UriEnums, string> keyValueDict =
                    HelperUtils.ParseUri(protectableObjectResource.Id);
                containerUri = HelperUtils.GetContainerUri(
                    keyValueDict, protectableObjectResource.Id);
                protectedItemUri = HelperUtils.GetProtectableItemUri(
                    keyValueDict, protectableObjectResource.Id);

                AzureFileShareProtectableItem azureFileShareProtectableItem =
                    (AzureFileShareProtectableItem)protectableObjectResource.Properties;
                if (azureFileShareProtectableItem != null)
                {
                    sourceResourceId = azureFileShareProtectableItem.ParentContainerFabricId;
                }
                // construct Service Client protectedItem request
                properties.PolicyId = policy.Id;
                properties.SourceResourceId = sourceResourceId;
            }
            else if (itemBase != null && !disableWithRetentionData)
            {
                //modify policy with new policy
                ValidateAzureFilesWorkloadType(item.WorkloadType, policy.WorkloadType);
                ValidateAzureFilesModifyProtectionRequest(itemBase, policy);

                Dictionary<UriEnums, string> keyValueDict = HelperUtils.ParseUri(item.Id);
                containerUri = HelperUtils.GetContainerUri(keyValueDict, item.Id);
                protectedItemUri = HelperUtils.GetProtectedItemUri(keyValueDict, item.Id);
                sourceResourceId = item.SourceResourceId;
                // construct Service Client protectedItem request
                properties.PolicyId = policy.Id;
                properties.SourceResourceId = sourceResourceId;
            }
            else if (disableWithRetentionData)
            {
                //Disable protection while retaining backup data
                ValidateAzureFileShareDisableProtectionRequest(itemBase);

                Dictionary<UriEnums, string> keyValueDict = HelperUtils.ParseUri(item.Id);
                containerUri = HelperUtils.GetContainerUri(keyValueDict, item.Id);
                protectedItemUri = HelperUtils.GetProtectedItemUri(keyValueDict, item.Id);
                properties.PolicyId = string.Empty;
                properties.ProtectionState = ProtectionState.ProtectionStopped;
                properties.SourceResourceId = item.SourceResourceId;
            }

            ProtectedItemResource serviceClientRequest = new ProtectedItemResource()
            {
                Properties = properties
            };

            // check for MUA
            bool isMUAProtected = false;
            if (parameterSetName != null && parameterSetName.Contains("Modify") && oldPolicy != null && newPolicy != null)
            {
                isMUAProtected = AzureWorkloadProviderHelper.checkMUAForModifyPolicy(oldPolicy, newPolicy, isMUAOperation);
            }
            if (disableWithRetentionData)
            {
                isMUAProtected = true;
            }

            return ServiceClientAdapter.CreateOrUpdateProtectedItem(
                containerUri,
                protectedItemUri,
                serviceClientRequest,
                vaultName: vaultName,
                resourceGroupName: vaultResourceGroupName,
                auxiliaryAccessToken,
                isMUAProtected,
                disableWithRetentionData);
        }

        private void ValidateAzureStorageBackupManagementType(
            CmdletModel.BackupManagementType backupManagementType)
        {
            if (backupManagementType != CmdletModel.BackupManagementType.AzureStorage)
            {
                throw new ArgumentException(string.Format(Resources.UnExpectedBackupManagementTypeException,
                                            CmdletModel.BackupManagementType.AzureStorage.ToString(),
                                            backupManagementType.ToString()));
            }
        }

        private void ValidateAzureFileProtectionPolicy(PolicyBase policy)
        {
            if (policy == null || policy.GetType() != typeof(AzureFileSharePolicy))
            {
                throw new ArgumentException(string.Format(Resources.InvalidProtectionPolicyException,
                                            typeof(AzureFileSharePolicy).ToString()));
            }

            ValidateAzureFilesWorkloadType(policy.WorkloadType);

            // call validation
            policy.Validate();
        }

        private void ValidateAzureFileShareDisableProtectionRequest(ItemBase itemBase)
        {

            if (itemBase == null || itemBase.GetType() != typeof(AzureFileShareItem))
            {
                throw new ArgumentException(string.Format(Resources.InvalidProtectionPolicyException,
                                            typeof(AzureFileShareItem).ToString()));
            }

            ValidateAzureFilesWorkloadType(itemBase.WorkloadType);
            ValidateAzureFilesContainerType(itemBase.ContainerType);
        }

        private void ValidateAzureFilesContainerType(CmdletModel.ContainerType type)
        {
            if (type != CmdletModel.ContainerType.AzureStorage)
            {
                throw new ArgumentException(string.Format(Resources.UnExpectedContainerTypeException,
                                            CmdletModel.ContainerType.AzureStorage.ToString(),
                                            type.ToString()));
            }
        }

        private void ValidateAzureFilesWorkloadType(CmdletModel.WorkloadType type)
        {
            if (type != CmdletModel.WorkloadType.AzureFiles)
            {
                throw new ArgumentException(string.Format(Resources.UnExpectedWorkLoadTypeException,
                                            CmdletModel.WorkloadType.AzureFiles.ToString(),
                                            type.ToString()));
            }
        }

        private void ValidateAzureFilesWorkloadType(CmdletModel.WorkloadType itemWorkloadType,
            CmdletModel.WorkloadType policyWorkloadType)
        {
            ValidateAzureFilesWorkloadType(itemWorkloadType);
            ValidateAzureFilesWorkloadType(policyWorkloadType);
            if (itemWorkloadType != policyWorkloadType)
            {
                throw new ArgumentException(string.Format(Resources.UnExpectedWorkLoadTypeException,
                                            CmdletModel.WorkloadType.AzureFiles.ToString(),
                                            itemWorkloadType.ToString()));
            }
        }

        private void ValidateFileShareEnableProtectionRequest(string fileShareName, string storageAccountName)
        {
            if (string.IsNullOrEmpty(fileShareName))
            {
                throw new ArgumentException(string.Format(Resources.InvalidFileShareName));
            }
            if (string.IsNullOrEmpty(storageAccountName))
            {
                throw new ArgumentException(
                    string.Format(Resources.StorageAccountNameShouldNotBeEmpty)
                    );
            }
        }

        private void ValidateAzureFilesModifyProtectionRequest(ItemBase itemBase,
            PolicyBase policy)
        {
            if (itemBase == null || itemBase.GetType() != typeof(AzureFileShareItem))
            {
                throw new ArgumentException(string.Format(Resources.InvalidProtectionPolicyException,
                                            typeof(AzureFileShareItem).ToString()));
            }
        }

        private void ValidateFileRestoreRequest(string sourceFilePath, string sourceFileType,
            string[] multipleSourceFilePaths)
        {
            if (sourceFilePath == null && multipleSourceFilePaths == null && sourceFileType != null)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileSourceFilePathMissingException));
            }
            else if (sourceFilePath != null && sourceFileType == null)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileSourceFileTypeMissingException));
            }
            else if(sourceFilePath != null && multipleSourceFilePaths != null)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileSourceFilePathRedundantException));
            }
        }

        private void ValidateLocationRestoreRequest(string targetFileShareName, string targetStorageAccountName, string targetFolder)
        {
            if (targetFileShareName == null && targetStorageAccountName != null)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileTargetFSNameMissingException));
            }
            else if (targetFileShareName != null && targetStorageAccountName == null)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileTargetSANameMissingException));
            }
            else if(targetFolder != null && targetFileShareName == null && targetStorageAccountName == null)
            {
                throw new ArgumentException(string.Format(Resources.AzureFileTargetSANameMissingException));
            }
        }

        public List<PointInTimeBase> GetLogChains()
        {
            throw new NotImplementedException();
        }

        private bool isFriendlyName(string name)
        {
            if (name.Contains(";"))
                return false;
            return true;
        }
    }
}