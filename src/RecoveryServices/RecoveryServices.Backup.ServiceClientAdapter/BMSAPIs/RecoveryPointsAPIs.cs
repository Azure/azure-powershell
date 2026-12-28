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
using System.Linq;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Helpers;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Properties;
using Microsoft.Azure.Management.RecoveryServices.Backup.Models;
using CrrModel = Microsoft.Azure.Management.RecoveryServices.Backup.CrossRegionRestore.Models;
using Microsoft.Rest.Azure.OData;
using RestAzureNS = Microsoft.Rest.Azure;
using Newtonsoft.Json;

namespace Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.ServiceClientAdapterNS
{
    public partial class ServiceClientAdapter
    {
        /// <summary>
        /// Gets detail about the recovery point identified by the input parameters
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="recoveryPointId">ID of the recovery point</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>Recovery point response returned by the service</returns>
        public RecoveryPointResource GetRecoveryPointDetails(
            string containerName,
            string protectedItemName,
            string recoveryPointId,
            string vaultName = null,
            string resourceGroupName = null)
        {
            var response = BmsAdapter.Client.RecoveryPoints.GetWithHttpMessagesAsync(
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                vaultName ?? BmsAdapter.GetResourceName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                recoveryPointId,
                cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            return response;
        }

        /// <summary>
        /// Lists recovery points according to the input parameters
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="queryFilter">Query filter</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>List of recovery points</returns>
        public List<RecoveryPointResource> GetRecoveryPoints(
            string containerName,
            string protectedItemName,
            ODataQuery<BmsrpQueryObject> queryFilter,
            string vaultName = null,
            string resourceGroupName = null)
        {
            Func<RestAzureNS.IPage<RecoveryPointResource>> listAsync =
                () => BmsAdapter.Client.RecoveryPoints.ListWithHttpMessagesAsync(
                    resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                    vaultName ?? BmsAdapter.GetResourceName(),
                    AzureFabricName,
                    containerName,
                    protectedItemName,
                    queryFilter?.Filter,
                    cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            Func<string, RestAzureNS.IPage<RecoveryPointResource>> listNextAsync =
                nextLink => BmsAdapter.Client.RecoveryPoints.ListNextWithHttpMessagesAsync(
                    nextLink,
                    cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            var response = HelperUtils.GetPagedList(listAsync, listNextAsync);
            return response;
        }

        /// <summary>
        /// Lists recovery points from Secondary region for CRR
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="queryFilter">Query filter</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>List of recovery points</returns>
        public List<CrrModel.RecoveryPointResource> GetRecoveryPointsFromSecondaryRegion(
            string containerName,
            string protectedItemName,
            ODataQuery<CrrModel.BmsrpQueryObject> queryFilter,
            string vaultName = null,
            string resourceGroupName = null)
        {
            Func<RestAzureNS.IPage<CrrModel.RecoveryPointResource>> listAsync =
                () => CrrAdapter.Client.RecoveryPointsCrr.ListWithHttpMessagesAsync(
                    vaultName ?? BmsAdapter.GetResourceName(),
                    resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                    AzureFabricName,
                    containerName,
                    protectedItemName,
                    queryFilter,
                    cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            Func<string, RestAzureNS.IPage<CrrModel.RecoveryPointResource>> listNextAsync =
                nextLink => CrrAdapter.Client.RecoveryPointsCrr.ListNextWithHttpMessagesAsync(
                    nextLink,
                    cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            var response = HelperUtils.GetPagedListCrr(listAsync, listNextAsync);
            return response;
        }

        /// <summary>
        /// Gets detail about the recovery point from Secondary region for CRR
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="recoveryPointId">ID of the recovery point</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>Recovery point response returned by the service</returns>
        public CrrModel.RecoveryPointResource GetRecoveryPointDetailsFromSecondaryRegion(
            string containerName,
            string protectedItemName,
            string recoveryPointId,
            string vaultName = null,
            string resourceGroupName = null)
        {
            var response = CrrAdapter.Client.RecoveryPointsCrr.GetWithHttpMessagesAsync(
                vaultName ?? BmsAdapter.GetResourceName(),
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                recoveryPointId,
                cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            return response;
        }

        /// <summary>
        /// Lists recovery points recommended for Archive move
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="moveRequest">List Recovery points Recommended for Move Request</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>List of recovery points</returns>
        public List<RecoveryPointResource> GetMoveRecommendedRecoveryPoints(
            string containerName,
            string protectedItemName,
            ListRecoveryPointsRecommendedForMoveRequest moveRequest,
            string vaultName = null,
            string resourceGroupName = null)
        {
            Func<RestAzureNS.IPage<RecoveryPointResource>> listAsync =
                () => BmsAdapter.Client.RecoveryPointsRecommendedForMove.ListWithHttpMessagesAsync(
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                vaultName ?? BmsAdapter.GetResourceName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                moveRequest.ObjectType,
                moveRequest.ExcludedRPList
                ).Result.Body;

            Func<string, RestAzureNS.IPage<RecoveryPointResource>> listNextAsync =
                nextLink => BmsAdapter.Client.RecoveryPointsRecommendedForMove.ListNextWithHttpMessagesAsync(
                    nextLink,
                    cancellationToken: BmsAdapter.CmdletCancellationToken).Result.Body;

            var response = HelperUtils.GetPagedList(listAsync, listNextAsync);
            return response;
        }

        /// <summary>
        /// Lists recovery points recommended for Archive move
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="moveRPAcrossTiersRequest">Move Resource Across Tiers Request</param>
        /// <param name="recoveryPointId"></param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>List of recovery points</returns>
        public RestAzureNS.AzureOperationResponse MoveRecoveryPoint(
            string containerName,
            string protectedItemName,
            MoveRPAcrossTiersRequest moveRPAcrossTiersRequest,
            string recoveryPointId,
            string vaultName = null,
            string resourceGroupName = null)
        {
            var response = BmsAdapter.Client.BeginMoveRecoveryPointWithHttpMessagesAsync(
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                vaultName ?? BmsAdapter.GetResourceName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                recoveryPointId,
                moveRPAcrossTiersRequest
                ).Result;
            return ToAzureOperationResponse(response);
        }

        /// <summary>
        /// provision item level recovery connection identified by the input parameters
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="recoveryPointId">ID of the recovery point</param>
        /// <param name="registrationRequest">registration request for ILR</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <param name="auxiliaryAccessToken">Access token for a Resource Guard in another tenant.</param>
        /// <returns>Azure operation response returned by the service</returns>
        public RestAzureNS.AzureOperationResponse ProvisioninItemLevelRecoveryAccess(
            string containerName,
            string protectedItemName,
            string recoveryPointId,
            ILRRequest registrationRequest,
            string vaultName = null,
            string resourceGroupName = null,
            string auxiliaryAccessToken = null)
        {
            ILRRequestResource provisionRequest = new ILRRequestResource();
            provisionRequest.Properties = registrationRequest;

            var mapping = ListResourceGuardMapping(vaultName, resourceGroupName)?.FirstOrDefault();
            string operationRequest = mapping?.Properties?.ResourceGuardOperationDetails
                ?.FirstOrDefault(operation => operation.VaultCriticalOperation ==
                    "Microsoft.RecoveryServices/vaults/backupFabrics/protectionContainers/" +
                    "protectedItems/recoveryPoints/provisionInstantItemRecovery/action")
                ?.DefaultResourceRequest;

            if (!string.IsNullOrEmpty(operationRequest))
            {
                if (registrationRequest is IaasVmilrRegistrationRequest vmRequest)
                {
                    vmRequest.ResourceGuardOperationRequests = new List<string> { operationRequest };
                }
                else if (registrationRequest is AzureFileShareProvisionILRRequest fileShareRequest)
                {
                    fileShareRequest.ResourceGuardOperationRequests = new List<string> { operationRequest };
                }
            }

            var customHeaders = new Dictionary<string, List<string>>();
            if (!string.IsNullOrEmpty(auxiliaryAccessToken))
            {
                if (string.IsNullOrEmpty(operationRequest))
                {
                    throw new ArgumentException(
                        string.Format(Resources.UnexpectedParameterToken, "ILR"), "SecureToken");
                }

                customHeaders.Add("x-ms-authorization-auxiliary", new List<string> { "Bearer " + auxiliaryAccessToken });
            }

            var response = BmsAdapter.Client.ItemLevelRecoveryConnections.ProvisionWithHttpMessagesAsync(
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                vaultName ?? BmsAdapter.GetResourceName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                recoveryPointId,
                provisionRequest,
                customHeaders: customHeaders,
                cancellationToken: BmsAdapter.CmdletCancellationToken).Result;

            return response;
        }

        /// <summary>
        /// Fetches the ILR mount scripts for a completed provisionInstantItemRecovery operation.
        /// Scripts are served by this dedicated action (not inlined in operationsStatus) post CHAP-redaction (MSRC 114273).
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="recoveryPointId">ID of the recovery point</param>
        /// <param name="provisionInstantItemRecoveryOperationId">Operation ID returned by the prior provisionInstantItemRecovery action</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>Instant item recovery target containing the mount client scripts</returns>
        public InstantItemRecoveryTarget GetInstantItemRecoveryOperationResult(
            string containerName,
            string protectedItemName,
            string recoveryPointId,
            string provisionInstantItemRecoveryOperationId,
            string vaultName = null,
            string resourceGroupName = null)
        {
            var response = BmsAdapter.Client.ItemLevelRecoveryConnections.ListInstantItemRecoveryOperationResultWithHttpMessagesAsync(
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                vaultName ?? BmsAdapter.GetResourceName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                recoveryPointId,
                provisionInstantItemRecoveryOperationId,
                cancellationToken: BmsAdapter.CmdletCancellationToken).Result;

            return response.Body;
        }

        /// <summary>
        /// Revoke access for item level recovery connection identified by the input parameters
        /// </summary>
        /// <param name="containerName">Name of the container which the item belongs to</param>
        /// <param name="protectedItemName">Name of the item</param>
        /// <param name="recoveryPointId">ID of the recovery point</param>
        /// <param name="vaultName"></param>
        /// <param name="resourceGroupName"></param>
        /// <returns>Azure operation response returned by the service</returns>
        public RestAzureNS.AzureOperationResponse RevokeItemLevelRecoveryAccess(
            string containerName,
            string protectedItemName,
            string recoveryPointId,
            string vaultName = null,
            string resourceGroupName = null)
        {
            var response = BmsAdapter.Client.ItemLevelRecoveryConnections.RevokeWithHttpMessagesAsync(
                resourceGroupName ?? BmsAdapter.GetResourceGroupName(),
                vaultName ?? BmsAdapter.GetResourceName(),
                AzureFabricName,
                containerName,
                protectedItemName,
                recoveryPointId,
                cancellationToken: BmsAdapter.CmdletCancellationToken).Result;

            return response;
        }
    }
}
