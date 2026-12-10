InModuleScope Az.HanaOnAzure.custom {
    Describe 'SAP monitor provider Change Safety forwarding' {
        # Preserve the custom body while mocking its same-named internal command.
        $script:invokeProvider = (Get-Command New-AzSapMonitorProviderInstance).ScriptBlock
        BeforeEach {
            $script:vaultWrite = $null
            $script:providerWrite = $null
            Mock Get-AzContext { [pscustomobject]@{ Tenant = @{ Id = '33333333-3333-3333-3333-333333333333' } } }
            Mock Get-AzSapMonitor { [pscustomobject]@{ ManagedResourceGroupName = 'sap-monitor-identity' } }
            Mock 'Az.HanaOnAzure.internal\Get-AzUserAssignedIdentity' {
                [pscustomobject]@{
                    PrincipalId = '44444444-4444-4444-4444-444444444444'
                    ClientId = '55555555-5555-5555-5555-555555555555'
                }
            }
            Mock 'Az.HanaOnAzure.internal\Set-AzVaultAccessPolicy' {
                param($AcquirePolicyToken, $ChangeReference, $SubscriptionId)
                $script:vaultWrite = @{} + $PSBoundParameters
            }
            Mock 'Az.HanaOnAzure.internal\New-AzSapMonitorProviderInstance' {
                param($AcquirePolicyToken, $ChangeReference, $SubscriptionId)
                $script:providerWrite = @{} + $PSBoundParameters
            }
            $script:providerParameters = @{
                Name = 'provider'
                ResourceGroupName = 'rg'
                SapMonitorName = 'monitor'
                SubscriptionId = '11111111-1111-1111-1111-111111111111'
                ProviderType = 'SapHana'
                HanaHostname = 'hana.example.test'
                HanaDatabaseName = 'SYSTEMDB'
                HanaDatabaseSqlPort = 30015
                HanaDatabaseUsername = 'user'
                HanaDatabasePasswordKeyVaultResourceId = '/subscriptions/22222222-2222-2222-2222-222222222222/resourceGroups/vault-rg/providers/Microsoft.KeyVault/vaults/vault'
                HanaDatabasePasswordSecretId = 'https://vault.vault.azure.net/secrets/password'
                AcquirePolicyToken = $false
                ChangeReference = 'change-reference'
                Confirm = $false
            }
        }

        It 'preserves Change Safety on both writes, isolates reads, and restores the original subscription' {
            & $script:invokeProvider @script:providerParameters

            foreach ($write in @($script:vaultWrite, $script:providerWrite)) {
                if (-not $write.ContainsKey('AcquirePolicyToken') -or
                    $write.AcquirePolicyToken -or $write.ChangeReference -ne 'change-reference') {
                    throw 'A write lost the bound Change Safety values.'
                }
            }
            if ($script:vaultWrite.SubscriptionId -ne '22222222-2222-2222-2222-222222222222' -or
                $script:providerWrite.SubscriptionId -ne '11111111-1111-1111-1111-111111111111') {
                throw 'The vault write or provider write used the wrong subscription.'
            }
            Assert-MockCalled Get-AzSapMonitor -Times 1 -Exactly -Scope It
            Assert-MockCalled 'Az.HanaOnAzure.internal\Get-AzUserAssignedIdentity' -Times 1 -Exactly -Scope It
        }

        It 'does not grant vault access or create a provider instance under WhatIf' {
            & $script:invokeProvider @script:providerParameters -WhatIf

            Assert-MockCalled 'Az.HanaOnAzure.internal\Set-AzVaultAccessPolicy' -Times 0 -Exactly -Scope It
            Assert-MockCalled 'Az.HanaOnAzure.internal\New-AzSapMonitorProviderInstance' -Times 0 -Exactly -Scope It
        }
    }
}
