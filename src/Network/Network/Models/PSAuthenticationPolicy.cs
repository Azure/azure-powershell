// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Collections.Generic;

namespace Microsoft.Azure.Commands.Network.Models
{
    public class PSAuthenticationPolicy : PSTopLevelResource
    {
        public string UserTrustProviderType { get; set; } = "entra";

        public string OnUnauthenticatedRequest { get; set; }

        public PSAuthenticationProviderProperties AuthenticationProperties { get; set; }

        public PSManagedServiceIdentity Identity { get; set; }

        public List<string> AssociatedResources { get; set; }

        public string ProvisioningState { get; set; }
    }
}
