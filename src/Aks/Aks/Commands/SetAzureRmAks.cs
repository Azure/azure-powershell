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
using System.Management.Automation;
using Microsoft.Azure.Commands.Aks.Models;
using Microsoft.Azure.Commands.Aks.Properties;
using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Commands.ResourceManager.Common.ArgumentCompleters;
using Microsoft.Azure.Commands.ResourceManager.Common.Tags;
using Microsoft.Azure.Management.Authorization.Version2015_07_01;
using Microsoft.Azure.Management.Authorization.Version2015_07_01.Models;
using Microsoft.Azure.Management.ContainerService;
using Microsoft.Azure.Management.ContainerService.Models;
using Microsoft.Azure.Management.Internal.Resources;
using Microsoft.Azure.Management.Internal.Resources.Models;
using Microsoft.Azure.Management.Internal.Resources.Utilities.Models;
using Microsoft.Rest.Azure.OData;
using Microsoft.WindowsAzure.Commands.Common;
using Microsoft.WindowsAzure.Commands.Utilities.Common;

namespace Microsoft.Azure.Commands.Aks
{
    [Cmdlet("Set", ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "AksCluster", DefaultParameterSetName = DefaultParamSet, SupportsShouldProcess = true)]
    [OutputType(typeof(PSKubernetesCluster))]
    public class SetAzureRmAks : CreateOrUpdateKubeBase
    {
        private const string IdParameterSet = "IdParameterSet";
        private const string InputObjectParameterSet = "InputObjectParameterSet";

        [Parameter(Mandatory = true,
            ParameterSetName = InputObjectParameterSet,
            ValueFromPipeline = true,
            HelpMessage = "A PSKubernetesCluster object, normally passed through the pipeline.")]
        [ValidateNotNullOrEmpty]
        public PSKubernetesCluster InputObject { get; set; }

        [Parameter(Mandatory = false, HelpMessage = "NodePoolMode represents mode of an node pool.")]
        [PSArgumentCompleter("System", "User")]
        public string NodePoolMode { get; set; }

        [Parameter(Mandatory = false, HelpMessage = "Remove AcrPull on a registry in the cluster resource group by name, or specify the full registry resource ID.")]
        public string AcrNameToDetach { get; set; }


        [Parameter(Mandatory = false, HelpMessage = "Will only upgrade the node image of agent pools.")]
        public SwitchParameter NodeImageOnly { get; set; }

        [Parameter(Mandatory = false, HelpMessage = "Will only upgrade control plane to target version.")]
        public SwitchParameter ControlPlaneOnly { get; set; }

        /// <summary>
        /// Cluster name
        /// </summary>
        [Parameter(Mandatory = true,
            ParameterSetName = IdParameterSet,
            Position = 0,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "Id of a managed Kubernetes cluster")]
        [ValidateNotNullOrEmpty]
        [Alias("ResourceId")]
        public string Id { get; set; }

        [Parameter(Mandatory = false, HelpMessage = "The parameters to be applied to the cluster-autoscaler.")]
        public ManagedClusterPropertiesAutoScalerProfile AutoScalerProfile { get; set; }

        [Parameter(Mandatory = false, HelpMessage = "Whether to use use Uptime SLA.")]
        public SwitchParameter EnableUptimeSLA { get; set; }

        [Parameter(Mandatory = false, HelpMessage = "Whether to enable OIDC issuer feature.")]
        public SwitchParameter EnableOidcIssuer { get; set; }

