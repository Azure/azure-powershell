if(($null -eq $TestName) -or ($TestName -contains 'Update-AzFileShare'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Update-AzFileShare.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

function Invoke-FileShareUpdateRecordingWithRetry {
    param($Recorder, $Request, $Callback, $Next)

    if ([string]$Recorder.Mode -ne 'Record') {
        return $Recorder.SendAsync($Request, $Callback, $Next)
    }
    $capture = @{Request = $null; Response = $null}
    $captureStep = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
        param($request, $callback, $next)
        $capture.Request = [System.Net.Http.HttpRequestMessage]::new($request.Method, $request.RequestUri)
        if ($null -ne $request.Content) {
            $bytes = $request.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
            $capture.Request.Content = [System.Net.Http.ByteArrayContent]::new($bytes)
            foreach ($header in $request.Content.Headers) {
                $capture.Request.Content.Headers.TryAddWithoutValidation($header.Key, [string[]]$header.Value) | Out-Null
            }
        }
        foreach ($header in $request.Headers) {
            $capture.Request.Headers.TryAddWithoutValidation($header.Key, [string[]]$header.Value) | Out-Null
        }
        $response = $next.SendAsync($request, $callback).GetAwaiter().GetResult()
        $capture.Response = $response
        [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
    }.GetNewClosure()
    $capturePipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncFactory]::new($captureStep).Create($Next)
    try {
        $response = $Recorder.SendAsync($Request, $Callback, $capturePipeline).GetAwaiter().GetResult()
        return [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
    }
    catch {
        $error = $_.Exception
        while ($null -ne $error.InnerException) { $error = $error.InnerException }
        if ($null -eq $capture.Response -or $error -isnot [System.IO.IOException] -or
                (($error.HResult -band 0xFFFF) -ne 1224 -and $error.Message -notlike '*user-mapped section open*')) {
            throw
        }
        $counterField = $Recorder.GetType().GetField('counter', [System.Reflection.BindingFlags]'Instance,NonPublic')
        if ($null -eq $counterField) { throw 'Could not identify the recorder request counter.' }
        $key = "$($Recorder.Description)+$($Recorder.Context)+$($Recorder.Scenario)+`$$($Request.Method.Method)+$($Request.RequestUri)+$($counterField.GetValue($Recorder))"
        for ($attempt = 0; $attempt -lt 20; $attempt++) {
            try {
                $Recorder.SaveMessage($key, $capture.Request, $capture.Response)
                return [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($capture.Response)
            }
            catch {
                $retryError = $_.Exception
                while ($null -ne $retryError.InnerException) { $retryError = $retryError.InnerException }
                if ($retryError -isnot [System.IO.IOException] -or
                        (($retryError.HResult -band 0xFFFF) -ne 1224 -and $retryError.Message -notlike '*user-mapped section open*') -or
                        $attempt -eq 19) {
                    throw
                }
                Start-Sleep -Milliseconds 250
            }
        }
    }
    finally {
        if ($null -ne $capture.Request) { $capture.Request.Dispose() }
    }
}

Describe 'Update-AzFileShare' {
    BeforeAll {
        $script:updateFixtureName = "$($env.fileShareName01)-update"
        $script:updateFixtureCreated = $false
        New-AzFileShare -ResourceName $updateFixtureName `
            -ResourceGroupName $env.resourceGroup `
            -SubscriptionId $env.SubscriptionId `
            -Location $env.location `
            -MediaTier "SSD" `
            -Protocol "NFS" `
            -ProvisionedStorageGiB 1024 `
            -ProvisionedIoPerSec 4024 `
            -ProvisionedThroughputMiBPerSec 228 `
            -Redundancy "Local" `
            -PublicNetworkAccess "Enabled" `
            -RootSquash "NoRootSquash" `
            -Tag @{"environment" = "test"; "purpose" = "testing"} `
            -ErrorAction Stop | Out-Null
        $script:updateFixtureCreated = $true
    }

    AfterAll {
        if ($updateFixtureCreated) {
            $recordingStep = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
                param($request, $callback, $next)
                Invoke-FileShareUpdateRecordingWithRetry -Recorder $Mock -Request $request -Callback $callback -Next $next
            }
            $teardownPipeline = if ($TestMode -eq 'playback') { @($Mock) } else { @($recordingStep) }
            Remove-AzFileShare -ResourceGroupName $env.resourceGroup -ResourceName $updateFixtureName `
                -SubscriptionId $env.SubscriptionId -Confirm:$false -ErrorAction Stop -HttpPipelinePrepend $teardownPipeline
        }
    }

    It 'UpdateExpanded' {
        {
            $config = Update-AzFileShare -ResourceGroupName $env.resourceGroup `
                                          -ResourceName $updateFixtureName `
                                          -Tag @{"updated" = "true"; "environment" = "production"}
            $config.Name | Should -Be $updateFixtureName
            $config.Tag["updated"] | Should -Be "true"
        } | Should -Not -Throw
    }

    It 'UpdateViaJsonString' {
        {
            $jsonString = @{
                tags = @{
                    updated = "jsonstring"
                    method = "jsonstring"
                }
            } | ConvertTo-Json -Depth 10
            
            $config = Update-AzFileShare -ResourceGroupName $env.resourceGroup `
                                          -ResourceName $updateFixtureName `
                                          -JsonString $jsonString
            $config.Name | Should -Be $updateFixtureName
            $config.Tag["updated"] | Should -Be "jsonstring"
        } | Should -Not -Throw
    }

    It 'UpdateViaJsonFilePath' {
        {
            $jsonFilePath = Join-Path $PSScriptRoot 'test-update.json'
            $jsonContent = @{
                tags = @{
                    updated = "jsonfile"
                    method = "jsonfile"
                }
            } | ConvertTo-Json -Depth 10
            try {
                Set-Content -Path $jsonFilePath -Value $jsonContent
                $config = Update-AzFileShare -ResourceGroupName $env.resourceGroup `
                                              -ResourceName $updateFixtureName `
                                              -JsonFilePath $jsonFilePath
                $config.Name | Should -Be $updateFixtureName
                $config.Tag["updated"] | Should -Be "jsonfile"
            }
            finally {
                Remove-Item -Path $jsonFilePath -Force
            }
        } | Should -Not -Throw
    }

    It 'UpdateViaIdentityExpanded' {
        {
            $fileShare = Get-AzFileShare -ResourceGroupName $env.resourceGroup -ResourceName $updateFixtureName
            $config = Update-AzFileShare -InputObject $fileShare `
                                          -Tag @{"updated" = "identity"; "method" = "identity"}
            $config.Name | Should -Be $updateFixtureName
            $config.Tag["updated"] | Should -Be "identity"
        } | Should -Not -Throw
    }
}

Describe 'Update-AzFileShare JSON request handling' {
    BeforeAll {
        $script:jsonPlayback = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PipelineMock]::new(
            (Join-Path $TestDrive 'unused-json.Recording.json')
        )
        $jsonPlayback.SetPlayback()
        $script:jsonParameters = @{
            SubscriptionId = '00000000-0000-0000-0000-000000000000'
            ResourceGroupName = 'test-rg'
            ResourceName = 'test-share'
            ErrorAction = 'Stop'
        }
        $script:jsonPipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
            param($request, $callback, $next)
            $request.Method.Method | Should -Be 'PATCH'
            $request.RequestUri.AbsolutePath | Should -Be '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/test-rg/providers/Microsoft.FileShares/fileShares/test-share'
            $body = $request.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            $body.tags.updated | Should -Be 'json'
            $body.identity.type | Should -Be 'SystemAssigned'
            $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::OK)
            $response.RequestMessage = $request
            $response.Content = [System.Net.Http.StringContent]::new('{"name":"test-share","tags":{"updated":"json"}}')
            [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
        }
    }

    It 'Preserves a JSON string as a PATCH request' {
        $result = Update-AzFileShare @jsonParameters -JsonString '{"tags":{"updated":"json"},"identity":{"type":"SystemAssigned"}}' -HttpPipelinePrepend @($jsonPlayback, $jsonPipeline)
        $result.Name | Should -Be 'test-share'
        $result.Tag['updated'] | Should -Be 'json'
    }

    It 'Reads a JSON file using a PowerShell provider path' {
        $path = 'TestDrive:\update.json'
        Set-Content -Path $path -Value '{"tags":{"updated":"json"},"identity":{"type":"SystemAssigned"}}'
        $result = Update-AzFileShare @jsonParameters -JsonFilePath $path -HttpPipelinePrepend @($jsonPlayback, $jsonPipeline)
        $result.Tag['updated'] | Should -Be 'json'
    }

    It 'Does not read a file or send a request with WhatIf' {
        Update-AzFileShare @jsonParameters -JsonFilePath 'TestDrive:\missing.json' -WhatIf -HttpPipelinePrepend @($jsonPlayback, {
            throw 'WhatIf must not send a request.'
        })
    }

    It 'Reports a missing JSON file' {
        {
            Update-AzFileShare @jsonParameters -JsonFilePath 'TestDrive:\missing.json' -HttpPipelinePrepend @($jsonPlayback, {
                throw 'A missing file must fail before sending a request.'
            })
        } | Should -Throw 'missing.json'
    }

    It 'Surfaces service validation errors' {
        {
            Update-AzFileShare @jsonParameters -JsonString '{}' -HttpPipelinePrepend @($jsonPlayback, {
                param($request, $callback, $next)
                $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::BadRequest)
                $response.RequestMessage = $request
                $response.Content = [System.Net.Http.StringContent]::new('{"error":{"code":"InvalidRequest","message":"The update body is invalid."}}')
                [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
            })
        } | Should -Throw 'The update body is invalid.'
    }

    It 'Supports a JSON update as a PowerShell job' {
        $job = Update-AzFileShare @jsonParameters -JsonString '{"tags":{"updated":"json"},"identity":{"type":"SystemAssigned"}}' -HttpPipelinePrepend @($jsonPlayback, $jsonPipeline) -AsJob
        try {
            $job | Wait-Job -Timeout 15 | Out-Null
            $job.State | Should -Be 'Completed'
            $result = $job | Receive-Job -ErrorAction Stop
            $result.Tag['updated'] | Should -Be 'json'
        }
        finally {
            $job | Remove-Job -Force
        }
    }

    It 'Returns the operation reference without polling with NoWait' {
        $pipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
            param($request, $callback, $next)
            $request.Method.Method | Should -Be 'PATCH'
            $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::Accepted)
            $response.RequestMessage = $request
            $response.Headers.Add('Location', 'https://management.azure.com/test-operation')
            $response.Content = [System.Net.Http.StringContent]::new('{}')
            [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
        }
        $result = Update-AzFileShare @jsonParameters -JsonString '{}' -NoWait -HttpPipelinePrepend @($jsonPlayback, $pipeline)
        $result.Target | Should -Be 'https://management.azure.com/test-operation'
    }

    It 'Completes an AsJob and NoWait update using <Variant> without polling' -TestCases @(
        @{Variant = 'JsonString'}
        @{Variant = 'JsonFilePath'}
    ) {
        param($Variant)
        $script:jsonRequestCount = 0
        $pipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
            param($request, $callback, $next)
            $script:jsonRequestCount++
            $request.Method.Method | Should -Be 'PATCH'
            $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::Accepted)
            $response.RequestMessage = $request
            $response.Headers.Add('Azure-AsyncOperation', 'https://management.azure.com/test-operation')
            $response.Content = [System.Net.Http.StringContent]::new('{}')
            [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
        }
        $parameters = $jsonParameters.Clone()
        if ($Variant -eq 'JsonString') {
            $parameters.JsonString = '{}'
        } else {
            $parameters.JsonFilePath = 'TestDrive:\job-update.json'
            Set-Content -Path $parameters.JsonFilePath -Value '{}'
        }
        $job = Update-AzFileShare @parameters -AsJob -NoWait -HttpPipelinePrepend @($jsonPlayback, $pipeline)
        try {
            $job | Wait-Job -Timeout 10 | Out-Null
            $job.State | Should -Be 'Completed'
            $result = $job | Receive-Job -ErrorAction Stop
            $result.Target | Should -Be 'https://management.azure.com/test-operation'
            $script:jsonRequestCount | Should -Be 1
        }
        finally {
            $job | Remove-Job -Force
        }
    }

    It 'Still cancels an in-progress job when Stop-Job is requested' {
        $script:jsonJobStarted = [System.Threading.ManualResetEventSlim]::new()
        $script:jsonJobToken = $null
        $pipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
            param($request, $callback, $next)
            $script:jsonJobToken = $callback.Token
            $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::Accepted)
            $response.RequestMessage = $request
            $response.Headers.Add('Azure-AsyncOperation', 'https://management.azure.com/test-operation')
            $response.Headers.RetryAfter = [System.Net.Http.Headers.RetryConditionHeaderValue]::new([TimeSpan]::FromSeconds(30))
            $response.Content = [System.Net.Http.StringContent]::new('{}')
            $script:jsonJobStarted.Set()
            [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
        }
        $job = Update-AzFileShare @jsonParameters -JsonString '{}' -AsJob -HttpPipelinePrepend @($jsonPlayback, $pipeline)
        try {
            $script:jsonJobStarted.Wait(10000) | Should -Be $true
            $job | Stop-Job
            $script:jsonJobToken.IsCancellationRequested | Should -Be $true
        }
        finally {
            $job | Remove-Job -Force
            $script:jsonJobStarted.Dispose()
        }
    }
}
