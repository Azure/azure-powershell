InModuleScope Az.Functions.custom {
    Describe 'Functions Change Safety forwarding' {
        BeforeEach {
            $script:writeParameters = $null
            Mock RegisterFunctionsTabCompleters {}
            Mock 'Az.Functions.internal\Get-AzWebAppApplicationSetting' { [pscustomobject]@{} }
            Mock ConvertWebAppApplicationSettingToHashtable { @{ Existing = 'original' } }
            Mock ContainsReservedFunctionAppSettingName { $false }
            Mock 'Az.Functions.internal\Set-AzWebAppApplicationSetting' {
                param($AcquirePolicyToken, $ChangeReference)
                $script:writeParameters = @{} + $PSBoundParameters
            }
        }

        It 'preserves explicit false and a reference on writes without binding them to either read' {
            Update-AzFunctionAppSetting -Name app -ResourceGroupName rg `
                -SubscriptionId '11111111-1111-1111-1111-111111111111' `
                -AppSetting @{ Custom = 'updated' } -AcquirePolicyToken:$false `
                -ChangeReference 'change-reference' -Confirm:$false

            if (-not $script:writeParameters.ContainsKey('AcquirePolicyToken') -or
                $script:writeParameters.AcquirePolicyToken -or
                $script:writeParameters.ChangeReference -ne 'change-reference') {
                throw 'The settings update did not preserve the bound Change Safety values.'
            }
            Assert-MockCalled 'Az.Functions.internal\Set-AzWebAppApplicationSetting' -Times 1 -Exactly -Scope It
            Assert-MockCalled 'Az.Functions.internal\Get-AzWebAppApplicationSetting' -Times 2 -Exactly -Scope It
        }

        It 'does not update settings under WhatIf' {
            Update-AzFunctionAppSetting -Name app -ResourceGroupName rg `
                -SubscriptionId '11111111-1111-1111-1111-111111111111' `
                -AppSetting @{ Custom = 'updated' } -AcquirePolicyToken `
                -ChangeReference 'change-reference' -WhatIf

            Assert-MockCalled 'Az.Functions.internal\Set-AzWebAppApplicationSetting' -Times 0 -Exactly -Scope It
        }

        It 'propagates an auxiliary Application Insights failure when a reference requests policy acquisition' {
            Mock 'Az.Functions.internal\New-AzAppInsights' { throw 'Policy acquisition denied' }

            $caught = $null
            try {
                CreateApplicationInsightsProject -ResourceName app -ResourceGroupName rg `
                    -Location eastus -AcquirePolicyToken:$false -ChangeReference 'change-reference'
            }
            catch {
                $caught = $_
            }

            if (-not $caught -or $caught.Exception.Message -notlike '*Policy acquisition denied*') {
                throw 'An auxiliary Change Safety failure was hidden.'
            }
            Assert-MockCalled 'Az.Functions.internal\New-AzAppInsights' -Times 1 -Exactly -Scope It
        }

        It 'retains optional Application Insights retries for an inactive reference <Reference>' -TestCases @(
            @{ Reference = $null }
            @{ Reference = '   ' }
        ) {
            param($Reference)
            Mock 'Az.Functions.internal\New-AzAppInsights' { throw 'Optional monitoring unavailable' }
            Mock Start-Sleep {}

            $project = CreateApplicationInsightsProject -ResourceName app -ResourceGroupName rg `
                -Location eastus -AcquirePolicyToken:$false -ChangeReference $Reference

            if ($null -ne $project) {
                throw 'An unsuccessful optional monitoring create returned a project.'
            }
            Assert-MockCalled 'Az.Functions.internal\New-AzAppInsights' -Times 3 -Exactly -Scope It
        }

        It 'forwards Change Safety values to an auxiliary Flex Consumption plan write' {
            Mock 'Az.Functions.internal\New-AzFunctionAppPlan' {
                param($AcquirePolicyToken, $ChangeReference)
                $script:writeParameters = @{} + $PSBoundParameters
            }

            $null = New-FlexConsumptionAppPlan -Name plan -ResourceGroupName rg `
                -Location eastus -AcquirePolicyToken:$false -ChangeReference 'change-reference'

            if (-not $script:writeParameters.ContainsKey('AcquirePolicyToken') -or
                $script:writeParameters.AcquirePolicyToken -or
                $script:writeParameters.ChangeReference -ne 'change-reference') {
                throw 'The auxiliary plan write lost the bound Change Safety values.'
            }
        }

        Context 'Flex Consumption auxiliary resources' {
            # Preserve the custom body while mocking its same-named internal command.
            $script:invokeNewFunctionApp = (Get-Command New-AzFunctionApp).ScriptBlock
            BeforeEach {
                $script:writeCalls = [System.Collections.Generic.List[hashtable]]::new()
                $script:flexParameters = @{
                    Name = 'app'
                    ResourceGroupName = 'rg'
                    SubscriptionId = '11111111-1111-1111-1111-111111111111'
                    StorageAccountName = 'storage'
                    FlexConsumptionLocation = 'eastus'
                    Runtime = 'dotnet-isolated'
                    RuntimeVersion = '8.0'
                    AcquirePolicyToken = $false
                    ChangeReference = 'change-reference'
                    Confirm = $false
                }
                Mock ValidateFunctionAppNameAvailability {}
                Mock Validate-FlexConsumptionLocation {}
                Mock Format-FlexConsumptionLocation { 'eastus' }
                Mock Validate-MaximumInstanceCount { 100 }
                Mock Validate-InstanceMemoryMB { 2048 }
                Mock New-PlanName { 'plan' }
                Mock Get-FlexFunctionAppRuntime {
                    [pscustomobject]@{
                        Version = '8.0'
                        Sku = @{
                            maximumInstanceCount = 100
                            instanceMemoryMB = 2048
                            functionAppConfigProperties = @{
                                runtime = @{ name = 'dotnet-isolated'; version = '8.0' }
                            }
                        }
                    }
                }
                Mock Get-StorageAccountInfo { @{ PrimaryEndpointBlob = 'https://storage.blob.core.windows.net/' } }
                Mock GetConnectionString { 'test-storage-connection' }
                Mock 'Az.Functions.internal\Get-AzBlobContainer' {}
                Mock 'Az.Functions.internal\New-AzFunctionAppPlan' {
                    param($AcquirePolicyToken, $ChangeReference)
                    $script:writeCalls.Add(@{} + $PSBoundParameters)
                    [pscustomobject]@{ Id = '/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Web/serverfarms/plan' }
                }
                Mock 'Az.Functions.internal\New-AzBlobContainer' {
                    param($AcquirePolicyToken, $ChangeReference)
                    $script:writeCalls.Add(@{} + $PSBoundParameters)
                    [Microsoft.Azure.PowerShell.Cmdlets.Functions.Models.BlobContainer]::new()
                }
                Mock 'Az.Functions.internal\New-AzAppInsights' {
                    param($AcquirePolicyToken, $ChangeReference)
                    $script:writeCalls.Add(@{} + $PSBoundParameters)
                    [pscustomobject]@{ Name = 'app'; ConnectionString = 'test-insights-connection' }
                }
                Mock 'Az.Functions.internal\New-AzFunctionApp' { throw 'Primary function creation failed' }
                Mock 'Az.Functions\Remove-AzFunctionAppPlan' {
                    param($AcquirePolicyToken, $ChangeReference)
                    $script:writeCalls.Add(@{} + $PSBoundParameters)
                }
                Mock 'Az.Functions.internal\Remove-AzBlobContainer' {
                    param($AcquirePolicyToken, $ChangeReference)
                    $script:writeCalls.Add(@{} + $PSBoundParameters)
                }
                Mock 'Az.Functions.internal\Remove-AzAppInsights' {
                    param($AcquirePolicyToken, $ChangeReference)
                    $script:writeCalls.Add(@{} + $PSBoundParameters)
                }
            }

            It 'forwards explicit false and the reference through all three auxiliary creates and rollbacks' {
                $caught = $null
                try {
                    & $script:invokeNewFunctionApp @script:flexParameters
                }
                catch {
                    $caught = $_
                }

                if (-not $caught -or $caught.Exception.Message -notlike '*Primary function creation failed*') {
                    throw "The primary failure was not preserved: $caught"
                }
                if ($script:writeCalls.Count -ne 6) {
                    throw "Expected three auxiliary creates and three rollbacks, received $($script:writeCalls.Count)."
                }
                foreach ($write in $script:writeCalls) {
                    if (-not $write.ContainsKey('AcquirePolicyToken') -or
                        $write.AcquirePolicyToken -or $write.ChangeReference -ne 'change-reference') {
                        throw 'An auxiliary create or rollback lost the bound Change Safety values.'
                    }
                }
                Assert-MockCalled 'Az.Functions\Remove-AzFunctionAppPlan' -Times 1 -Exactly -Scope It
                Assert-MockCalled 'Az.Functions.internal\Remove-AzBlobContainer' -Times 1 -Exactly -Scope It
                Assert-MockCalled 'Az.Functions.internal\Remove-AzAppInsights' -Times 1 -Exactly -Scope It
            }

            It 'does not create or roll back auxiliary resources under WhatIf' {
                & $script:invokeNewFunctionApp @script:flexParameters -WhatIf

                if ($script:writeCalls.Count -ne 0) {
                    throw 'WhatIf dispatched an auxiliary create or rollback.'
                }
                Assert-MockCalled 'Az.Functions.internal\New-AzFunctionApp' -Times 0 -Exactly -Scope It
            }
        }
    }
}
