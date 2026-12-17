Describe 'Update-AzAutoscaleSetting' {
    It 'Updates the same resource and preserves its configuration (<Variant>)' -TestCases @(
        @{ Variant = 'UpdateExpanded'; ByIdentity = $false; DryRun = $false }
        @{ Variant = 'UpdateViaIdentityExpanded'; ByIdentity = $true; DryRun = $false }
        @{ Variant = 'WhatIf'; ByIdentity = $true; DryRun = $true }
    ) {
        param($ByIdentity, $DryRun)

        $subscriptionId = '11111111-1111-1111-1111-111111111111'
        $resourceId = "/subscriptions/$subscriptionId/resourceGroups/test-rg/providers/Microsoft.Insights/autoscaleSettings/test-setting"
        $resourceJson = @"
{
  "id": "$resourceId",
  "name": "test-setting",
  "type": "Microsoft.Insights/autoscaleSettings",
  "location": "westeurope",
  "tags": { "keep": "original" },
  "properties": {
    "enabled": true,
    "profiles": [{ "name": "default", "capacity": { "minimum": "1", "maximum": "3", "default": "2" }, "rules": [] }]
  }
}
"@
        $requests = [System.Collections.Generic.List[object]]::new()
        $respond = [Microsoft.Azure.PowerShell.Cmdlets.Monitor.Autoscale.Runtime.SendAsyncStep]{
            param($request)

            $body = if ($request.Content) { $request.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
            $requests.Add(@{ Method = $request.Method.Method; Path = $request.RequestUri.AbsolutePath; Body = $body })
            $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::OK)
            $response.Content = [System.Net.Http.StringContent]::new($resourceJson, [System.Text.Encoding]::UTF8, 'application/json')
            [System.Threading.Tasks.Task]::FromResult($response)
        }.GetNewClosure()

        # The playback mock allows execution without sign-in; the last pipeline step supplies the response first.
        $mock = [Microsoft.Azure.PowerShell.Cmdlets.Monitor.Autoscale.Runtime.PipelineMock]::new((Join-Path $TestDrive 'unused.json'))
        $mock.SetPlayback()
        $parameters = @{
            Enabled = $false
            HttpPipelinePrepend = @($mock, $respond)
            WhatIf = $DryRun
            ErrorAction = 'Stop'
        }
        if ($ByIdentity) {
            $parameters.InputObject = @{ Id = $resourceId }
        } else {
            $parameters.Name = 'test-setting'
            $parameters.ResourceGroupName = 'test-rg'
            $parameters.SubscriptionId = $subscriptionId
        }

        $result = Update-AzAutoscaleSetting @parameters
        $requests[0].Method | Should -Be 'GET'
        if ($DryRun) {
            $requests.Count | Should -Be 1
            $result | Should -BeNullOrEmpty
        } else {
            $requests.Count | Should -Be 2
            $requests[1].Method | Should -Be 'PUT'
            $requests[1].Path | Should -Be $resourceId
            $payload = $requests[1].Body | ConvertFrom-Json
            $payload.properties.PSObject.Properties.Name | Should -Contain 'enabled'
            $payload.properties.enabled | Should -BeFalse
            $payload.properties.profiles[0].capacity.default | Should -Be '2'
            $payload.tags.keep | Should -Be 'original'
            $payload.location | Should -Be 'westeurope'
            $payload.PSObject.Properties.Name | Should -Not -Contain 'id'
            $result.Id | Should -Be $resourceId
        }
    }
}
