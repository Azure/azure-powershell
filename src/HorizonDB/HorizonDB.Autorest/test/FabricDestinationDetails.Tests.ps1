Describe 'FabricDestinationDetails' {
    BeforeAll {
        Import-Module (Join-Path (Split-Path -Parent $PSScriptRoot) 'Az.HorizonDB.psd1') -ErrorAction Stop
    }

    It 'Round-trips the inherited protocol <Protocol>' -TestCases @(
        @{ Protocol = 'Native' }
        @{ Protocol = 'FutureProtocol' }
    ) {
        param($Protocol)

        $json = @{
            destinationType = 'Fabric'
            protocol = $Protocol
            workspaceId = 'test-workspace'
        } | ConvertTo-Json

        $destination = [Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.ChangeDataCaptureDestinationDetails]::FromJsonString($json)

        $destination | Should -BeOfType ([Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.FabricDestinationDetails])
        $destination.Protocol | Should -Be $Protocol

        $serialized = $destination.ToJsonString() | ConvertFrom-Json
        $serialized.destinationType | Should -Be 'Fabric'
        $serialized.protocol | Should -Be $Protocol
        $serialized.workspaceId | Should -Be 'test-workspace'
    }
}
