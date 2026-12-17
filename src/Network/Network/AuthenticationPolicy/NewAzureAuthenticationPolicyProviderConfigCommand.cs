// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Management.Network.Models;
using System.Globalization;
using System.Linq;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.New, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "AuthenticationPolicyProviderConfig")]
    [OutputType(typeof(PSAuthenticationProviderProperties))]
    public class NewAzureAuthenticationPolicyProviderConfigCommand : NetworkBaseCmdlet
    {
        [Parameter(Mandatory = true, HelpMessage = "The HTTPS issuer URL, including its trailing slash.")]
        [ValidateNotNullOrEmpty]
        public string Issuer { get; set; }

        [Parameter(Mandatory = true, HelpMessage = "The Microsoft Entra application client ID.")]
        [ValidateNotNullOrEmpty]
        public string ClientId { get; set; }

        [Parameter(HelpMessage = "The HTTPS JSON Web Key Set URL for JWT validation.")]
        public string JwksUri { get; set; }

        [Parameter(HelpMessage = "The intended audience for JWT validation.")]
        public string Audience { get; set; }

        [Parameter(HelpMessage = "The HTTPS Key Vault secret URL, not the secret value, for user sign-in.")]
        public string ClientSecret { get; set; }

        [Parameter(HelpMessage = "The scopes requested during user sign-in, up to 10.")]
        [ValidateCount(0, 10)]
        public string[] Scope { get; set; }

        [Parameter(HelpMessage = "The session timeout in seconds, from 1 to 604800, serialized as a string.")]
        [ValidateRange(1, 604800)]
        public int? SessionTimeout { get; set; }

        [Parameter(HelpMessage = "The session cookie name for user sign-in.")]
        public string SessionCookieName { get; set; }

        public PSAuthenticationProviderProperties NewObject()
        {
            var result = new PSAuthenticationProviderProperties
            {
                Issuer = Issuer,
                ClientId = ClientId,
                JwksUri = JwksUri,
                Audience = Audience,
                ClientSecret = ClientSecret,
                Scope = Scope?.ToList(),
                SessionTimeout = SessionTimeout?.ToString(CultureInfo.InvariantCulture),
                SessionCookieName = SessionCookieName
            };
            NetworkResourceManagerProfile.Mapper.Map<AuthenticationProviderProperties>(result).Validate();
            return result;
        }

        public override void Execute()
        {
            base.Execute();
            WriteObject(NewObject());
        }
    }
}