        private ManagedCluster BuildNewCluster()
        {
            BeforeBuildNewCluster();

            var publicNetworkAccess = GetPublicNetworkAccess();

            var defaultAgentPoolProfile = new ManagedClusterAgentPoolProfile(
                name: NodeName ?? "default",
                count: NodeCount,
                vmSize: NodeVmSize,
                osDiskSizeGb: NodeOsDiskSize);

            if (this.IsParameterBound(c => c.NodeMinCount))
            {
                defaultAgentPoolProfile.MinCount = NodeMinCount;
            }
            if (this.IsParameterBound(c => c.NodeMaxCount))
            {
                defaultAgentPoolProfile.MaxCount = NodeMaxCount;
            }
            if (EnableNodeAutoScaling.IsPresent)
            {
                defaultAgentPoolProfile.EnableAutoScaling = EnableNodeAutoScaling.ToBool();
            }
            if (this.IsParameterBound(c => c.NodeWorkloadRuntime))
            {
                defaultAgentPoolProfile.WorkloadRuntime = NodeWorkloadRuntime;
            }

            var pubKey =
                new List<ContainerServiceSshPublicKey> { new ContainerServiceSshPublicKey(SshKeyValue) };

            var linuxProfile =
                new ContainerServiceLinuxProfile(LinuxProfileAdminUserName,
                    new ContainerServiceSshConfiguration(pubKey));

            var acsServicePrincipal = EnsureServicePrincipal(ServicePrincipalIdAndSecret?.UserName, ServicePrincipalIdAndSecret?.Password?.ConvertToString());

            var spProfile = new ManagedClusterServicePrincipalProfile(
                acsServicePrincipal.SpId,
                acsServicePrincipal.ClientSecret);
            WriteVerbose(string.Format(Resources.DeployingYourManagedKubeCluster, AcsSpFilePath));
            var managedCluster = new ManagedCluster(
                Location,
                name: Name,
                tags: TagsConversionHelper.CreateTagDictionary(Tag, true),
                dnsPrefix: DnsNamePrefix,
                kubernetesVersion: KubernetesVersion,
                supportPlan: SupportPlan,
                publicNetworkAccess: publicNetworkAccess,
                agentPoolProfiles: new List<ManagedClusterAgentPoolProfile> { defaultAgentPoolProfile },
                linuxProfile: linuxProfile,
                servicePrincipalProfile: spProfile);
            return managedCluster;
        }

        private ContainerServiceNetworkProfile SetNetworkProfile(ContainerServiceNetworkProfile networkProfile)
        {
            if (this.IsParameterBound(c => c.IPFamily))
            {
                networkProfile.IPFamilies = IPFamily;
            }
            if (this.IsParameterBound(c => c.NetworkDataplane))
            {
                networkProfile.NetworkDataplane = NetworkDataplane;
            }
            if (this.IsParameterBound(c => c.NetworkPluginMode))
            {
                networkProfile.NetworkPluginMode = NetworkPluginMode;
            }
            if (this.IsParameterBound(c => c.EnableStaticEgressGateway))
            {
                networkProfile.StaticEgressGatewayProfile = new ManagedClusterStaticEgressGatewayProfile(EnableStaticEgressGateway.ToBool());
            }
            networkProfile.LoadBalancerProfile = CreateOrUpdateLoadBalancerProfile(networkProfile.LoadBalancerProfile);
            networkProfile.NatGatewayProfile = CreateOrUpdateNATGatewayProfile(networkProfile.NatGatewayProfile);
            networkProfile.AdvancedNetworking = CreateOrUpdateAdvancedNetworking(networkProfile.AdvancedNetworking);

            return networkProfile;
        }

