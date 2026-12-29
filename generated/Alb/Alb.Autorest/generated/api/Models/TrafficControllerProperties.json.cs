// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Traffic Controller Properties.</summary>
    public partial class TrafficControllerProperties
    {

        /// <summary>
        /// <c>AfterFromJson</c> will be called after the json deserialization has finished, allowing customization of the object
        /// before it is returned. Implement this method in a partial class to enable this behavior
        /// </summary>
        /// <param name="json">The JsonNode that should be deserialized into this object.</param>

        partial void AfterFromJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject json);

        /// <summary>
        /// <c>AfterToJson</c> will be called after the json serialization has finished, allowing customization of the <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject"
        /// /> before it is returned. Implement this method in a partial class to enable this behavior
        /// </summary>
        /// <param name="container">The JSON container that the serialization result will be placed in.</param>

        partial void AfterToJson(ref Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject container);

        /// <summary>
        /// <c>BeforeFromJson</c> will be called before the json deserialization has commenced, allowing complete customization of
        /// the object before it is deserialized.
        /// If you wish to disable the default deserialization entirely, return <c>true</c> in the <paramref name= "returnNow" />
        /// output parameter.
        /// Implement this method in a partial class to enable this behavior.
        /// </summary>
        /// <param name="json">The JsonNode that should be deserialized into this object.</param>
        /// <param name="returnNow">Determines if the rest of the deserialization should be processed, or if the method should return
        /// instantly.</param>

        partial void BeforeFromJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject json, ref bool returnNow);

        /// <summary>
        /// <c>BeforeToJson</c> will be called before the json serialization has commenced, allowing complete customization of the
        /// object before it is serialized.
        /// If you wish to disable the default serialization entirely, return <c>true</c> in the <paramref name="returnNow" /> output
        /// parameter.
        /// Implement this method in a partial class to enable this behavior.
        /// </summary>
        /// <param name="container">The JSON container that the serialization result will be placed in.</param>
        /// <param name="returnNow">Determines if the rest of the serialization should be processed, or if the method should return
        /// instantly.</param>

        partial void BeforeToJson(ref Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject container, ref bool returnNow);

        /// <summary>
        /// Deserializes a <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode"/> into an instance of Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties.
        /// </summary>
        /// <param name="node">a <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode" /> to deserialize from.</param>
        /// <returns>
        /// an instance of Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties FromJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode node)
        {
            return node is Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject json ? new TrafficControllerProperties(json) : null;
        }

        /// <summary>
        /// Serializes this instance of <see cref="TrafficControllerProperties" /> into a <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode" />.
        /// </summary>
        /// <param name="container">The <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject"/> container to serialize this object into. If the caller
        /// passes in <c>null</c>, a new instance will be created and returned to the caller.</param>
        /// <param name="serializationMode">Allows the caller to choose the depth of the serialization. See <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode"/>.</param>
        /// <returns>
        /// a serialized instance of <see cref="TrafficControllerProperties" /> as a <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode" />.
        /// </returns>
        public Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode ToJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject container, Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode serializationMode)
        {
            container = container ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject();

            bool returnNow = false;
            BeforeToJson(ref container, ref returnNow);
            if (returnNow)
            {
                return container;
            }
            AddIf( null != this._securityPolicyConfiguration ? (Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode) this._securityPolicyConfiguration.ToJson(null,serializationMode) : null, "securityPolicyConfigurations" ,container.Add );
            if (serializationMode.HasFlag(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeRead))
            {
                if (null != this._configurationEndpoint)
                {
                    var __w = new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.XNodeArray();
                    foreach( var __x in this._configurationEndpoint )
                    {
                        AddIf(null != (((object)__x)?.ToString()) ? (Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode) new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonString(__x.ToString()) : null ,__w.Add);
                    }
                    container.Add("configurationEndpoints",__w);
                }
            }
            if (serializationMode.HasFlag(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeRead))
            {
                if (null != this._frontend)
                {
                    var __r = new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.XNodeArray();
                    foreach( var __s in this._frontend )
                    {
                        AddIf(__s?.ToJson(null, serializationMode) ,__r.Add);
                    }
                    container.Add("frontends",__r);
                }
            }
            if (serializationMode.HasFlag(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeRead))
            {
                if (null != this._association)
                {
                    var __m = new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.XNodeArray();
                    foreach( var __n in this._association )
                    {
                        AddIf(__n?.ToJson(null, serializationMode) ,__m.Add);
                    }
                    container.Add("associations",__m);
                }
            }
            if (serializationMode.HasFlag(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeRead))
            {
                if (null != this._securityPolicy)
                {
                    var __h = new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.XNodeArray();
                    foreach( var __i in this._securityPolicy )
                    {
                        AddIf(__i?.ToJson(null, serializationMode) ,__h.Add);
                    }
                    container.Add("securityPolicies",__h);
                }
            }
            if (serializationMode.HasFlag(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeRead))
            {
                if (null != this._privateEndpointConnection)
                {
                    var __c = new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.XNodeArray();
                    foreach( var __d in this._privateEndpointConnection )
                    {
                        AddIf(__d?.ToJson(null, serializationMode) ,__c.Add);
                    }
                    container.Add("privateEndpointConnections",__c);
                }
            }
            if (serializationMode.HasFlag(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeRead))
            {
                AddIf( null != (((object)this._provisioningState)?.ToString()) ? (Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode) new Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonString(this._provisioningState.ToString()) : null, "provisioningState" ,container.Add );
            }
            AfterToJson(ref container);
            return container;
        }

        /// <summary>
        /// Deserializes a Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject into a new instance of <see cref="TrafficControllerProperties" />.
        /// </summary>
        /// <param name="json">A Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject instance to deserialize from.</param>
        internal TrafficControllerProperties(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject json)
        {
            bool returnNow = false;
            BeforeFromJson(json, ref returnNow);
            if (returnNow)
            {
                return;
            }
            {_securityPolicyConfiguration = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonObject>("securityPolicyConfigurations"), out var __jsonSecurityPolicyConfigurations) ? Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurations.FromJson(__jsonSecurityPolicyConfigurations) : _securityPolicyConfiguration;}
            {_configurationEndpoint = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray>("configurationEndpoints"), out var __jsonConfigurationEndpoints) ? If( __jsonConfigurationEndpoints as Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray, out var __v) ? new global::System.Func<System.Collections.Generic.List<string>>(()=> global::System.Linq.Enumerable.ToList(global::System.Linq.Enumerable.Select(__v, (__u)=>(string) (__u is Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonString __t ? (string)(__t.ToString()) : null)) ))() : null : _configurationEndpoint;}
            {_frontend = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray>("frontends"), out var __jsonFrontends) ? If( __jsonFrontends as Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray, out var __q) ? new global::System.Func<System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>>(()=> global::System.Linq.Enumerable.ToList(global::System.Linq.Enumerable.Select(__q, (__p)=>(Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId) (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceId.FromJson(__p) )) ))() : null : _frontend;}
            {_association = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray>("associations"), out var __jsonAssociations) ? If( __jsonAssociations as Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray, out var __l) ? new global::System.Func<System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>>(()=> global::System.Linq.Enumerable.ToList(global::System.Linq.Enumerable.Select(__l, (__k)=>(Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId) (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceId.FromJson(__k) )) ))() : null : _association;}
            {_securityPolicy = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray>("securityPolicies"), out var __jsonSecurityPolicies) ? If( __jsonSecurityPolicies as Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray, out var __g) ? new global::System.Func<System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>>(()=> global::System.Linq.Enumerable.ToList(global::System.Linq.Enumerable.Select(__g, (__f)=>(Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId) (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceId.FromJson(__f) )) ))() : null : _securityPolicy;}
            {_privateEndpointConnection = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray>("privateEndpointConnections"), out var __jsonPrivateEndpointConnections) ? If( __jsonPrivateEndpointConnections as Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonArray, out var __b) ? new global::System.Func<System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>>(()=> global::System.Linq.Enumerable.ToList(global::System.Linq.Enumerable.Select(__b, (__a)=>(Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId) (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceId.FromJson(__a) )) ))() : null : _privateEndpointConnection;}
            {_provisioningState = If( json?.PropertyT<Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonString>("provisioningState"), out var __jsonProvisioningState) ? (string)__jsonProvisioningState : (string)_provisioningState;}
            AfterFromJson(json);
        }
    }
}