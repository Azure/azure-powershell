Describe 'Application Insights Change Safety forwarding' {
    InModuleScope Az.ApplicationInsights.custom {
        It 'preserves Change Safety on updates without binding it to the component read' {
            $script:writeParameters = $null
            Mock Get-AzApplicationInsights {
                [pscustomobject]@{ Location = 'eastus'; Kind = 'web' }
            }
            Mock 'Az.ApplicationInsights.internal\New-AzApplicationInsights' {
                param($AcquirePolicyToken, $ChangeReference)
                $script:writeParameters = @{} + $PSBoundParameters
            }

            Update-AzApplicationInsights -Name component -ResourceGroupName rg `
                -SubscriptionId '11111111-1111-1111-1111-111111111111' `
                -AcquirePolicyToken:$false -ChangeReference 'change-reference' -Confirm:$false

            if (-not $script:writeParameters.ContainsKey('AcquirePolicyToken') -or
                $script:writeParameters.AcquirePolicyToken -or
                $script:writeParameters.ChangeReference -ne 'change-reference') {
                throw 'The component update lost the bound Change Safety values.'
            }
            Assert-MockCalled Get-AzApplicationInsights -Times 1 -Exactly -Scope It
            Assert-MockCalled 'Az.ApplicationInsights.internal\New-AzApplicationInsights' -Times 1 -Exactly -Scope It
        }
    }
}
