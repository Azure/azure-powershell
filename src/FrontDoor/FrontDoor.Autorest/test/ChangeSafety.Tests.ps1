Describe 'Front Door Change Safety forwarding' {
    InModuleScope Az.FrontDoor.custom {
        It 'keeps Change Safety on creation and out of the duplicate read' {
            # Preserve the custom body while mocking its same-named internal command.
            $invokeNew = (Get-Command New-AzFrontDoor).ScriptBlock
            $script:writeParameters = $null
            Mock Get-AzFrontDoor {}
            Mock 'Az.FrontDoor.internal\New-AzFrontDoor' {
                param($AcquirePolicyToken, $ChangeReference)
                $script:writeParameters = @{} + $PSBoundParameters
            }

            & $invokeNew -Name door -ResourceGroupName rg `
                -SubscriptionId '11111111-1111-1111-1111-111111111111' `
                -AcquirePolicyToken:$false -ChangeReference 'change-reference' -Confirm:$false

            if (-not $script:writeParameters.ContainsKey('AcquirePolicyToken') -or
                $script:writeParameters.AcquirePolicyToken -or
                $script:writeParameters.ChangeReference -ne 'change-reference') {
                throw 'The Front Door write lost the bound Change Safety values.'
            }
            Assert-MockCalled Get-AzFrontDoor -Times 1 -Exactly -Scope It
            Assert-MockCalled 'Az.FrontDoor.internal\New-AzFrontDoor' -Times 1 -Exactly -Scope It
        }
    }
}
