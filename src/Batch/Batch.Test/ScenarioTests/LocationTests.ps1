# ----------------------------------------------------------------------------------
#
# Copyright Microsoft Corporation
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
# http://www.apache.org/licenses/LICENSE-2.0
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.
# ----------------------------------------------------------------------------------

<#
.SYNOPSIS
Tests querying for Batch service quotas for the subscription at the specified region
#>
function Test-GetLocationQuotas
{
    $location = Get-BatchAccountProviderLocation
    $quotas = Get-AzBatchLocationQuotas $location

    Assert-AreEqual $location $quotas.Location
    Assert-True { $quotas.AccountQuota -gt 0 }
}

<#
.SYNOPSIS
Tests querying for the virtual machine sizes that Batch supports in the account's region
#>
function Test-GetSupportedVirtualMachineSkus
{
    $context = New-Object Microsoft.Azure.Commands.Batch.Test.ScenarioTests.ScenarioTestContext

    # The sizes in the family of the size the scenario test pools use
    $location = (Get-AzBatchAccount -AccountName $context.AccountName -ResourceGroupName $context.ResourceGroupName).Location
    $familyName = "standardDDSv5Family"
    $skus = @(Get-AzBatchSupportedVirtualMachineSku -Location $location -Filter "familyName eq '$familyName'")
    foreach ($sku in $skus)
    {
        Assert-AreEqual $familyName $sku.FamilyName
    }

    $sku = $skus | Where-Object { $_.Name -eq "Standard_D2ds_v5" }
    Assert-NotNull $sku "Standard_D2ds_v5 isn't a supported size in $location"
    Assert-AreEqual "2" ($sku.Capabilities | Where-Object { $_.Name -eq "vCPUs" }).Value
}
