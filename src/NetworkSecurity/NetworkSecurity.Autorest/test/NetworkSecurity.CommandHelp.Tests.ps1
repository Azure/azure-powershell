Describe 'NetworkSecurity command help' {
    It 'keeps the complete finding command in the example code, not in the prompt' {
        $example = (Get-Help Get-AzNetworkSecurityNeuroShieldFinding -Examples).Examples.Example[-1]
        $example.Code | Should -Match '^Get-AzNetworkSecurityNeuroShieldFinding .* -FindingId \S+'
    }

    It 'explains the provider catalog and finding list scopes beyond their synopses' {
        foreach ($command in 'Get-AzNetworkSecurityOperation', 'Get-AzNetworkSecurityNeuroShieldFinding') {
            $help = Get-Help $command -Full
            ($help.Description.Text -join ' ').Trim() | Should -Not -Be $help.Synopsis.Trim()
        }
    }
}
