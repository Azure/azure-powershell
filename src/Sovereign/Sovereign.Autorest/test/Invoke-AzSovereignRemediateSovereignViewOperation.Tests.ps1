# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

param(
    [string]$ModuleRoot = (Split-Path $PSScriptRoot -Parent)
)

Import-Module (Join-Path $ModuleRoot 'bin/Az.Sovereign.private.dll') -ErrorAction Stop

if (-not ('SovereignRemediationTests.ResponseQueue' -as [type])) {
    $references = @(
        [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.ISendAsync].Assembly.Location
        [System.Net.Http.HttpResponseMessage].Assembly.Location
        [System.Reflection.Assembly]::Load('netstandard, Version=2.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51').Location
    )
    if ($PSVersionTable.PSEdition -eq 'Core') {
        $references += 'System.Runtime', 'System.Collections'
    }
    Add-Type -ReferencedAssemblies $references -TypeDefinition @'
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime;

namespace SovereignRemediationTests
{
    // Polling can resume off the PowerShell thread, where scriptblock delegates cannot run.
    public sealed class ResponseQueue : ISendAsync
    {
        public readonly Queue<HttpResponseMessage> Responses = new Queue<HttpResponseMessage>();
        public readonly List<string> Requests = new List<string>();

        public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, IEventListener listener)
        {
            Requests.Add(request.Method + " " + request.RequestUri.AbsoluteUri);
            return Task.FromResult(Responses.Dequeue());
        }
    }
}
'@
}

Describe 'Sovereign remediation response deserialization' {
    It 'reads the remediation ID from a completed operation status' {
        $result = [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.SovereignViewRemediateResult]::FromJsonString(
            '{"status":"Succeeded","properties":{"remediationId":"completed-remediation"}}')

        $result.RemediationId | Should Be 'completed-remediation'
    }

    It 'continues to read the documented top-level remediation ID' {
        $result = [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.SovereignViewRemediateResult]::FromJsonString(
            '{"remediationId":"direct-remediation"}')

        $result.RemediationId | Should Be 'direct-remediation'
    }

    It 'preserves the top-level ID when both response shapes are present' {
        $result = [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.SovereignViewRemediateResult]::FromJsonString(
            '{"remediationId":"direct-remediation","properties":{"remediationId":"nested-remediation"}}')

        $result.RemediationId | Should Be 'direct-remediation'
    }

    It 'preserves service error details' {
        $result = [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.SovereignViewRemediateResult]::FromJsonString(
            '{"error":{"code":"RemediationFailed","message":"Template generation failed.","target":"test-resource"}}')

        $result.Code | Should Be 'RemediationFailed'
        $result.Message | Should Be 'Template generation failed.'
        $result.Target | Should Be 'test-resource'
    }

    It 'returns the remediation ID after the generated client polls an accepted operation' {
        $sender = New-Object SovereignRemediationTests.ResponseQueue
        $accepted = New-Object System.Net.Http.HttpResponseMessage ([System.Net.HttpStatusCode]::Accepted)
        $accepted.Content = New-Object System.Net.Http.StringContent '{}'
        $accepted.Headers.Add('Azure-AsyncOperation', 'https://management.azure.com/test/operationStatuses/test-operation')
        $accepted.Headers.Add('Location', 'https://management.azure.com/test/operationResults/test-operation')
        $sender.Responses.Enqueue($accepted)
        foreach ($body in @(
            '{"status":"Running"}',
            '{"status":"Succeeded","properties":{"remediationId":"completed-remediation"}}',
            '{"status":"Succeeded","properties":{"remediationId":"completed-remediation"}}'
        )) {
            $response = New-Object System.Net.Http.HttpResponseMessage ([System.Net.HttpStatusCode]::OK)
            $response.Content = New-Object System.Net.Http.StringContent $body
            $sender.Responses.Enqueue($response)
        }
        $listener = New-Object Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.EventListener
        $client = New-Object Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Sovereign
        try {
            $task = $client.SovereignViewOperationsRemediateViaJsonStringWithResult(
                '11111111-1111-1111-1111-111111111111', 'test-rg', 'test-view', '{}', $listener, $sender)
            $result = $task.GetAwaiter().GetResult()

            $result.RemediationId | Should Be 'completed-remediation'
            $sender.Requests.Count | Should Be 4
            $sender.Requests[1] | Should Be 'GET https://management.azure.com/test/operationStatuses/test-operation'
            $sender.Requests[2] | Should Be 'GET https://management.azure.com/test/operationStatuses/test-operation'
            $sender.Requests[3] | Should Be 'GET https://management.azure.com/test/operationResults/test-operation'
            $sender.Responses.Count | Should Be 0
        }
        finally {
            $listener.Dispose()
            foreach ($response in $sender.Responses) { $response.Dispose() }
        }
    }
}
