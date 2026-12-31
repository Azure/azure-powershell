// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace Microsoft.Azure.Commands.Network.Models
{
    public class PSApplicationGatewayAuthConfig
    {
        public string Name { get; set; }

        public PSResourceId AuthenticationPolicy { get; set; }
    }
}
