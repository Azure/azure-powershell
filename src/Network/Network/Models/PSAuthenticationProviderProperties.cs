// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Collections.Generic;

namespace Microsoft.Azure.Commands.Network.Models
{
    public class PSAuthenticationProviderProperties
    {
        public string Issuer { get; set; }

        public string JwksUri { get; set; }

        public string Audience { get; set; }

        public string ClientId { get; set; }

        public string ClientSecret { get; set; }

        public List<string> Scope { get; set; }

        public string SessionTimeout { get; set; }

        public string SessionCookieName { get; set; }
    }
}
