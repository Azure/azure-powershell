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
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Commands.ResourceManager.Common.Tags;
using Microsoft.Azure.Management.Network;
using Microsoft.WindowsAzure.Commands.Common.CustomAttributes;
using Microsoft.Azure.Management.Internal.Resources.Utilities.Models;
using MNM = Microsoft.Azure.Management.Network.Models;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.New, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "Firewall", SupportsShouldProcess = true, DefaultParameterSetName = DefaultParameterSet), OutputType(typeof(PSAzureFirewall))]
    public class NewAzureFirewallCommand : AzureFirewallBaseCmdlet

    {
        private const string DefaultParameterSet = "Default";
        private PSVirtualNetwork virtualNetwork;
        private PSPublicIpAddress[] publicIpAddresses;

        [Alias("ResourceName")]
        [Parameter(
            Mandatory = true,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The resource name.")]
        [ValidateNotNullOrEmpty]
        public virtual string Name { get; set; }

        [Parameter(
            Mandatory = true,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The resource group name.")]
        [ValidateNotNullOrEmpty]
        public virtual string ResourceGroupName { get; set; }

        [Parameter(
            Mandatory = true,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "location.")]
        [ValidateNotNullOrEmpty]
        public virtual string Location { get; set; }

        [Parameter(
            Mandatory = true,
            ValueFromPipelineByPropertyName = true,
            ParameterSetName = "OldIpConfigurationParameterValues",
            HelpMessage = "Virtual Network Name")]
        [ValidateNotNullOrEmpty]
        public string VirtualNetworkName { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            ParameterSetName = "OldIpConfigurationParameterValues",
            HelpMessage = "Public IP address name. The Public IP must use Standard SKU and must belong to the same resource group as the Firewall.")]
        [ValidateNotNullOrEmpty]
        public string PublicIpName { get; set; }

        [Parameter(
            Mandatory = true,
            ValueFromPipeline = true,
            ParameterSetName = "IpConfigurationParameterValues",
            HelpMessage = "Virtual Network")]
        [ValidateNotNullOrEmpty]
        public PSVirtualNetwork VirtualNetwork { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "One or more Public IP Addresses. The Public IP addresses must use Standard SKU and must belong to the same resource group as the Firewall.")]
        [ValidateNotNullOrEmpty]
        public PSPublicIpAddress[] PublicIpAddress { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            ParameterSetName = "IpConfigurationParameterValues",
            HelpMessage = "One or more Public IP Addresses to use for management traffic. The Public IP addresses must use Standard SKU and must belong to the same resource group as the Firewall.")]
        [ValidateNotNullOrEmpty]
        public PSPublicIpAddress ManagementPublicIpAddress { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The list of AzureFirewallApplicationRuleCollections")]
        public PSAzureFirewallApplicationRuleCollection[] ApplicationRuleCollection { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The list of AzureFirewallNatRuleCollections")]
        public PSAzureFirewallNatRuleCollection[] NatRuleCollection { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The list of AzureFirewallNetworkRuleCollections")]
        public PSAzureFirewallNetworkRuleCollection[] NetworkRuleCollection { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The operation mode for Threat Intelligence.")]
        [ValidateSet(
            MNM.AzureFirewallThreatIntelMode.Alert,
            MNM.AzureFirewallThreatIntelMode.Deny,
            MNM.AzureFirewallThreatIntelMode.Off,
            IgnoreCase = false)]
        public string ThreatIntelMode { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "The whitelist for Threat Intelligence")]
        public PSAzureFirewallThreatIntelWhitelist ThreatIntelWhitelist { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "The private IP ranges to which traffic won't be SNAT'ed"
        )]
        public string[] PrivateRange { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Enable DNS Proxy. By default it is disabled."
        )]
        public SwitchParameter EnableDnsProxy { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "The list of DNS Servers"
        )]
        public string[] DnsServer { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "A hashtable which represents resource tags.")]
        public Hashtable Tag { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Do not ask for confirmation if you want to overwrite a resource")]
        public SwitchParameter Force { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Run cmdlet in the background")]
        public SwitchParameter AsJob { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "A list of availability zones denoting where the firewall needs to come from.")]
        public string[] Zone { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The edge zone where the firewall needs to be deployed.")]
        public string EdgeZone { get; set; }

        [Alias("Sku")]
        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The sku name for firewall")]
        [ValidateSet(
                MNM.AzureFirewallSkuName.AzfwHub,
                MNM.AzureFirewallSkuName.AzfwVnet,
                IgnoreCase = false)]
        public string SkuName { get; set; }

        [Parameter(
            Mandatory = false,
            ValueFromPipelineByPropertyName = true,
            HelpMessage = "The sku tier for firewall")]
        [ValidateSet(
                MNM.AzureFirewallSkuTier.Standard,
                MNM.AzureFirewallSkuTier.Premium,
                MNM.FirewallPolicySkuTier.Basic,
                IgnoreCase = false)]
        public string SkuTier { get; set; }

        [Parameter(
                Mandatory = false,
                ValueFromPipelineByPropertyName = true,
                HelpMessage = "The virtual hub that a firewall is attached to")]
        public string VirtualHubId { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "The ip addresses for the firewall attached to a virtual hub")]
        public PSAzureFirewallHubIpAddresses HubIPAddress { get; set; }

        [Parameter(
                Mandatory = false,
                ValueFromPipelineByPropertyName = true,
                HelpMessage = "The firewall policy attached to the firewall")]
        public string FirewallPolicyId { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Allow Active FTP. By default it is false."
        )]
        public SwitchParameter AllowActiveFTP { get; set; }

        [Parameter(
           Mandatory = false,
           HelpMessage = "Enable Fat Flow Logging. By default it is false."
       )]
        public SwitchParameter EnableFatFlowLogging { get; set; }

        [Parameter(
           Mandatory = false,
           HelpMessage = "Enable Dnstap Logging. By default it is false."
       )]
        public SwitchParameter EnableDnstapLogging { get; set; }

        [Parameter(
             Mandatory = false,
             HelpMessage = "Enable UDP Log Optimization. By default it is false."
       )]
        public SwitchParameter EnableUDPLogOptimization { get; set; }

        [Parameter(
        Mandatory = false,
        HelpMessage = "The Route Server Id for the firewall")]
        public string RouteServerId { get; set; }

        [Parameter(
        Mandatory = false,
        HelpMessage = "The minimum number of capacity units for this azure firewall")]
        public int? MinCapacity { get; set; }

        [Parameter(
        Mandatory = false,
        HelpMessage = "The maximum number of capacity units for this azure firewall")]
        public int? MaxCapacity { get; set; }

        [Parameter(
        Mandatory = false,
        HelpMessage = "The TCP idle timeout for the azure firewall, in minutes. Valid values range from 4 to 64, inclusive.")]
        [ValidateRange(4, 64)]
        public int? TcpIdleTimeoutInMinutes { get; set; }

        public override void Execute()
        {
            // Old params provided - Get the virtual network, get the public IP address
            if (!string.IsNullOrEmpty(VirtualNetworkName))
            {
                var vnet = this.VirtualNetworkClient.Get(this.ResourceGroupName, VirtualNetworkName);
                this.virtualNetwork = NetworkResourceManagerProfile.Mapper.Map<PSVirtualNetwork>(vnet);

                var publicIp = this.PublicIPAddressesClient.Get(this.ResourceGroupName, PublicIpName);
                this.publicIpAddresses = new PSPublicIpAddress[]
                {
                    NetworkResourceManagerProfile.Mapper.Map<PSPublicIpAddress>(publicIp)
                };
            }
            // New params
            else if (VirtualNetwork != null)
            {
                this.virtualNetwork = VirtualNetwork;
                this.publicIpAddresses = PublicIpAddress;
            }

            base.Execute();

            var present = this.IsAzureFirewallPresent(this.ResourceGroupName, this.Name);
            ConfirmAction(
                Force.IsPresent,
                string.Format(Properties.Resources.OverwritingResource, Name),
                Properties.Resources.CreatingResourceMessage,
                Name,
                () => WriteObject(this.CreateAzureFirewall()),
                () => present);
        }

        private PSAzureFirewall CreateAzureFirewall()
        {
            var firewall = new PSAzureFirewall();
            var sku = new PSAzureFirewallSku();
            sku.Name = !string.IsNullOrEmpty(this.SkuName) ? this.SkuName : MNM.AzureFirewallSkuName.AzfwVnet;
            sku.Tier = !string.IsNullOrEmpty(this.SkuTier) ? this.SkuTier : MNM.AzureFirewallSkuTier.Standard;

            // Validate that EdgeZone and Zones are not both specified
            if (!string.IsNullOrEmpty(this.EdgeZone) && this.Zone != null)
            {
                throw new ArgumentException("Zones cannot be specified when EdgeZone is provided. EdgeZone deployments do not support availability zones.", nameof(this.Zone));
            }

            // Validate that VirtualNetwork and PublicIpAddress are in the same EdgeZone when EdgeZone is specified
            if (!string.IsNullOrEmpty(this.EdgeZone))
            {
                // Check VirtualNetwork has matching ExtendedLocation
                if (this.virtualNetwork != null)
                {
                    if (this.virtualNetwork.ExtendedLocation == null || 
                        string.IsNullOrEmpty(this.virtualNetwork.ExtendedLocation.Name) ||
                        !this.virtualNetwork.ExtendedLocation.Name.Equals(this.EdgeZone, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException($"Virtual Network must be deployed in the same edge zone '{this.EdgeZone}' as the firewall. The Virtual Network's extended location does not match.", nameof(VirtualNetwork));
                    }
                }

                // Check PublicIpAddress(es) have matching ExtendedLocation
                if (this.publicIpAddresses != null && this.publicIpAddresses.Length > 0)
                {
                    foreach (var pip in this.publicIpAddresses)
                    {
                        if (pip.ExtendedLocation == null || 
                            string.IsNullOrEmpty(pip.ExtendedLocation.Name) ||
                            !pip.ExtendedLocation.Name.Equals(this.EdgeZone, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new ArgumentException($"Public IP Address '{pip.Name}' must be deployed in the same edge zone '{this.EdgeZone}' as the firewall. The Public IP's extended location does not match.", nameof(PublicIpAddress));
                        }
                    }
                }

                // Check ManagementPublicIpAddress has matching ExtendedLocation
                if (this.ManagementPublicIpAddress != null)
                {
                    if (this.ManagementPublicIpAddress.ExtendedLocation == null || 
                        string.IsNullOrEmpty(this.ManagementPublicIpAddress.ExtendedLocation.Name) ||
                        !this.ManagementPublicIpAddress.ExtendedLocation.Name.Equals(this.EdgeZone, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException($"Management Public IP Address must be deployed in the same edge zone '{this.EdgeZone}' as the firewall. The Management Public IP's extended location does not match.", nameof(ManagementPublicIpAddress));
                    }
                }
            }

            if (sku.Tier.Equals(MNM.AzureFirewallSkuTier.Basic) && !string.IsNullOrEmpty(this.Location))
            {
                if (FirewallConstants.IsRegionRestrictedForBasicFirewall(this.Location))
                {
                    throw new ArgumentException("Basic Sku Firewall is not supported in this region yet - " + this.Location, nameof(this.Location));
                }
            }
            if (this.SkuName == MNM.AzureFirewallSkuName.AzfwHub)
            {

                if (VirtualHubId != null && this.Location != null)
                {
                    var resourceInfo = new ResourceIdentifier(VirtualHubId);
                    var hub = this.VirtualHubClient.Get(resourceInfo.ResourceGroupName, resourceInfo.ResourceName);
                    if (hub.Location != this.Location)
                    {
                        throw new ArgumentException("VirtualHub and Firewall cannot be in different locations", nameof(VirtualHubId));
                    }

                }

                if (this.HubIPAddress != null && this.HubIPAddress.PublicIPs != null && this.HubIPAddress.PublicIPs.Addresses != null)
                {
                    throw new ArgumentException("The list of public Ip addresses cannot be provided during the firewall creation");
                }

                if (this.HubIPAddress != null && this.HubIPAddress.PublicIPv6s != null && this.HubIPAddress.PublicIPv6s.Addresses != null)
                {
                    throw new ArgumentException("The list of public IPv6 addresses cannot be provided during the firewall creation");
                }
                if (this.HubIPAddress != null && this.HubIPAddress.PublicIPv6s != null && this.HubIPAddress.PublicIPv6s.Count > 0 && (this.HubIPAddress.PublicIPs == null || this.HubIPAddress.PublicIPs.Count <= 0))
                {
                    throw new ArgumentException("An IPv4 public IP count is required when configuring IPv6 public IPs", nameof(HubIPAddress));
                }

                if(this.RouteServerId != null)
                {
                    throw new ArgumentException("The Route Server is not supported on AZFW_Hub SKU Firewalls");
                }

                if (this.VirtualNetwork != null)
                {
                    throw new ArgumentException("Virtual Network is not supported on AZFW_Hub sku Firewalls");
                }

                if (this.PublicIpAddress != null && this.HubIPAddress != null)
                {
                    throw new ArgumentException("Public IP address can only be provided as part of PublicIps or HubIPAddresses. Not both at the same time.");
                }

                firewall = new PSAzureFirewall()
                {
                    Name = this.Name,
                    ResourceGroupName = this.ResourceGroupName,
                    Location = this.Location,
                    Sku = sku,
                    VirtualHub = VirtualHubId != null ? new MNM.SubResource(VirtualHubId) : null,
                    FirewallPolicy = FirewallPolicyId != null ? new MNM.SubResource(FirewallPolicyId) : null,
                    HubIPAddresses = this.HubIPAddress,
                    Zones = (!string.IsNullOrEmpty(this.EdgeZone)) ? null : (this.Zone == null ? null : this.Zone.ToList()),
                    EnableFatFlowLogging = (this.EnableFatFlowLogging.IsPresent ? "True" : null),
                    EnableDnstapLogging = (this.EnableDnstapLogging.IsPresent ? "True" : null),
                    EnableUDPLogOptimization = (this.EnableUDPLogOptimization.IsPresent ? "True" : null),
                    ExtendedLocation = (!string.IsNullOrEmpty(this.EdgeZone)) ? new PSExtendedLocation(this.EdgeZone) : null
                };

                if (this.PublicIpAddress != null) 
                {
                    firewall.AddIpAddressesForByopipHubFirewall(this.PublicIpAddress);
                }
            }
            else
            {
                firewall = new PSAzureFirewall()
                {
                    Name = this.Name,
                    ResourceGroupName = this.ResourceGroupName,
                    Location = this.Location,
                    FirewallPolicy = FirewallPolicyId != null ? new MNM.SubResource(FirewallPolicyId) : null,
                    ApplicationRuleCollections = this.ApplicationRuleCollection?.ToList(),
                    NatRuleCollections = this.NatRuleCollection?.ToList(),
                    NetworkRuleCollections = this.NetworkRuleCollection?.ToList(),
                    ThreatIntelMode = this.ThreatIntelMode ?? MNM.AzureFirewallThreatIntelMode.Alert,
                    ThreatIntelWhitelist = this.ThreatIntelWhitelist,
                    PrivateRange = this.PrivateRange,
                    DNSEnableProxy = (this.EnableDnsProxy.IsPresent ? "true" : null),
                    DNSServer = this.DnsServer,
                    AllowActiveFTP = (this.AllowActiveFTP.IsPresent ? "true" : null),
                    Sku = sku,
                    EnableFatFlowLogging = (this.EnableFatFlowLogging.IsPresent ? "True" : null),
                    EnableDnstapLogging = (this.EnableDnstapLogging.IsPresent ? "True" : null),
                    EnableUDPLogOptimization = (this.EnableUDPLogOptimization.IsPresent ? "True" : null),
                    RouteServerId = this.RouteServerId,
                    ExtendedLocation = (!string.IsNullOrEmpty(this.EdgeZone)) ? new PSExtendedLocation(this.EdgeZone) : null
                };

                if (this.Zone != null)
                {
                    firewall.Zones = (!string.IsNullOrEmpty(this.EdgeZone)) ? null : this.Zone?.ToList();
                }

                if (this.virtualNetwork != null)
                {
                    if (firewall.Sku != null && firewall.Sku.Tier.Equals(MNM.AzureFirewallSkuTier.Basic))
                    {
                        firewall.AllocateBasicSku(this.virtualNetwork, this.publicIpAddresses, this.ManagementPublicIpAddress);
                    }
                    else
                    {
                        firewall.Allocate(this.virtualNetwork, this.publicIpAddresses, this.ManagementPublicIpAddress);
                    }
                }
                firewall.ValidateDNSProxyRequirements();
            }

            PSAzureFirewallAutoscaleConfiguration autoscaleConfiguration = new PSAzureFirewallAutoscaleConfiguration();

            if (this.MinCapacity.HasValue)
            {
                autoscaleConfiguration.MinCapacity = this.MinCapacity.Value;
            }
            if (this.MaxCapacity.HasValue)
            {
                autoscaleConfiguration.MaxCapacity = this.MaxCapacity.Value;
            }

            firewall.AutoscaleConfiguration = autoscaleConfiguration;
            firewall.TcpIdleTimeoutInMinutes = this.TcpIdleTimeoutInMinutes;

            // Map to the sdk object
            var azureFirewallModel = NetworkResourceManagerProfile.Mapper.Map<MNM.AzureFirewall>(firewall);
            azureFirewallModel.Tags = TagsConversionHelper.CreateTagDictionary(this.Tag, validate: true);

            // Execute the Create AzureFirewall call
            this.AzureFirewallClient.CreateOrUpdate(this.ResourceGroupName, this.Name, azureFirewallModel);
            return this.GetAzureFirewall(this.ResourceGroupName, this.Name);
        }
    }
}
