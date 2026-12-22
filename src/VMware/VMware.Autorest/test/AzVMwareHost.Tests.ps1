$loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
if (-Not (Test-Path -Path $loadEnvPath)) {
    $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
}
. ($loadEnvPath)
$TestRecordingFile = Join-Path $PSScriptRoot 'AzVMwareHost.Recording.json'
$currentPath = $PSScriptRoot
while(-not $mockingPath) {
    $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
    $currentPath = Split-Path -Path $currentPath -Parent
}
. ($mockingPath | Select-Object -First 1).FullName

Describe 'AzVMwareHost' {
    It 'List' {
        {
            $result = Get-AzVMwareHost -ClusterName $env.rstr1 -PrivateCloudName $env.privateCloudName1 -ResourceGroupName $env.resourceGroup1
            $result | Should -Not -BeNullOrEmpty
            $result[0].Name | Should -Not -BeNullOrEmpty
        } | Should -Not -Throw
    }

    It 'Get' {
        {
            $result = Get-AzVMwareHost -ClusterName $env.rstr1 -Id "esx03-r52.1111111111111111111.westcentralus.prod.azure.com" -PrivateCloudName $env.privateCloudName1 -ResourceGroupName $env.resourceGroup1
            $result | Should -Not -BeNullOrEmpty
            $result.Name | Should -Be "esx03-r52.1111111111111111111.westcentralus.prod.azure.com"
        } | Should -Not -Throw
    }

    It 'UpdateExpanded' {
        {
            $license = New-AzVMwareWindowsServerLicenseObject
            $result = Update-AzVMwareHost -ClusterName $env.rstr1 -Id "esx03-r52.1111111111111111111.westcentralus.prod.azure.com" -PrivateCloudName $env.privateCloudName1 -ResourceGroupName $env.resourceGroup1 -License $license
            $result.Name | Should -Be "esx03-r52.1111111111111111111.westcentralus.prod.azure.com"
            $result.License.Count | Should -Be 1
            $result.License[0].Kind | Should -Be "WindowsServer"
        } | Should -Not -Throw
    }

    It 'ClearLicenses' {
        {
            # Capture the outgoing PATCH body ahead of the record/playback handler so the test verifies
            # that an empty license list is sent (clearing licenses) rather than omitted.
            $requestBodies = [System.Collections.Generic.List[string]]::new()
            $capture = {
                param($request, $callback, $next)
                if ($request.Method.Method -eq 'PATCH') {
                    $requestBodies.Add($request.Content.ReadAsStringAsync().GetAwaiter().GetResult())
                }
                return $next.SendAsync($request, $callback)
            }.GetNewClosure()
            # Steps are prepended in order, so the capture step goes last to run ahead of the record/playback handler.
            $pipeline = @($PSDefaultParameterValues['*:HttpPipelinePrepend'] | Where-Object { $_ }) + @($capture)
            $result = Update-AzVMwareHost -ClusterName $env.rstr1 -Id "esx03-r52.1111111111111111111.westcentralus.prod.azure.com" -PrivateCloudName $env.privateCloudName1 -ResourceGroupName $env.resourceGroup1 -License @() -HttpPipelinePrepend $pipeline
            $requestBodies.Count | Should -Be 1
            $requestBodies[0] | Should -Match '"licenses"\s*:\s*\[\s*\]'
            $result.Name | Should -Be "esx03-r52.1111111111111111111.westcentralus.prod.azure.com"
            $result.License | Should -BeNullOrEmpty
        } | Should -Not -Throw
    }
}