Describe 'NeuroShield parameter help' {
    It 'preserves word boundaries in <Command> -<Parameter> help' -TestCases @(
        @{ Command = 'New-AzNetworkSecurityNeuroShield'; Parameter = 'ResponseMode'; Text = 'create or update \(PUT\)' }
        @{ Command = 'New-AzNetworkSecurityNeuroShield'; Parameter = 'Description'; Text = 'in a full PUT request' }
        @{ Command = 'New-AzNetworkSecurityNeuroShieldProtectedResource'; Parameter = 'TargetIdentityPrincipalId'; Text = 'identity\.\s+A nonzero value' }
    ) {
        param($Command, $Parameter, $Text)
        ((Get-Help $Command -Parameter $Parameter).Description.Text -join ' ') | Should -Match $Text
    }
}
