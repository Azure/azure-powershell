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

Describe 'Update-AzFileShare' {
    BeforeAll {
        # Always provision the fixture so recording and playback follow the same setup path.
        New-AzFileShare -ResourceName $env.fileShareName01 `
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
    }

    It 'UpdateExpanded' {
        {
            $config = Update-AzFileShare -ResourceGroupName $env.resourceGroup `
                                          -ResourceName $env.fileShareName01 `
                                          -Tag @{"updated" = "true"; "environment" = "production"}
            $config.Name | Should -Be $env.fileShareName01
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
                                          -ResourceName $env.fileShareName01 `
                                          -JsonString $jsonString
            $config.Name | Should -Be $env.fileShareName01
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
                                              -ResourceName $env.fileShareName01 `
                                              -JsonFilePath $jsonFilePath
                $config.Name | Should -Be $env.fileShareName01
                $config.Tag["updated"] | Should -Be "jsonfile"
            }
            finally {
                Remove-Item -Path $jsonFilePath -Force
            }
        } | Should -Not -Throw
    }

    It 'UpdateViaIdentityExpanded' {
        {
            $fileShare = Get-AzFileShare -ResourceGroupName $env.resourceGroup -ResourceName $env.fileShareName01
            $config = Update-AzFileShare -InputObject $fileShare `
                                          -Tag @{"updated" = "identity"; "method" = "identity"}
            $config.Name | Should -Be $env.fileShareName01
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
        $result = Update-AzFileShare @jsonParameters -JsonString '{"tags":{"updated":"json"},"identity":{"type":"SystemAssigned"}}' -HttpPipelinePrepend $jsonPipeline
        $result.Name | Should -Be 'test-share'
        $result.Tag['updated'] | Should -Be 'json'
    }

    It 'Reads a JSON file using a PowerShell provider path' {
        $path = 'TestDrive:\update.json'
        Set-Content -Path $path -Value '{"tags":{"updated":"json"},"identity":{"type":"SystemAssigned"}}'
        $result = Update-AzFileShare @jsonParameters -JsonFilePath $path -HttpPipelinePrepend $jsonPipeline
        $result.Tag['updated'] | Should -Be 'json'
    }

    It 'Does not read a file or send a request with WhatIf' {
        Update-AzFileShare @jsonParameters -JsonFilePath 'TestDrive:\missing.json' -WhatIf -HttpPipelinePrepend {
            throw 'WhatIf must not send a request.'
        }
    }

    It 'Reports a missing JSON file' {
        {
            Update-AzFileShare @jsonParameters -JsonFilePath 'TestDrive:\missing.json' -HttpPipelinePrepend {
                throw 'A missing file must fail before sending a request.'
            }
        } | Should -Throw 'missing.json'
    }

    It 'Surfaces service validation errors' {
        {
            Update-AzFileShare @jsonParameters -JsonString '{}' -HttpPipelinePrepend {
                param($request, $callback, $next)
                $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::BadRequest)
                $response.RequestMessage = $request
                $response.Content = [System.Net.Http.StringContent]::new('{"error":{"code":"InvalidRequest","message":"The update body is invalid."}}')
                [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
            }
        } | Should -Throw 'The update body is invalid.'
    }

    It 'Supports a JSON update as a PowerShell job' {
        $job = Update-AzFileShare @jsonParameters -JsonString '{"tags":{"updated":"json"},"identity":{"type":"SystemAssigned"}}' -HttpPipelinePrepend $jsonPipeline -AsJob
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