        public override void ExecuteCmdlet()
        {
            base.ExecuteCmdlet();

            ManagedCluster cluster = null;
            ResourceIdentifier resource = null;
            switch (ParameterSetName)
            {
                case IdParameterSet:
                {
                    resource = new ResourceIdentifier(Id);
                    ResourceGroupName = resource.ResourceGroupName;
                    Name = resource.ResourceName;
                    break;
                }
                case InputObjectParameterSet:
                {
                    WriteVerbose(Resources.UsingClusterFromPipeline);
                    cluster = AdapterHelper<PSKubernetesCluster, ManagedCluster>.Adapt(InputObject);
                    resource = new ResourceIdentifier(cluster.Id);
                    ResourceGroupName = resource.ResourceGroupName;
                    Name = resource.ResourceName;
                    break;
                }
            }

            var msg = $"{Name} in {ResourceGroupName}";

            if (ShouldProcess(msg, Resources.UpdateOrCreateAManagedKubernetesCluster))
            {
                RunCmdLet(() =>
                {
                    var attach = this.IsParameterBound(c => c.AcrNameToAttach);
                    var detach = this.IsParameterBound(c => c.AcrNameToDetach);
                    if ((attach || detach) && !string.IsNullOrEmpty(resource?.Subscription) &&
                        !string.Equals(resource.Subscription, DefaultContext.Subscription.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new AzPSArgumentException(Resources.AcrClusterSubscriptionMismatch,
                            ParameterSetName == IdParameterSet ? nameof(Id) : nameof(InputObject),
                            desensitizedMessage: Resources.AcrClusterSubscriptionMismatch);
                    }
                    var attachId = attach ? getSpecifiedAcr(AcrNameToAttach, nameof(AcrNameToAttach)) : null;
                    var detachId = detach ? getSpecifiedAcr(AcrNameToDetach, nameof(AcrNameToDetach)) : null;

                    AcsServicePrincipal acsServicePrincipal;
                    if (Exists())
                    {
                        if (cluster == null)
                        {
                            cluster = Client.ManagedClusters.Get(ResourceGroupName, Name);
                        }

                        if (this.IsParameterBound(c => c.Location))
                        {
                            throw new AzPSArgumentException(
                                Resources.LocationCannotBeUpdateForExistingCluster,
                                nameof(Location),
                                desensitizedMessage: Resources.LocationCannotBeUpdateForExistingCluster);
                        }

                        if (this.IsParameterBound(c => c.DnsNamePrefix))
                        {
                            WriteVerbose(Resources.UpdatingDnsNamePrefix);
                            cluster.DnsPrefix = DnsNamePrefix;
                        }

                        if (this.IsParameterBound(c => c.SshKeyValue))
                        {
                            WriteVerbose(Resources.UpdatingSshKeyValue);
                            cluster.LinuxProfile.Ssh.PublicKeys = new List<ContainerServiceSshPublicKey>
                            {
                                new ContainerServiceSshPublicKey(GetSshKey(SshKeyValue))
                            };
                        }
                        if (this.IsParameterBound(c => c.ServicePrincipalIdAndSecret))
                        {
                            WriteVerbose(Resources.UpdatingServicePrincipal);
                            acsServicePrincipal = EnsureServicePrincipal(ServicePrincipalIdAndSecret.UserName, ServicePrincipalIdAndSecret.Password?.ConvertToString());

                            var spProfile = new ManagedClusterServicePrincipalProfile(
                                acsServicePrincipal.SpId,
                                acsServicePrincipal.ClientSecret);
                            cluster.ServicePrincipalProfile = spProfile;
                        }

                        if (this.IsParameterBound(c => c.LinuxProfileAdminUserName))
                        {
                            WriteVerbose(Resources.UpdatingAdminUsername);
                            cluster.LinuxProfile.AdminUsername = LinuxProfileAdminUserName;
                        }

                        if (NeedUpdateNodeAgentPool())
                        {
                            ManagedClusterAgentPoolProfile defaultAgentPoolProfile;

                            string nodePoolName = "default";
                            if (this.IsParameterBound(c => c.NodeName))
                            {
                                nodePoolName = NodeName;
                            }

                            if (cluster.AgentPoolProfiles.Any(x => x.Name == nodePoolName))
                            {
                                defaultAgentPoolProfile = cluster.AgentPoolProfiles.First(x => x.Name == nodePoolName);
                            }
                            else
                            {
                                throw new AzPSArgumentException(
                                    Resources.SpecifiedAgentPoolDoesNotExist,
                                    nameof(Name),
                                    desensitizedMessage: Resources.SpecifiedAgentPoolDoesNotExist);
                            }

                            if (this.IsParameterBound(c => c.NodeMinCount))
                            {
                                defaultAgentPoolProfile.MinCount = NodeMinCount;
                            }
                            if (this.IsParameterBound(c => c.NodeMaxCount))
                            {
                                defaultAgentPoolProfile.MaxCount = NodeMaxCount;
                            }
                            if (this.IsParameterBound(c => c.EnableNodeAutoScaling))
                            {
                                defaultAgentPoolProfile.EnableAutoScaling = EnableNodeAutoScaling.ToBool();
                            }
                            if (this.IsParameterBound(c => c.NodeVmSize))
                            {
                                WriteVerbose(Resources.UpdatingNodeVmSize);
                                defaultAgentPoolProfile.VMSize = NodeVmSize;
                            }

                            if (this.IsParameterBound(c => c.NodeCount))
                            {
                                WriteVerbose(Resources.UpdatingNodeCount);
                                defaultAgentPoolProfile.Count = NodeCount;
                            }

                            if (this.IsParameterBound(c => c.NodeOsDiskSize))
                            {
                                WriteVerbose(Resources.UpdatingNodeOsDiskSize);
                                defaultAgentPoolProfile.OSDiskSizeGb = NodeOsDiskSize;
                            }

                            if (this.IsParameterBound(c => c.NodePoolMode))
                            {
                                WriteVerbose(Resources.UpdatingNodePoolMode);
                                defaultAgentPoolProfile.Mode = NodePoolMode;
                            }
                            if (this.IsParameterBound(c => c.NodePoolLabel))
                            {
                                WriteVerbose(Resources.UpdatingNodePoolLabels);
                                defaultAgentPoolProfile.NodeLabels = new Dictionary<string, string>();
                                foreach (var key in NodePoolLabel.Keys)
                                {
                                    defaultAgentPoolProfile.NodeLabels.Add(key.ToString(), NodePoolLabel[key].ToString());
                                }
                            }
                            if (this.IsParameterBound(c => c.NodeTaint))
                            {
                                defaultAgentPoolProfile.NodeTaints = NodeTaint;
                            }
                            if (this.IsParameterBound(c => c.NodePoolTag))
                            {
                                defaultAgentPoolProfile.Tags = new Dictionary<string, string>();
                                foreach (var key in NodePoolTag.Keys)
                                {
                                    defaultAgentPoolProfile.Tags.Add(key.ToString(), NodePoolTag[key].ToString());
                                }
                            }
                            if (this.IsParameterBound(c => c.NodeWorkloadRuntime))
                            {
                                defaultAgentPoolProfile.WorkloadRuntime = NodeWorkloadRuntime;
                            }
                        }
                        if (this.IsParameterBound(c => c.KubernetesVersion) && this.IsParameterBound(c => c.NodeImageOnly))
                        {
                            throw new AzPSArgumentException(Resources.UpdateKubernetesVersionAndNodeImageOnlyConflict, "KubernetesVersion");
                        }

                        bool allAgentPoolVirtualMachineScaleSets = cluster.AgentPoolProfiles.All(c => c.Type.ToLower().Equals("virtualmachinescalesets"));
                        if (this.IsParameterBound(c => c.NodeImageOnly))
                        {
                            if (!ShouldProcess(Resources.ConfirmOnlyUpgradeNodeVersion, ""))
                            {
                                return;
                            }

                            foreach (var agentPoolProfile in cluster.AgentPoolProfiles)
                            {
                                if (!allAgentPoolVirtualMachineScaleSets)
                                {
                                    throw new AzPSApplicationException(Resources.NotUsingVirtualMachineScaleSets);
                                }
                                var agentPoolClient = Client.AgentPools.Get(ResourceGroupName, Name, agentPoolProfile.Name);
                                Client.AgentPools.UpgradeNodeImageVersion(ResourceGroupName, Name, agentPoolProfile.Name);
                            }
                            cluster = Client.ManagedClusters.Get(ResourceGroupName, Name);
                            WriteObject(AdapterHelper<ManagedCluster, PSKubernetesCluster>.Adapt(cluster));
                            return;
                        }
                        if (this.IsParameterBound(c => c.KubernetesVersion))
                        {
                            WriteVerbose(Resources.UpdatingKubernetesVersion);
                            cluster.KubernetesVersion = KubernetesVersion;
                        }
                        if (this.IsParameterBound(c => c.SupportPlan))
                        {
                            cluster.SupportPlan = SupportPlan;
                        }
                        if (this.IsParameterBound(c => c.EnablePublicNetworkAccess))
                        {
                            cluster.PublicNetworkAccess = GetPublicNetworkAccess();
                        }
                        bool upgradeAllNode = false;
                        if (cluster.MaxAgentPools < 8 || !allAgentPoolVirtualMachineScaleSets)
                        {
                            if (this.IsParameterBound(c => c.ControlPlaneOnly))
                            {
                                if (!ShouldProcess(string.Format(Resources.ConfirmControlPlaneOnlyInVMASCluster, KubernetesVersion), ""))
                                {
                                    return;
                                }
                            }
                            upgradeAllNode = true;
                        }
                        else
                        {
                            if (!this.IsParameterBound(c => c.ControlPlaneOnly))
                            {
                                if (!ShouldProcess(string.Format(Resources.ConfirmNotControlPlaneOnly, KubernetesVersion), ""))
                                {
                                    return;
                                }
                                upgradeAllNode = true;
                            }
                            else
                            {
                                if (!ShouldProcess(string.Format(Resources.ConfirmControlPlaneOnly, KubernetesVersion), ""))
                                {
                                    return;
                                }
                            }
                        }
                        if (upgradeAllNode)
                        {
                            cluster.AgentPoolProfiles.ForEach(c => c.OrchestratorVersion = KubernetesVersion);
                        }

                        if (this.IsParameterBound(c => c.Tag))
                        {
                            WriteVerbose(Resources.UpdatingTags);
                            cluster.Tags = TagsConversionHelper.CreateTagDictionary(Tag, true);
                        }

                        //To avoid server error: for agentPoolProfiles.availabilityZones, server will expect
                        //$null instead of empty collection, otherwise it will throw error.
                        foreach(var profile in cluster.AgentPoolProfiles)
                        {
                            if(profile.AvailabilityZones?.Count == 0)
                            {
                                profile.AvailabilityZones = null;
                            }
                        }

                        WriteVerbose(Resources.UpdatingYourManagedKubernetesCluster);
                    }
                    else
                    {
                        WriteVerbose(Resources.PreparingForDeploymentOfYourNewManagedKubernetesCluster);
                        cluster = BuildNewCluster();
                    }

                    if (attach || detach)
                    {
                        acsServicePrincipal = EnsureServicePrincipal(ServicePrincipalIdAndSecret?.UserName, ServicePrincipalIdAndSecret?.Password?.ConvertToString());
                        if (attach)
                        {
                            AddAcrRoleAssignment(attachId, acsServicePrincipal);
                        }
                        if (detach)
                        {
                            RemoveAcrRoleAssignment(detachId, acsServicePrincipal);
                        }
                    }
                    cluster.NetworkProfile = SetNetworkProfile(cluster.NetworkProfile);
                    cluster.ApiServerAccessProfile = CreateOrUpdateApiServerAccessProfile(cluster.ApiServerAccessProfile);
                    cluster.HttpProxyConfig = CreateOrUpdateHttpProxyConfig(cluster.HttpProxyConfig);
                    cluster.AutoUpgradeProfile = CreateOrUpdateAutoUpgradeProfile(cluster.AutoUpgradeProfile);
                    if (this.IsParameterBound(c => c.FqdnSubdomain))
                    {
                        cluster.FqdnSubdomain = FqdnSubdomain;
                    }
                    if (this.IsParameterBound(c => c.AssignKubeletIdentity))
                    {
                        string controlplaneUserMIResourceId = GetControlPlaneUserManagedIdentity(cluster);
                        AddMsiRoleAssignment(controlplaneUserMIResourceId, AssignKubeletIdentity);
                        var kubeletUserMI = GetUserManagedIdentity(AssignKubeletIdentity);
                        if (kubeletUserMI == null)
                        {
                            throw new AzPSArgumentException($"Can't find the user managed identity with id {AssignKubeletIdentity}", nameof(AssignKubeletIdentity));
                        }

                        cluster.IdentityProfile = new Dictionary<string, UserAssignedIdentity>
                        {
                            { "kubeletidentity", new UserAssignedIdentity(AssignKubeletIdentity, kubeletUserMI.ClientId, kubeletUserMI.ObjectId) }
                        };
                    }
                    if (this.IsParameterBound(c => c.AutoScalerProfile))
                    {
                        cluster.AutoScalerProfile = AutoScalerProfile;
                    }
                    if (this.IsParameterBound(c => c.EnableUptimeSLA))
                    {
                        if (EnableUptimeSLA.ToBool())
                        {
                            cluster.Sku = new ManagedClusterSKU(name: "Base", tier: "Standard");
                        }
                        else
                        {
                            cluster.Sku = new ManagedClusterSKU(name: "Base", tier: "Free");
                        }
                    }
                    if (this.IsParameterBound(c => c.AadProfile))
                    {
                        cluster.AadProfile = AadProfile;
                    }
                    if (EnableOidcIssuer.IsPresent)
                    {
                        cluster.OidcIssuerProfile = new ManagedClusterOidcIssuerProfile(enabled: true);
                    }
                    if (cluster.WindowsProfile != null)
                    {
                        if (this.IsParameterBound(c => c.WindowsProfileAdminUserPassword) && WindowsProfileAdminUserPassword != null)
                        {
                            cluster.WindowsProfile.AdminPassword = WindowsProfileAdminUserPassword.ConvertToString();
                        }
                        if (this.IsParameterBound(c => c.EnableAHUB))
                        {
                            if (EnableAHUB.ToBool())
                            {
                                cluster.WindowsProfile.LicenseType = "Windows_Server";
                            }
                            else
                            {
                                cluster.WindowsProfile.LicenseType = "None";
                            }
                        }
                    }
                    if (this.IsParameterBound(c => c.DiskEncryptionSetID))
                    {
                        cluster.DiskEncryptionSetId = DiskEncryptionSetID;
                    }
                    if (this.IsParameterBound(c => c.DisableLocalAccount))
                    {
                        cluster.DisableLocalAccounts = DisableLocalAccount.ToBool();
                    }
                    if (this.IsParameterBound(c => c.EnableMonitorMetric))
                    {
                        cluster.AzureMonitorProfile = new ManagedClusterAzureMonitorProfile(new ManagedClusterAzureMonitorProfileMetrics(enabled: EnableMonitorMetric.ToBool()));
                    }
                    if (this.IsParameterBound(c => c.EnableAIToolchainOperator))
                    {
                        cluster.AiToolchainOperatorProfile = new ManagedClusterAIToolchainOperatorProfile(enabled: EnableAIToolchainOperator.ToBool());
                    }
                    if (this.IsParameterBound(c => c.EnableOidcIssuer))
                    {
                        cluster.OidcIssuerProfile = new ManagedClusterOidcIssuerProfile(enabled: EnableOidcIssuer.ToBool());
                    }
                    if (this.IsParameterBound(c => c.NodeProvisioningMode) || this.IsParameterBound(c => c.NodeProvisioningDefaultPool))
                    {
                        if (cluster.NodeProvisioningProfile == null)
                        {
                            cluster.NodeProvisioningProfile = new ManagedClusterNodeProvisioningProfile();
                        }
                        if (this.IsParameterBound(c => c.NodeProvisioningMode))
                        {
                            cluster.NodeProvisioningProfile.Mode = NodeProvisioningMode;
                        }
                        if (this.IsParameterBound(c => c.NodeProvisioningDefaultPool))
                        {
                            cluster.NodeProvisioningProfile.DefaultNodePools = NodeProvisioningDefaultPool;
                        }
                    }
                    if (this.IsParameterBound(c => c.NodeResourceGroupRestrictionLevel))
                    {
                        cluster.NodeResourceGroupProfile = new ManagedClusterNodeResourceGroupProfile();
                        cluster.NodeResourceGroupProfile.RestrictionLevel = NodeResourceGroupRestrictionLevel;
                    }
                    cluster.MetricsProfile = CreateOrUpdateMetricsProfile(cluster.MetricsProfile);
                    cluster.BootstrapProfile = CreateOrUpdateBootstrapProfile(cluster.BootstrapProfile);
                    cluster.PodIdentityProfile = CreateOrUpdatePodIdentityProfile(cluster.PodIdentityProfile);
                    cluster.SecurityProfile = CreateOrUpdateSecurityProfile(cluster.SecurityProfile);
                    cluster.WorkloadAutoScalerProfile = CreateOrUpdateWorkloadAutoScalerProfile(cluster.WorkloadAutoScalerProfile);
                    cluster.StorageProfile = CreateOrUpdateStorageProfile(cluster.StorageProfile);

                    SetIdentity(cluster);

                    var kubeCluster = this.CreateOrUpdate(ResourceGroupName, Name, cluster);
                    WriteObject(AdapterHelper<ManagedCluster, PSKubernetesCluster>.Adapt(kubeCluster));
                });
            }
        }

        private string GetControlPlaneUserManagedIdentity(ManagedCluster cluster)
        {
            bool isUsingManagedIdentity = EnableManagedIdentity.IsPresent || cluster.Identity != null;
            bool isUsingUserManagedIdentity = this.IsParameterBound(c => c.AssignKubeletIdentity) || cluster.Identity.UserAssignedIdentities != null;
            if (!isUsingManagedIdentity || !isUsingUserManagedIdentity)
            {
                throw new AzPSArgumentException(
                        "Parameter 'AssignKubeletIdentity' must work together with 'EnableManagedIdentity' and 'AssignIdentity'.",
                        nameof(AssignKubeletIdentity));
            }
            if (this.IsParameterBound(c => c.AssignIdentity))
            {
                return AssignIdentity;
            }
            return cluster.Identity.UserAssignedIdentities.Keys.FirstOrDefault();
        }

        private void RemoveAcrRoleAssignment(string acrResourceId, AcsServicePrincipal acsServicePrincipal)
        {
            var roleDefinitionId = GetRoleId("acrpull", acrResourceId);
            var spObjectId = getSPObjectId(acsServicePrincipal);

            RoleAssignment roleAssignment = GetRoleAssignmentWithRoleDefinitionId(roleDefinitionId, acrResourceId, spObjectId);
            if (roleAssignment == null)
            {
                throw new AzPSInvalidOperationException(
                    Resources.CouldNotDeleteAcrRoleAssignment,
                    desensitizedMessage: Resources.CouldNotDeleteAcrRoleAssignment);
            }

            var deleteResult = RetryAction(() => AuthClient.RoleAssignments.DeleteById(roleAssignment.Id));
            if (!deleteResult)
            {
                throw new AzPSInvalidOperationException(
                    Resources.CouldNotDeleteAcrRoleAssignment,
                    desensitizedMessage: Resources.CouldNotDeleteAcrRoleAssignment);
            }
        }

        private bool NeedUpdateNodeAgentPool()
        {
            return this.IsParameterBound(c => c.NodeCount) || this.IsParameterBound(c => c.NodeOsDiskSize) || 
                this.IsParameterBound(c => c.NodeVmSize) || this.IsParameterBound(c => c.EnableNodeAutoScaling) ||
                this.IsParameterBound(c => c.NodeMinCount) || this.IsParameterBound(c => c.NodeMaxCount) || 
                this.IsParameterBound(c => c.NodePoolMode) || this.IsParameterBound(c => c.NodePoolLabel) ||
                this.IsParameterBound(c => c.NodePoolTag) || this.IsParameterBound(c => c.NodeTaint);
        }
    }
}
