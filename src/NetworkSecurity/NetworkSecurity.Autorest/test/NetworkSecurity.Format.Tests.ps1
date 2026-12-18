Describe 'NeuroShield collection table views' {
    It 'shows operational properties for <model> instead of response metadata' -TestCases @(
        @{ Model = 'NeuroShieldResource'; Columns = 'ResponseMode', 'SeverityThreshold', 'ProvisioningState' }
        @{ Model = 'NeuroShieldProtectedResource'; Columns = 'TargetResourceId', 'AgentHealthLastSeenTime' }
        @{ Model = 'NeuroShieldFinding'; Columns = 'CveId', 'Severity', 'Status' }
        @{ Model = 'NeuroShieldMitigation'; Columns = 'Status', 'Rank', 'IsRollbackable' }
    ) {
        param($Model, $Columns)
        $typeName = "Microsoft.Azure.PowerShell.Cmdlets.NetworkSecurity.Models.$Model#Multiple"
        $view = Get-FormatData -TypeName $typeName
        $displayed = $view.FormatViewDefinition.Control.Rows.Columns.DisplayEntry.Value
        foreach ($column in $Columns) { $displayed | Should -Contain $column }
        $displayed | Should -Contain 'Name'
        ($displayed -match '^(ETag|SystemData)') | Should -BeNullOrEmpty
    }
}
