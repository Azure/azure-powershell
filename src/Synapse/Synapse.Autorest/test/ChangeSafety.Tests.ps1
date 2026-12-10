Describe 'Synapse Kusto pool Change Safety forwarding' {
    InModuleScope Az.Synapse.custom {
        It 'preserves Change Safety while constructing the existing versioned database model' {
            $invokeNew = (Get-Command New-AzSynapseKustoPoolDatabase).ScriptBlock
            $script:writeParameters = $null
            Mock 'Az.Synapse.internal\New-AzSynapseKustoPoolDatabase' {
                param($Parameter, $AcquirePolicyToken, $ChangeReference)
                $script:writeParameters = @{} + $PSBoundParameters
            }

            & $invokeNew -DatabaseName database -KustoPoolName pool -WorkspaceName workspace `
                -ResourceGroupName rg -SubscriptionId '11111111-1111-1111-1111-111111111111' `
                -Kind ReadWrite -Location eastus -AcquirePolicyToken:$false `
                -ChangeReference 'change-reference' -Confirm:$false

            if (-not $script:writeParameters.ContainsKey('AcquirePolicyToken') -or
                $script:writeParameters.AcquirePolicyToken -or
                $script:writeParameters.ChangeReference -ne 'change-reference') {
                throw 'The database write lost the bound Change Safety values.'
            }
            if ($script:writeParameters.Parameter -isnot [Microsoft.Azure.PowerShell.Cmdlets.Synapse.Models.Api20210601Preview.ReadWriteDatabase] -or
                $script:writeParameters.Parameter.Kind -ne 'ReadWrite') {
                throw 'The database wrapper did not preserve the versioned model contract.'
            }
            Assert-MockCalled 'Az.Synapse.internal\New-AzSynapseKustoPoolDatabase' -Times 1 -Exactly -Scope It
        }
    }
}
