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

function Test-AzureVMRedoProtection
{
    $resourceGroupName = "hiagarg"
    $vaultName = "hiagaVault"
    $targetVaultName = "hiagaVault2"
    $vmContainerSuffix = "hiaga-adhoc-vm"
    $policyName = "DefaultPolicy"

    try
    {
        # Step 1: Move protection from hiagaVault to hiagaVault2
        $vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
        $items = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID | Where-Object { $_.ContainerName.EndsWith($vmContainerSuffix) }
        $targetVault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $targetVaultName
        $policy = Get-AzRecoveryServicesBackupProtectionPolicy -Name $policyName -VaultId $targetVault.ID
        
	$redoJob = Redo-AzRecoveryServicesBackupProtection -Item $items[-1] -TargetVaultId $targetVault.ID -TargetPolicy $policy -VaultId $vault.ID -Force -Confirm:$false
	Assert-True { $redoJob.Status -eq "Completed" }

	# Step 2: Reverse - move protection back to hiagaVault
	$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $targetVaultName
	$targetVault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
	$policy = Get-AzRecoveryServicesBackupProtectionPolicy -Name $policyName -VaultId $targetVault.ID
	$items = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID | Where-Object { $_.ContainerName.EndsWith($vmContainerSuffix) }

	$redoJob = Redo-AzRecoveryServicesBackupProtection -Item $items[-1] -TargetVaultId $targetVault.ID -TargetPolicy $policy -VaultId $vault.ID -Force -Confirm:$false
	Assert-True { $redoJob.Status -eq "Completed" }
    }
    finally
    {
        # Optional cleanup if needed
    }
}

function Test-AzurePERestore
{
	$subId = "f2edfd5d-5496-4683-b94f-b3588c579009"
	$subName = "sriramsa-IaaSVmBackup Canary Subscription"
	$location = "eastus2euap"
	$resourceGroupName = "arpja"
	$vaultName = "arpja-pe-e2e-validation-vault"
	$vmName = "peval-ecy-win44"		
	$saName = "arpjapevalrestoresa"
	$targetVMName = "ps-diskaccess"
	$targetVNetName = "arpjavnet238"
	$targetVNetRG = "arpja"
	$targetSubnetName = "default"
	$recoveryPointId = "252905611419763" # latest recovery point
	$targetDiskAccessId = "/subscriptions/f2edfd5d-5496-4683-b94f-b3588c579009/resourceGroups/arpja/providers/Microsoft.Compute/diskAccesses/arpja-peval-restore-da"

	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM `
			-VaultId $vault.ID | Where-Object { $_.Name -match $vmName }

		$rp = Get-AzRecoveryServicesBackupRecoveryPoint -Item $item[0] -VaultId $vault.ID -RecoveryPointId $recoveryPointId
		
		$diskAccessRestoreJob = Restore-AzRecoveryServicesBackupItem -VaultLocation $vault.Location -RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $vault.ResourceGroupName -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetVNetRG -TargetSubnetName $targetSubnetName -VaultId $vault.Id -DiskAccessOption EnablePrivateAccessForAllDisks -TargetDiskAccessId $targetDiskAccessId | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID
		
		Assert-True { $diskAccessRestoreJob.Status -eq "Completed" }
	}
	finally
	{
		Delete-VM $resourceGroupName $targetVMName
	}
}

function Test-AzureVaultSoftDelete
{	
	$resourceGroupName = "hiagarg"
	$vaultName = "hiagaSecurityVault"
	$location = "eastus2euap"
	$tag= @{"MABUsed"="Yes";"Owner"="hiaga";"Purpose"="Testing";"DeleteBy"="01-2099"}
	
	try
	{			
		# new vault
		$vault = New-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -Location $location -Tag $tag
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName
		Assert-True {  $vault -ne $null }
		
		# Disable soft delete - should throw exception as it's no longer allowed
		Assert-ThrowsContains { Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState Disable } `
		"Operation returned an invalid status code 'BadRequest'"
	}
	finally
	{
		# remove vault
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName		
		Remove-AzRecoveryServicesVault -Vault $vault
	}
}

function Test-AzureVaultPublicNetworkAccess
{	
	$resourceGroupName = "hiagaCZR-rg"
	$vaultName = "hiagaPNAVault"
	$location = "eastus2euap"
	$tag= @{"MABUsed"="Yes";"Owner"="hiaga";"Purpose"="Testing";"DeleteBy"="01-2099"}
	
	try
	{			
		# new vault
		# Public Network Access is by default enabled for this vault and can be updated using Update-AzRecoveryServicesVault cmdlet
		$vault = New-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -Location $location -Tag $tag
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName
		
		Assert-True {  $vault.Properties.PublicNetworkAccess -eq "Enabled"}
		
		$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName -PublicNetworkAccess "Disabled"
		Assert-True {  $vault.Properties.PublicNetworkAccess -eq "Disabled"}
	}
	finally
	{
		# remove vault
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName		
		Remove-AzRecoveryServicesVault -Vault $vault
	}
}

function Test-AzureVaultSourceScan
{
	$resourceGroupName = "hiagaCZR-rg"
	$vaultName = "hiagaSourceScanVault"
	$location = "eastus2euap"
	$tag= @{"MABUsed"="Yes";"Owner"="hiaga";"Purpose"="Testing";"DeleteBy"="01-2099"}

	try
	{
		# new vault
		$vault = New-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -Location $location -Tag $tag
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

		# Enable Source Scan. The service manages the operation identity.
		$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName -SourceScanState Enabled
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

		Assert-True { $vault.Properties.SourceScanConfiguration.State -eq "Enabled" }

		# Disable Source Scan
		$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName -SourceScanState Disabled
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

		Assert-True { $vault.Properties.SourceScanConfiguration.State -eq "Disabled" }
	}
	finally
	{
		# remove vault
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		Remove-AzRecoveryServicesVault -Vault $vault
	}
}

function Test-AzureVMSourceScan
{
	$resourceGroupName = "hiagarg"
	$vaultName = "hiaga-adhoc-vault"

	$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
	$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
	Assert-True { $item.Count -gt 0 }
	$targetItem = $item[0]

	# Enable Source Scan. The service manages the operation identity.
	$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName -SourceScanState Enabled
	$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

	Assert-True { $vault.Properties.SourceScanConfiguration.State -eq "Enabled" }
	Start-TestSleep -Seconds 10

	$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
	$targetItem = $item | Where-Object { $_.Name -eq $targetItem.Name } | Select-Object -First 1
	Assert-NotNull $targetItem

	# If source scan is already configured on the selected item, disable first so the test can
	# validate both disable and enable transitions deterministically.
	if ($targetItem.SourceSideScanStatus -eq "Configured")
	{
		$result = Set-AzRecoveryServicesBackupItemSourceScanConfiguration -Item $targetItem -State Disabled -VaultId $vault.ID -Force
		Assert-Null $result

		$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
		$targetItem = $item | Where-Object { $_.Name -eq $targetItem.Name } | Select-Object -First 1
		Assert-NotNull $targetItem
		Assert-True { $targetItem.SourceSideScanStatus -eq "NotConfigured" }
	}

	# Enable Source Scan for the item
	$result = Set-AzRecoveryServicesBackupItemSourceScanConfiguration -Item $targetItem -State Enabled -VaultId $vault.ID -Force
	Assert-Null $result

	$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
	$targetItem = $item | Where-Object { $_.Name -eq $targetItem.Name } | Select-Object -First 1
	Assert-NotNull $targetItem
	Assert-NotNull $targetItem.PSObject.Properties["SourceSideScanStatus"]
	Assert-NotNull $targetItem.PSObject.Properties["SourceSideScanSummary"]
	Assert-True { $targetItem.SourceSideScanStatus -eq "Configured" }
	Assert-NotNull $targetItem.SourceSideScanSummary

	# Disable Source Scan for the item
	$targetItem = Set-AzRecoveryServicesBackupItemSourceScanConfiguration -Item $targetItem -State Disabled -VaultId $vault.ID -Force -PassThru
	Assert-NotNull $targetItem
	Assert-True { $targetItem.SourceSideScanStatus -eq "NotConfigured" }

	$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
	$targetItem = $item | Where-Object { $_.Name -eq $targetItem.Name } | Select-Object -First 1
	Assert-NotNull $targetItem
	Assert-NotNull $targetItem.PSObject.Properties["SourceSideScanStatus"]
	Assert-NotNull $targetItem.PSObject.Properties["SourceSideScanSummary"]
	Assert-True { $targetItem.SourceSideScanStatus -eq "NotConfigured" }

	# Disable Source Scan
	$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName -SourceScanState Disabled
	$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

	Assert-True { $vault.Properties.SourceScanConfiguration.State -eq "Disabled" }
}

function Test-AzureVMSourceScanRecoveryPoints
{
	$resourceGroupName = "hiagarg"
	$vaultName = "hiaga-adhoc-vault"
	$targetVmFriendlyName = "pstest-ccy-vm"

	$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName

	# Vault is expected to have Source Scan already enabled in the test environment.
	Assert-True { $vault.Properties.SourceScanConfiguration.State -eq "Enabled" }

	$namedContainers = @(Get-AzRecoveryServicesBackupContainer -ContainerType "AzureVM" -FriendlyName $targetVmFriendlyName -VaultId $vault.ID)
	Assert-AreEqual $namedContainers.Count 1
	$namedContainer = $namedContainers[0]
	Write-Host ("namedContainer Name: {0}; FriendlyName: {1}; ContainerType: {2}" -f $namedContainer.Name, $namedContainer.FriendlyName, $namedContainer.ContainerType)

	$targetItems = @(Get-AzRecoveryServicesBackupItem -Container $namedContainer -WorkloadType "AzureVM" -VaultId $vault.ID -DeleteState NotDeleted)
	Assert-AreEqual $targetItems.Count 1
	$targetItem = $targetItems[0]
	Write-Host ("targetItem Name: {0}; FriendlyName: {1}; WorkloadType: {2}; SourceSideScanStatus: {3}" -f $targetItem.Name, $targetItem.FriendlyName, $targetItem.WorkloadType, $targetItem.SourceSideScanStatus)

	Assert-True { $targetItem.SourceSideScanStatus -eq "Configured" }
	Assert-NotNull $targetItem.LastBackupTime
	$anchor = $targetItem.LastBackupTime.ToUniversalTime()
	$selectedRecoveryPoint = Get-AzRecoveryServicesBackupRecoveryPoint -Item $targetItem -VaultId $vault.ID `
		-StartDate $anchor.AddDays(-30) -EndDate $anchor.AddDays(1) |
		Sort-Object RecoveryPointTime -Descending |
		Select-Object -First 1
	Assert-NotNull $selectedRecoveryPoint

	$recoveryPoints = @(Get-AzRecoveryServicesBackupRecoveryPoint `
		-Item $targetItem `
		-VaultId $vault.ID `
		-RecoveryPointId $selectedRecoveryPoint.RecoveryPointId)
	Assert-True { $recoveryPoints.Count -gt 0 }
	Assert-NotNull $recoveryPoints[0].PSObject.Properties["ThreatStatus"]
	Assert-NotNull $recoveryPoints[0].PSObject.Properties["ThreatInfo"]
	Assert-NotNull $recoveryPoints[0].ThreatStatus
}

function Test-AzureVaultImmutability
{	
	$resourceGroupName = "hiagaCZR-rg"
	$vaultName = "hiagaImmutableVault3"
	$location = "eastus2euap"
	$tag= @{"MABUsed"="Yes";"Owner"="hiaga";"Purpose"="Testing";"DeleteBy"="01-2099"}

	$suspendVaultName = "hiaga-adhoc-vault"
	$suspendResourceGroupName = "hiagarg"

	try
	{			
		# new vault		
		$vault = New-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -Location $location -Tag $tag -ImmutabilityState "Disabled"
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName
		
		Assert-True { $vault.Properties.ImmutabilitySettings.ImmutabilityState -eq "Disabled"}

		Assert-ThrowsContains { $vault = Update-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -ImmutabilityState Locked } `
		"Immutability can only be locked when it is Unlocked(Enabled)";

		$vault = Update-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -ImmutabilityState "Unlocked"
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

		Assert-True { $vault.Properties.ImmutabilitySettings.ImmutabilityState -eq "Unlocked"}

		# get suspend vault
		$suspendVault = Update-AzRecoveryServicesVault -Name $suspendVaultName -ResourceGroupName $suspendResourceGroupName -ImmutabilityState "Unlocked"
		$suspendVault = Get-AzRecoveryServicesVault -Name $suspendVaultName -ResourceGroupName $suspendResourceGroupName
		
		$item = Get-AzRecoveryServicesBackupItem -VaultId $suspendVault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
		Assert-True { $item[0].ProtectionState -eq  "Protected" }

		# suspend backup 
		Disable-AzRecoveryServicesBackupProtection -Item $item[0] -RetainRecoveryPointsAsPerPolicy -VaultId $suspendVault.ID -Force
		$item = Get-AzRecoveryServicesBackupItem -VaultId $suspendVault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
		Assert-True { $item[0].ProtectionState -eq "BackupsSuspended" }

		# resume backup 
		$pol = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $suspendVault.ID -Name "DefaultPolicy"
		Enable-AzRecoveryServicesBackupProtection -Item $item[0] -Policy $pol -VaultId $suspendVault.ID

		$item = Get-AzRecoveryServicesBackupItem -VaultId $suspendVault.ID -BackupManagementType AzureVM -WorkloadType AzureVM
		Assert-True { $item[0].ProtectionState -eq  "Protected" }
	}
	finally
	{
		# revert immutability
		$suspendVault = Update-AzRecoveryServicesVault -Name $suspendVaultName -ResourceGroupName $suspendResourceGroupName -ImmutabilityState "Disabled"

		# remove new vault
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		Remove-AzRecoveryServicesVault -Vault $vault
	}
}

function Test-AzureVMCRRWithDES
{
	$resourceGroupName = "hiagarg"
	$vaultName = "hiagaCRRDES-testvault"
	$saName = "hiagawestussa"
	$desId = "/subscriptions/38304e13-357e-405e-9e9a-220351dcce8c/resourceGroups/hiagarg/providers/Microsoft.Compute/diskEncryptionSets/hiagaDES-wus"
	$restoredDiskName = "hiagacrrdesvm"
	$recoveryPointId = "923327220026724684" # latest vaultStandard recovery point

	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName  
		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType "AzureVM" -WorkloadType "AzureVM" -VaultId $vault.ID   

		$rp = Get-AzRecoveryServicesBackupRecoveryPoint -Item $item[0] -VaultId $vault.ID  -RecoveryPointId $recoveryPointId

		$crrDESJob = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location -RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $resourceGroupName -TargetResourceGroupName $resourceGroupName -RestoreToSecondaryRegion -DiskEncryptionSetId $desId

		$crrDESJob | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID
		
		# get job
		$crrDESJob = Get-AzRecoveryServicesBackupJob -VaultId $vault.ID  | where { $_.Operation -eq "CrossRegionRestore"  }
		Assert-True { $crrDESJob[0].Status -eq "Completed" }
	}
	finally
	{
		# remove disk
		Delete-AllDisks $resourceGroupName $restoredDiskName
	}
}

function Test-AzureCrossZonalRestore
{
	$location = "eastus"
	$resourceGroupName = "hiagarg"
	$vaultName = "hiaga-zrs-vault"
	$vmName = "VM;iaasvmcontainerv2;hiagarg;hiagaNZP"
	$saName = "hiagaeussa"
	$targetVMName = "czr-pstest-vm"
	$targetVNetName = "hiagaNZPVNet"
	$targetVNetRG = "hiagarg"
	$targetSubnetName = "custom"
	$recoveryPointId = "168844254575899" # latest vaultStandard recovery point
	$snapshotRecoveryPointId = "171735978591866" # latest Snapshot (older than 4 hrs) recovery point
	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM `
			-VaultId $vault.ID -Name $vmName

		$rp = Get-AzRecoveryServicesBackupRecoveryPoint -Item $item[0] -VaultId $vault.ID -RecoveryPointId $recoveryPointId
		
		$restoreJobCZR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $vault.ResourceGroupName -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetVNetRG -TargetSubnetName $targetSubnetName -TargetZoneNumber 2 
		
		$restoreJobCZR = $restoreJobCZR | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID
		
		Assert-True { $restoreJobCZR.Status -match "Completed" } # later change to -eq

		# Snapshot CZR
		# $rp = Get-AzRecoveryServicesBackupRecoveryPoint -Item $item[0] -VaultId $vault.ID  -RecoveryPointId $recoveryPointId
		
		# $restoreJobCZR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location -RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $vault.ResourceGroupName -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetVNetRG -TargetSubnetName $targetSubnetName -TargetZoneNumber 2 | Wait-#AzRecoveryServicesBackupJob -VaultId $vault.ID
		
		#Assert-True { $restoreJobCZR.Status -eq "Completed" }
	}
	finally
	{
		Delete-VM $resourceGroupName $targetVMName
	}
}

function Test-AzureCrossZonalRestoreToNoZone
{
	$location = "eastus2euap"
	$resourceGroupName = "sgholapCZRTesting"
	$vaultName = "sgholapZRSTestingVault"
	$vmName = "CZRTtestingVM"
	$saName = "sgholapecysa"
	$targetVMName = "CZRTtestingNoZoneVM"
	$targetVNetName = "CZRTtestingVM-vnet"
	$targetVNetRG = "sgholapCZRTesting"
	$targetSubnetName = "default"
	$owner = "sgholap"
	$subscriptionId = "f2edfd5d-5496-4683-b94f-b3588c579009"
	$recoveryPointId = "654837130230650"
	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		$namedContainer = Get-AzRecoveryServicesBackupContainer  -ContainerType "AzureVM" -FriendlyName $vmName -VaultId $vault.ID
		$backupitem = Get-AzRecoveryServicesBackupItem -Container $namedContainer  -WorkloadType "AzureVM" -VaultId $vault.ID
		$rp = Get-AzRecoveryServicesBackupRecoveryPoint -Item $backupitem -VaultId $vault.ID -RecoveryPointId $recoveryPointId
		$restoreJobCZR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $vault.ResourceGroupName -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetVNetRG -TargetSubnetName $targetSubnetName -TargetZoneNumber 0 
		
		$restoreJobCZR = $restoreJobCZR | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJobCZR.Status -eq "Completed" }
	}
	finally
	{
		Delete-VM $resourceGroupName $targetVMName
	}
}

function Test-AzureMonitorAlerts
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg" # "vijami-alertrg"  
	$vaultName1 = "Backupalerts-pstest-vault1"
	$vaultName2 = "Backupalerts-pstest-vault2"

	try
	{	
		# create a vault without Alert settings
		$tag= @{"MABUsed"="Yes";"Owner"="hiaga";"Purpose"="Testing";"DeleteBy"="06-2099"}
		$vault1 = New-AzRecoveryServicesVault -Name $vaultName1 -ResourceGroupName $resourceGroupName -Location "centraluseuap" -Tag $tag
		
		Assert-True { $vault1.Properties.AlertSettings -eq $null }

		# create a vault with Alert settings 
		$vault2 = New-AzRecoveryServicesVault -Name $vaultName2 -ResourceGroupName $resourceGroupName -Location "centraluseuap" `
			-DisableAzureMonitorAlertsForJobFailure $false `
            -DisableAzureMonitorAlertsForAllReplicationIssue $false `
            -DisableAzureMonitorAlertsForAllFailoverIssue $true `
            -DisableEmailNotificationsForSiteRecovery $false `
			-DisableClassicAlerts $true
		
		Assert-True { $vault2.Properties.AlertSettings -ne $null }
		Assert-True { $vault2.Properties.AlertSettings.AzureMonitorAlertsForAllJobFailure -eq "Enabled" }
		Assert-True { $vault2.Properties.AlertSettings.ClassicAlertsForCriticalOperations -eq "Disabled" }

		$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName  -Name $vaultName1 `
			-DisableAzureMonitorAlertsForJobFailure $false `
			-DisableAzureMonitorAlertsForAllReplicationIssue $false `
			-DisableAzureMonitorAlertsForAllFailoverIssue $false `
			-DisableEmailNotificationsForSiteRecovery $false `
			-DisableClassicAlerts $false

		# update alert settings 
		$vault1 = Update-AzRecoveryServicesVault -Name $vaultName1 -ResourceGroupName $resourceGroupName `
			-DisableAzureMonitorAlertsForJobFailure $false `
			-DisableClassicAlerts $true

		Assert-True { $vault1.Properties.AlertSettings -ne $null }
		Assert-True { $vault1.Properties.AlertSettings.AzureMonitorAlertsForAllJobFailure -eq "Enabled" }
		Assert-True { $vault1.Properties.AlertSettings.ClassicAlertsForCriticalOperations -eq "Disabled" }
		
		$vault2 = Update-AzRecoveryServicesVault -Name $vaultName2 -ResourceGroupName $resourceGroupName `
			-DisableAzureMonitorAlertsForJobFailure $true `
			-DisableClassicAlerts $false

		Assert-True { $vault2.Properties.AlertSettings -ne $null }
		Assert-True { $vault2.Properties.AlertSettings.AzureMonitorAlertsForAllJobFailure -eq "Disabled" }
		Assert-True { $vault2.Properties.AlertSettings.ClassicAlertsForCriticalOperations -eq "Enabled" }

	}
	finally
	{
		# Cleanup
		if ($null -ne $vault1)
		{
			try { Remove-AzRecoveryServicesVault -Vault $vault1 } catch { Write-Warning $_.Exception.Message }
		}

		if ($null -ne $vault2)
		{
			try { Remove-AzRecoveryServicesVault -Vault $vault2 } catch { Write-Warning $_.Exception.Message }
		}
	}
}

function Test-AzureVMMUA
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg"
	$vaultName = "mua-pstest-vault2"
	$vmName = "VM;iaasvmcontainerv2;hiagarg;hiaganevm4"
	$vmFriendlyName = "hiaganevm4"
	# $resGuardId = "/subscriptions/38304e13-357e-405e-9e9a-220351dcce8c/resourceGroups/iaasvm-pstest-rg/providers/Microsoft.DataProtection/resourceGuards/mua-pstest-rguard"
	# /subscriptions/063bf7bc-e4dc-4cde-8840-8416fbd7921e/resourcegroups/amchandnPERG/providers/Microsoft.DataProtection/resourceGuards/HiagaPSTest1
	$resGuardId = "/subscriptions/38304e13-357e-405e-9e9a-220351dcce8c/resourceGroups/hiagarg/providers/Microsoft.DataProtection/ResourceGuards/test1-rGuard" 	
	$lowerRetentionPolicy = "mua-vm-lowerDailyRet"
	
	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		if ($vault.Properties.ImmutabilitySettings.ImmutabilityState -ne "Disabled")
		{
			$vault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName -ImmutabilityState Disabled
		}

		# Enable protection on hiaganewVM2 with default policy 
		$pol = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name "DefaultPolicy"

		$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM | Where-Object { $_.Name -match $vmFriendlyName }
		if ($item -eq $null)
		{
			$item = Enable-AzRecoveryServicesBackupProtection -Policy $pol -ResourceGroupName $resourceGroupName -Name $vmFriendlyName -VaultId $vault.ID
		}
		else
		{
			if ($item.ProtectionState -eq "ProtectionStopped")
			{
				Undo-AzRecoveryServicesBackupItemDeletion -Item $item -VaultId $vault.ID -Force
				$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM | Where-Object { $_.Name -match $vmFriendlyName }
			}

			if ($item.ProtectionState -ne "Protected" -and $item.ProtectionState -ne "IRPending")
			{
				$enable = Enable-AzRecoveryServicesBackupProtection -Item $item -Policy $pol -VaultId $vault.ID
			}

			$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM | Where-Object { $_.Name -match $vmFriendlyName }
			Assert-True { $item.ProtectionState -eq "Protected" -or $item.ProtectionState -eq "IRPending"}
		}
		

		# create resource guard mapping 
		$resGuardMapping = Set-AzRecoveryServicesResourceGuardMapping -ResourceGuardId $resGuardId -VaultId $vault.ID
		$mapping = Get-AzRecoveryServicesResourceGuardMapping -VaultId $vault.ID
		Assert-True { $mapping.name -eq "VaultProxy" }  

		# modify policy
		# modify policy with reduce retention count 
		$pol = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name $lowerRetentionPolicy
		$pol.RetentionPolicy.DailySchedule.DurationCountInDays = $pol.RetentionPolicy.DailySchedule.DurationCountInDays - 1
		Set-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Policy $pol -RetentionPolicy $pol.RetentionPolicy

		# modify policy with increase retention count 
		$pol = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name $lowerRetentionPolicy
		$pol.RetentionPolicy.DailySchedule.DurationCountInDays = $pol.RetentionPolicy.DailySchedule.DurationCountInDays + 2
		Set-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Policy $pol -RetentionPolicy $pol.RetentionPolicy

		# modify protection 
		$pol = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name $lowerRetentionPolicy
		$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM | Where-Object { $_.Name -match $vmFriendlyName }

		# modify protection with lower retention policy 
		Enable-AzRecoveryServicesBackupProtection -Item $item  -Policy $pol -VaultId $vault.ID 

		# modify protection with regular policy 
		$pol = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name "DefaultPolicy"
		$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM | Where-Object { $_.Name -match $vmFriendlyName }
		Enable-AzRecoveryServicesBackupProtection -Item $item -Policy $pol -VaultId $vault.ID

		# Start Suspend Backup scenario with MUA
		$updateVault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vault.Name -ImmutabilityState Unlocked
		Assert-True { $updateVault.Properties.ImmutabilitySettings.ImmutabilityState -eq "Unlocked" }

		# Immutability needs to be enabled for suspend backup
		$disableJob = Disable-AzRecoveryServicesBackupProtection -Item $item -VaultId $vault.ID -Force -RetainRecoveryPointsAsPerPolicy		
		$item = Get-AzRecoveryServicesBackupItem -VaultId $vault.ID -BackupManagementType AzureVM -WorkloadType AzureVM | Where-Object { $_.Name -match $vmFriendlyName }
		Assert-True { $disableJob.Status -eq "Completed" }
		Assert-True { $item.ProtectionState -eq "BackupsSuspended" }

		$enable = Enable-AzRecoveryServicesBackupProtection -Item $item -Policy $pol -VaultId $vault.ID

		$updateVault = Update-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vault.Name -ImmutabilityState Disabled
		Assert-True { $updateVault.Properties.ImmutabilitySettings.ImmutabilityState -eq "Disabled" }
	}
	finally
	{		
		# disable softDelete 
		# Set-AzRecoveryServicesVaultProperty -SoftDeleteFeatureState Disable -VaultId $vault.ID

		#disable protection with RemoveRecoveryPoints
		Disable-AzRecoveryServicesBackupProtection -Item $item -RemoveRecoveryPoints -VaultId $vault.ID -Force

		# remove mapping 
		Remove-AzRecoveryServicesResourceGuardMapping -VaultId $vault.ID

		# enable soft delete 
		# Set-AzRecoveryServicesVaultProperty -SoftDeleteFeatureState Enable -VaultId $vault.ID
	}
}

function Test-AzureManagedVMRestore
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg"
	$vaultName = "hiaga-adhoc-vault" #"hiagaVault"
	$vmName = "VM;iaasvmcontainerv2;hiagarg;pstest-ccy-vm2" # hiagavm"
	$saName = "hiagasa"
	$targetVMName = "alr-pstest-vm"
	$targetVNetName = "hiagarg-vnet"
	$targetVNetRG = "hiagarg"
	$targetSubnetName = "default"

	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM `
			-VaultId $vault.ID -Name $vmName

		$backupJob = Backup-Item $vault $item[0]
		$backupStartTime = $backupJob.StartTime.AddMinutes(-1);
		$backupEndTime = $backupJob.EndTime.AddMinutes(1);
		
		$rp = Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-StartDate $backupStartTime `
			-EndDate $backupEndTime `
			-Item $item[0]; 		

		$restoreJobALR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $vault.ResourceGroupName -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetVNetRG -TargetSubnetName $targetSubnetName | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID
		
		Assert-True { $restoreJobALR.Status -eq "Completed" }

		$restoreJobOLR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJobOLR.Status -eq "Completed" }  
	}
	finally
	{
		Delete-VM $resourceGroupName $targetVMName
	}
}

function Test-AzureRSVaultCMK
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg"
	$vaultName = "cmk-pstest-vault"
	$keyVault = "cmk-pstest-keyvault"
	$encryptionKeyId = "https://cmk-pstest-keyvault.vault.azure.net/keys/cmk-pstest-key/5569d5a163ee474cad2da4ac334af9d7"
	$encryptionKeyId2 = "https://oss-pstest-keyvault.vault.azure.net/keys/cmk-pstest-key2"

	try
	{	
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName

		# error scenario
		Assert-ThrowsContains { Set-AzRecoveryServicesVaultProperty -EncryptionKeyId $encryptionKeyId2 -VaultId $vault.ID -InfrastructureEncryption -UseSystemAssignedIdentity $false } `
		"Please input a valid UserAssignedIdentity";	

		# set and verify - CMK encryption property to UAI 
		Set-AzRecoveryServicesVaultProperty -EncryptionKeyId $encryptionKeyId2 -VaultId $vault.ID -InfrastructureEncryption -UseSystemAssignedIdentity $false  -UserAssignedIdentity $vault.Identity.UserAssignedIdentities.Keys[0]
		$prop = Get-AzRecoveryServicesVaultProperty -VaultId $vault.ID
		Assert-True { $prop.encryptionProperties.UserAssignedIdentity -eq $vault.Identity.UserAssignedIdentities.Keys[0] }

		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		Assert-True { $vault.Properties.EncryptionProperty.KekIdentity.UserAssignedIdentity -eq $vault.Identity.UserAssignedIdentities.Keys[0] }
		Assert-True { $vault.Properties.EncryptionProperty.KeyVaultProperties.KeyUri -eq $encryptionKeyId2 }

		Start-TestSleep -Seconds 10

		# set and verify - CMK encryption property to system identity 	
		Set-AzRecoveryServicesVaultProperty -EncryptionKeyId $encryptionKeyId -VaultId $vault.ID -UseSystemAssignedIdentity $true
		$prop = Get-AzRecoveryServicesVaultProperty -VaultId $vault.ID
		Assert-True { $prop.encryptionProperties.UseSystemAssignedIdentity }
	}
	finally
	{
		# no Cleanup		
	}
}

function Test-AzureVMRestoreWithMSI
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg"
	$vaultName = "hiagaVault"
	$vmName = "VM;iaasvmcontainerv2;hiagarg;hiaga-adhoc-vm"
	$saName = "hiagasa"

	try
	{
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM `
			-VaultId $vault.ID -Name $vmName

		$backupJob = Backup-Item $vault $item
		$backupStartTime = $backupJob.StartTime.AddMinutes(-1);
		$backupEndTime = $backupJob.EndTime.AddMinutes(1);
		
		$rp = Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-StartDate $backupStartTime `
			-EndDate $backupEndTime `
			-Item $item; 		
		
		$restoreJob1 = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName `
			$vault.ResourceGroupName -RestoreOnlyOSDisk -TargetResourceGroupName $vault.ResourceGroupName `
			-UseSystemAssignedIdentity | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJob1.Status -eq "Completed" }   
	}
	finally
	{
		# no Cleanup		
	}
}

function Test-AzureVMCrossRegionRestore
{
	$location = "centraluseuap"
	$resourceGroupName = Create-ResourceGroup $location 24			
	
	try
	{
		# Setup
		$vault = Create-RecoveryServicesVault $resourceGroupName $location 25

		# waiting for service to reflect
		Start-TestSleep -Seconds 20

		# Enable CRR
		Set-AzRecoveryServicesBackupProperty -Vault $vault -EnableCrossRegionRestore

		# waiting for service to reflect
		Start-TestSleep -Seconds 30

		# Assert that the vault is now CRR enabled
		$crr = Get-AzRecoveryServicesBackupProperty -Vault $vault
		Assert-True { $crr.CrossRegionRestore -eq $true }
	}
	finally
	{
		# Cleanup
		Cleanup-ResourceGroup $resourceGroupName
	}
}

function Test-AzureRSVaultMSI
{
	$location = "centraluseuap"
	$resourceGroupName = "msi-pstest-rg"
	$vaultName = "msi-pstest-vault"

	$identityId1 = "/subscriptions/38304e13-357e-405e-9e9a-220351dcce8c/resourceGroups/msi-pstest-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/pstest-msi1"
	$identityId2 = "/subscriptions/38304e13-357e-405e-9e9a-220351dcce8c/resourceGroups/msi-pstest-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/pstest-msi2"
	$identityId3 = "/subscriptions/38304e13-357e-405e-9e9a-220351dcce8c/resourceGroups/msi-pstest-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/pstest-msi3"

	try
	{	
		# get Identity - verify Empty 
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName
		
		# set Identity - verify System assigned
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -IdentityType "None"
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -IdentityType "SystemAssigned"
		Assert-True { $updatedVault.Identity.Type -eq "SystemAssigned" }

		# add UAI 1, 2 and 3 to the vault 
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -IdentityType UserAssigned -IdentityId $identityId1, $identityId2, $identityId3
		
		# verify that UAI 1, 2 and 3 are added to vault 
		Assert-True { $updatedVault.Identity.UserAssignedIdentities.Keys.Contains($identityId1) }
		Assert-True { $updatedVault.Identity.UserAssignedIdentities.Keys.Contains($identityId2) }
		Assert-True { $updatedVault.Identity.UserAssignedIdentities.Keys.Contains($identityId3) }

		# remove UAI 1 and 214 (should throw error)
		$identityId = $identityId2 + "14"
		
		Assert-ThrowsContains { $updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -RemoveUserAssigned -IdentityId $identityId1, $identityId } `
		"IdentityId '" + $identityId +  "' is invalid";
		
		# remove UAI 1 from vault
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -RemoveUserAssigned -IdentityId $identityId1
		
		# Remove both SystemAssigned and UserAssigned identities simultaneously (would throw error)	
		Assert-ThrowsContains { $updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -RemoveUserAssigned -IdentityId $identityId2 -RemoveSystemAssigned } `
		"UserAssigned and SystemAssigned identities can't be removed together";		
		
		# remove all present UAI from vault 
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -RemoveUserAssigned -IdentityId $identityId2, $identityId3
		Assert-True { $updatedVault.Identity.Type -eq "SystemAssigned" }
		
		# remove SystemAssigned identity from the vault 
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -RemoveSystemAssigned
		Assert-True { $updatedVault.Identity.Type -eq "None" }
		
		# add UAI 3 to the vault
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -IdentityType UserAssigned -IdentityId $identityId3
		
		# remove Identity - verify empty again 
		$updatedVault = Update-AzRecoveryServicesVault -ResourceGroupName $vault.ResourceGroupName -Name $vault.Name -IdentityType "None"
		Assert-True { $updatedVault.Identity.Type -eq "None" }
	}
	finally
	{
		# no cleanup		
	}
}

function Test-AzureBackupDataMove
{
	$sourceLocation = "eastus2euap"
	$sourceResourceGroup = Create-ResourceGroup $sourceLocation 21

	$targetLocation = "centraluseuap"
	$targetResourceGroup = Create-ResourceGroup $targetLocation 23
		
	$vm = Create-VM $sourceResourceGroup $sourceLocation 3
	$vault1 = Create-RecoveryServicesVault $sourceResourceGroup $sourceLocation
	$vault2 = Create-RecoveryServicesVault $targetResourceGroup $targetLocation
	Enable-Protection $vault1 $vm
		
	# disable soft delete for successful cleanup
	Set-AzRecoveryServicesVaultProperty -VaultId $vault1.ID -SoftDeleteFeatureState "Disable"
	Set-AzRecoveryServicesVaultProperty -VaultId $vault2.ID -SoftDeleteFeatureState "Disable"

	# data move v2 to v1 fails due to TargetVaultNotEmpty
	Assert-ThrowsContains { Copy-AzRecoveryServicesVault -SourceVault $vault2 -TargetVault $vault1 -Force } `
		"Please provide an empty target vault. The target vault should not have any backup items or backup containers";			

	# data move from v1 to v2 succeeds
	$dataMove = Copy-AzRecoveryServicesVault -SourceVault $vault1 -TargetVault $vault2 -Force;
	Assert-True { $dataMove -contains "Please monitor the operation using Az-RecoveryServicesBackupJob cmdlet" }			
}

function Test-AzureVMGetItems
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg"
	$vaultName = "hiaga-adhoc-vault"
	$vmName1 = "VM;iaasvmcontainerv2;hiagarg;pstest-ccy-vm"
	$vmFriendlyName1 = "pstest-ccy-vm"	
	$protectionState = "IRPending"
	#$location = "southeastasia"
	#$resourceGroupName = Create-ResourceGroup $location
	
	try
	{
		# Setup
		$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmFriendlyName1
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName 

		# disable soft delete for successful cleanup
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"

		# Enable-Protection $vault $vm		
		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID `
			-Name "DefaultPolicy"

		$container = Get-AzRecoveryServicesBackupContainer `
			-VaultId $vault.ID `
			-ContainerType AzureVM `
			-FriendlyName $vm.Name
		
		# VARIATION-1: Get all items for container
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-2: Get items for container with friendly name filter.
		# Here we will be testing a case when two VMs with overlapping names are protected.
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-Name $vm.Name;
		Assert-True { $items.Count -eq 1 }
		Assert-True { $items.VirtualMachineId -contains $vm.Id }
		Assert-NotNull $items[0].LastBackupTime

		# VARIATION-3: Get items for container with ProtectionStatus filter
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-ProtectionStatus Healthy;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-4: Get items for container with Status filter
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-ProtectionState Protected;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-5: Get items for container with friendly name and ProtectionStatus filters
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-Name $vm.Name `
			-ProtectionStatus Healthy;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-6: Get items for container with friendly name and Status filters
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-Name $vm.Name `
			-ProtectionState Protected;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-7: Get items for container with Status and ProtectionStatus filters
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-ProtectionState Protected `
			-ProtectionStatus Healthy;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-8: Get items for container with friendly name, Status and ProtectionStatus filters
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM `
			-Name $vm.Name `
			-ProtectionState Protected `
			-ProtectionStatus Healthy;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }

		# VARIATION-9: Get items for Vault Id and Policy
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Policy $policy;
		Assert-True { $items.VirtualMachineId -contains $vm.Id }
	}
	finally
	{
		# Cleanup				
	}
}

function Test-AzureVMProtection
{
	# $location = "southeastasia"
	# $resourceGroupName = Create-ResourceGroup $location

	$location = "centraluseuap"
	$resourceGroupName = "iaasvm-pstest-rg"
	$vaultName = "iaasvm-pstest-vault"
	$vmName = "iaasvm-pstest-vm"

	try
	{
		# Setup
		$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"

		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID

		Disable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Item $item `
			-RemoveRecoveryPoints `
			-Force;

		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID `
			-Name "DefaultPolicy";

		Assert-True {$policy.ProtectedItemsCount -eq 0};

		# $vm = Create-VM $resourceGroupName $location
		# $vault = Create-RecoveryServicesVault $resourceGroupName $location
		
		# Sleep to give the service time to add the default policy to the vault
        Start-TestSleep -Seconds 5

		# Enable protection
		Enable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Policy $policy `
			-Name $vm.Name `
			-ResourceGroupName $vm.ResourceGroupName;

		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID `
			-Name "DefaultPolicy";

		Assert-True {$policy.ProtectedItemsCount -eq 1};

		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID
		
		Assert-True { $item.SourceResourceId -match $vm.Name };
	}
	finally
	{
		# Cleanup
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Enable"
	}
}

function Test-AzureVMGetRPs
{	
	$location = "centraluseuap"
	$resourceGroupName = "iaasvm-pstest-rg"
	$vaultName = "iaasvm-pstest-vault"
	$vmName = "iaasvm-pstest-vm"

	# $location = "southeastasia"
	# $resourceGroupName = Create-ResourceGroup $location

	try
	{
  		# Setup
		$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName #Create-VM $resourceGroupName $location
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName # Create-RecoveryServicesVault $resourceGroupName $location
		
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"

		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID # Enable-Protection $vault $vm
		$backupJob = Backup-Item $vault $item

		# Test 1: Get latest recovery point; should be only one
		$backupStartTime = $backupJob.StartTime.AddMinutes(-1);
		$backupEndTime = $backupJob.EndTime.AddMinutes(1);
		$recoveryPoint = Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-StartDate $backupStartTime `
			-EndDate $backupEndTime `
			-Item $item;
	
		Assert-NotNull $recoveryPoint;
		Assert-True { $recoveryPoint.SourceResourceId -match $vm.Id };

		# Test 2: Get Recovery point detail
		$recoveryPointDetail = Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-RecoveryPointId $recoveryPoint[0].RecoveryPointId `
			-Item $item;
	
		Assert-NotNull $recoveryPointDetail;

		# Negative test cases
		# 1. StartDate < EndDate
		Assert-ThrowsContains { Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-StartDate $backupEndTime `
			-EndDate $backupStartTime `
			-Item $item } `
			"End date should be greater than start date";
		
		# 2. rangeStart > DateTime.UtcNow
		$backupStartTime1 = Get-QueryDateInUtc $((Get-Date).AddYears(100)) "BackupStartTime1"
        Assert-ThrowsContains { Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-StartDate $backupStartTime1 `
			-Item $item } `
			"Start date\time should be less than current UTC date\time";

		# 3. rangeStart.Kind != DateTimeKind.Utc
		$backupStartTime2 = Get-QueryDateLocal $((Get-Date).AddDays(-20)) "BackupStartTime2"
        Assert-ThrowsContains { Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-StartDate $backupStartTime2 `
			-Item $item } `
			"Please specify startdate and enddate in UTC format";
	}
	finally
	{
		# Cleanup
		# Cleanup-ResourceGroup $resourceGroupName
		
		# disable protection with RemoveRecoveryPoints
		# Disable-AzRecoveryServicesBackupProtection -Item $item -RemoveRecoveryPoints -VaultId $vault.ID -Force

		# enable soft delete 
		Set-AzRecoveryServicesVaultProperty -SoftDeleteFeatureState Enable -VaultId $vault.ID
	}
}

function Test-AzureVMFullRestore
{
	# $location = "southeastasia"
	# $resourceGroupName = Create-ResourceGroup $location
	# $targetResourceGroupName = Create-ResourceGroup $location 1

	$location = "centraluseuap"
	$resourceGroupName = "iaasvm-pstest-rg"
	$targetResourceGroupName = "hiagarg"

	$vaultName = "iaasvm-pstest-vault"
	$vmName = "iaasvm-pstest-vm"

	$saName = "pstestsa2"

	try
	{
		# Setup
		# $saName = Create-SA $resourceGroupName $location

		$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName # Create-VM $resourceGroupName $location
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName # Create-RecoveryServicesVault $resourceGroupName $location
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"

		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID # Enable-Protection $vault $vm
		$backupJob = Backup-Item $vault $item
		$rp = Get-RecoveryPoint $vault $item $backupJob

		Assert-ThrowsContains { Restore-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-VaultLocation $vault.Location `
			-RecoveryPoint $rp `
			-StorageAccountName $saName `
			-StorageAccountResourceGroupName $resourceGroupName `
			-UseOriginalStorageAccount } `
			"This recovery point doesn’t have the capability to restore disks to their original storage account. Re-run the restore command without the UseOriginalStorageAccountForDisks parameter.";

		$restoreJob1 = Restore-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-VaultLocation $vault.Location `
			-RecoveryPoint $rp `
			-StorageAccountName $saName `
			-RestoreAsUnmanagedDisks `
			-StorageAccountResourceGroupName $resourceGroupName | `
				Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJob1.Status -eq "Completed" }   

		$restoreJob2 = Restore-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-VaultLocation $vault.Location `
			-RecoveryPoint $rp `
			-StorageAccountName $saName `
			-StorageAccountResourceGroupName $resourceGroupName `
			-TargetResourceGroupName $targetResourceGroupName | `
				Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJob2.Status -eq "Completed" }
	}
	finally
	{
		# Cleanup
		# Cleanup-ResourceGroup $resourceGroupName
		# Cleanup-ResourceGroup $targetResourceGroupName
	}
}

function Test-AzureUnmanagedVMFullRestore
{
	$location = "southeastasia"
	$resourceGroupName = Create-ResourceGroup $location
	
	try
	{
		$saName = Create-SA $resourceGroupName $location
		$vm = Create-UnmanagedVM $resourceGroupName $location $saName
		$vault = Create-RecoveryServicesVault $resourceGroupName $location
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"
		$VaultProperty = Get-AzRecoveryServicesVaultProperty -VaultId $vault.ID
		Assert-True { $VaultProperty.SoftDeleteFeatureState -eq "Disabled" }

		$item = Enable-Protection $vault $vm $resourceGroupName
		$backupJob = Backup-Item $vault $item
		$rp = Get-RecoveryPoint $vault $item $backupJob

		$restoreJob = Restore-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-VaultLocation $vault.Location `
			-RecoveryPoint $rp `
			-StorageAccountName $saName `
			-StorageAccountResourceGroupName $resourceGroupName `
			-UseOriginalStorageAccount | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID
		
		Assert-True { $restoreJob.Status -eq "Completed" }

		$restoreJob2 = Restore-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-VaultLocation $vault.Location `
			-RecoveryPoint $rp `
			-StorageAccountName $saName `
			-StorageAccountResourceGroupName $resourceGroupName `
			-RestoreAsManagedDisk -TargetResourceGroupName $resourceGroupName
	}
	finally
	{
		Cleanup-ResourceGroup $resourceGroupName
	}
}

function Test-AzureVMRPMountScript
{
	# Item-Level Recovery (ILR) mount-script scenario for MSRC-114273.
	#
	# This test is recorded live against a pre-provisioned ILR-capable setup rather than an
	# inline VM-create + first-backup: the cmdlet only returns a non-null CHAP Password when
	# a real Instant ILR mount succeeds, which requires an already-backed-up VM with an
	# existing recovery point on a stamp whose Instant ILR backend is functional.
	#
	# Pre-provisioned setup used for recording (Record mode) lives in the
	# "Nirajk-MAB-Functional-Testing" subscription (e1901c89-33a5-4126-868b-991e4a9993dc):
	#   Resource group : hiaga-ilr-ecy-rg   (region eastus2euap)
	#   Vault          : ilr-ecy-vault1
	#   Protected VM   : ilr-win-ecy-vm1    (already protected; has recovery points)
	# To re-record: select the above subscription in testcredentials.json, confirm the VM
	# still has at least one recovery point, and run in Record mode. The iSCSI mount scripts
	# (including the redaction-sensitive CHAP Password) are served by the dedicated
	# listInstantItemRecoveryOperationResult action rather than the provision
	# operation-status response (MSRC-114273).
	$resourceGroupName = "hiaga-ilr-ecy-rg"
	$vaultName = "ilr-ecy-vault1"
	$vmFriendlyName = "ilr-win-ecy-vm1"

	$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
	$item = Get-AzRecoveryServicesBackupItem `
		-VaultId $vault.ID `
		-BackupManagementType AzureVM `
		-WorkloadType AzureVM `
		-Name $vmFriendlyName

	Assert-NotNull $item.LastBackupTime
	$anchor = $item.LastBackupTime.ToUniversalTime()
	$startDate = $anchor.AddDays(-30)
	$endDate = $anchor.AddDays(1)
	$rp = Get-AzRecoveryServicesBackupRecoveryPoint `
		-VaultId $vault.ID `
		-Item $item `
		-StartDate $startDate `
		-EndDate $endDate | Select-Object -First 1

	Assert-NotNull $rp

	try
	{
		# After the MSRC-114273 change the iSCSI mount script and its CHAP Password are
		# retrieved through the dedicated listInstantItemRecoveryOperationResult action
		# rather than from the provision operation-status response. These assertions confirm
		# the mount script details (including the redaction-sensitive Password) are still
		# returned to the user through the new path.
		$mountScriptDetails = Get-AzRecoveryServicesBackupRPMountScript `
			-VaultId $vault.ID `
			-RecoveryPoint $rp

		Assert-NotNull $mountScriptDetails.OsType
		Assert-NotNull $mountScriptDetails.Password
		Assert-NotNull $mountScriptDetails.Filename
		Assert-NotNull $mountScriptDetails.FilePath

		# Emit only non-sensitive fields; the Password (CHAP credential) must not reach test logs.
		Write-Output ([pscustomobject]@{ OsType = $mountScriptDetails.OsType; Filename = $mountScriptDetails.Filename; FilePath = $mountScriptDetails.FilePath })
	}
	finally
	{
		# Disable (revoke) the mount session created above. No resource-group cleanup: the
		# vault and VM are a shared pre-provisioned setup and must not be deleted.
		Disable-AzRecoveryServicesBackupRPMountScript -VaultId $vault.ID -RecoveryPoint $rp
	}
}

function Test-AzureVMBackup
{
	$location = "centraluseuap"
	$resourceGroupName = "hiagarg"
	$vaultName = "hiaga-adhoc-vault"
	$vmName1 = "VM;iaasvmcontainerv2;hiagarg;pstest-ccy-vm"
	$vmName2 = "VM;iaasvmcontainerv2;hiagarg;pstest-ccy-vm2"
	$vmFriendlyName1 = "pstest-ccy-vm"
	$vmFriendlyName2 = "pstest-ccy-vm2"
	
	try
	{
		# Setup
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
				
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"
		
		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID		
		
		# Trigger backup and wait for completion
		$backupJob = Backup-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Item $item[0] | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $backupJob.Status -eq "Completed" }
	}
	finally
	{
		# no Cleanup
	}
}

function Test-AzureVMSetVaultContext
{
	# $location = "eastasia"
	# $resourceGroupName = Create-ResourceGroup $location

	$location = "centraluseuap"
	$resourceGroupName = "iaasvm-pstest-rg"
	$vaultName = "iaasvm-pstest-vault"
	$vmName = "iaasvm-pstest-vm"

	try
	{
		# Setup
		$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName # Create-VM $resourceGroupName $location
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName # Create-RecoveryServicesVault $resourceGroupName $location

		# disable soft delete for successful cleanup
		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"

		# Sleep to give the service time to add the default policy to the vault
        Start-TestSleep -Seconds 5

		Set-AzRecoveryServicesVaultContext -Vault $vault | Out-Null

		$item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID

		Disable-AzRecoveryServicesBackupProtection -Item $item -RemoveRecoveryPoints -Force

		# Get default policy
		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-Name "DefaultPolicy";
	
		# Enable protection
		Enable-AzRecoveryServicesBackupProtection `
			-Policy $policy `
			-Name $vm.Name `
			-ResourceGroupName $vm.ResourceGroupName;

		# $container = Get-AzRecoveryServicesBackupContainer `
		# 	-ContainerType AzureVM;
		# 
		# $item = Get-AzRecoveryServicesBackupItem `
		# 	-Container $container `
		# 	-WorkloadType AzureVM

		# $item = Get-AzRecoveryServicesBackupItem -BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID

		# Disable protection
		# Disable-AzRecoveryServicesBackupProtection `
		# 	-Item $item `
		# 	-RemoveRecoveryPoints `
		# 	-Force;
	}
	finally
	{
		# Cleanup
		# Cleanup-ResourceGroup $resourceGroupName
	}
}

function Test-AzureVMSoftDelete
{
	$location = "southeastasia"
	$resourceGroupName = Create-ResourceGroup $location

	try
	{	
		#Setup
		$vault = Create-RecoveryServicesVault $resourceGroupName $location
		$vm = Create-VM $resourceGroupName $location
		
		
		$item = Enable-Protection $vault $vm
		$backupJob = Backup-Item $vault $item
		
		#SoftDelete
		
		Disable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Item $item `
			-RemoveRecoveryPoints `
			-Force;

		#Check if the item is in a softdeleted state

		$container = Get-AzRecoveryServicesBackupContainer `
			-VaultId $vault.ID `
			-ContainerType "AzureVM" `
			-FriendlyName $vm.Name;

		$item = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType "AzureVM";

		#rehydrate the softdeleted item

		Undo-AzRecoveryServicesBackupItemDeletion `
			-VaultId $vault.ID `
			-Item $item;

		$item = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType "AzureVM";

		#check if item is in a rehydrated state
		Assert-True { $item.ProtectionState -eq "ProtectionStopped" }

	}
	finally
	{
		#write cleanup for softdeleted state
	}
}

function Test-AzureVMSetVaultProperty
{
	$location = "southeastasia"
	$resourceGroupName = Create-ResourceGroup $location
	try
	{
		$vault = Create-RecoveryServicesVault $resourceGroupName $location
		$VaultProperty = Get-AzRecoveryServicesVaultProperty -VaultId $vault.ID

		Assert-True { $VaultProperty.SoftDeleteFeatureState -eq "Enabled" }

		Set-AzRecoveryServicesVaultProperty -VaultId $vault.ID -SoftDeleteFeatureState "Disable"
		$VaultProperty = Get-AzRecoveryServicesVaultProperty -VaultId $vault.ID
		Assert-True { $VaultProperty.SoftDeleteFeatureState -eq "Disabled" }
	}
	finally
	{
		# Cleanup
		Cleanup-ResourceGroup $resourceGroupName
	}
}

function Test-AzureVMDiskExclusion
{
	$location = "eastus2euap"
	$tag = @{"ManagerAlias"="anubh";"Owner"="singhprab";"Workload"="IaaSVM";"TestType"="BVT";"DeleteBy"="12-2099"}
	$resourceGroupName = "PSTestRG" + @(Get-RandomSuffix)
	$targetResourceGroupName = $resourceGroupName + "1"
	$storageType = 'Standard_LRS'
	try
	{
		New-AzResourceGroup -Name $resourceGroupName -Location $location -Tag $tag | Out-Null
		New-AzResourceGroup -Name $targetResourceGroupName -Location $location -Tag $tag | Out-Null

		$saName = Create-PolicyCompliantSA $resourceGroupName $location
		$vault = Create-RecoveryServicesVault $resourceGroupName $location

		$vm = Create-VM $resourceGroupName $location
		$diskConfig = New-AzDiskConfig -SkuName $storageType -Location $location -CreateOption "Empty" -DiskSizeGB 32
		$dataDisk1 = New-AzDisk -DiskName "disk1" -Disk $diskConfig -ResourceGroupName $resourceGroupName
		$dataDisk2 = New-AzDisk -DiskName "disk2" -Disk $diskConfig -ResourceGroupName $resourceGroupName
		$dataDisk3 = New-AzDisk -DiskName "disk3" -Disk $diskConfig -ResourceGroupName $resourceGroupName

		$vm = Get-AzVM -Name $vm.Name -ResourceGroupName $resourceGroupName 
		$vm = Add-AzVMDataDisk -VM $vm -Name "disk1" -CreateOption "Attach" -ManagedDiskId $dataDisk1.Id -Lun 0
		$vm = Add-AzVMDataDisk -VM $vm -Name "disk2" -CreateOption "Attach" -ManagedDiskId $dataDisk2.Id -Lun 1
		$vm = Add-AzVMDataDisk -VM $vm -Name "disk3" -CreateOption "Attach" -ManagedDiskId $dataDisk3.Id -Lun 2

		Update-AzVM -VM $vm -ResourceGroupName $resourceGroupName

		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID -Name "DefaultPolicy";

		$arr = ("0", "1")

		Enable-AzRecoveryServicesBackupProtection `
		-VaultId $vault.ID `
		-Name $vm.Name `
		-Policy $policy `
		-InclusionDisksList $arr `
		-ResourceGroupName	$resourceGroupName;

		$item = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-BackupManagementType "AzureVM" `
			-WorkloadType "AzureVM";

		$arr = ("2")

		Enable-AzRecoveryServicesBackupProtection `
		-VaultId $vault.ID `
		-Item $item `
		-Policy $policy `
		-ExclusionDisksList $arr;

		$item = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-BackupManagementType "AzureVM" `
			-WorkloadType "AzureVM";

		Assert-True { $item.DiskLunList.Count -eq 1}
		Assert-True { $item.DiskLunList[0] -eq 2}
		Assert-True { $item.IsInclusionList -eq $false}

		$backupJob = Backup-Item $vault $item
		$backupStartTime = $backupJob.StartTime.AddMinutes(-1);
		$backupEndTime = $backupJob.EndTime.AddMinutes(1);
		$rp = Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-Item $item `
			-StartDate $backupStartTime `
			-EndDate $backupEndTime;

		Validate-SelectiveDiskRestore $vault $rp[0] $resourceGroupName $vm.Name $saName $targetResourceGroupName
	}
	finally
	{
		# Cleanup-ResourceGroup disables protection with -RemoveRecoveryPoints and deletes the vault before the RG.
		# Soft delete stays on as new vaults reject Set-AzRecoveryServicesVaultProperty -SoftDeleteFeatureState.
		cleanup-ResourceGroup $resourceGroupName
		cleanup-ResourceGroup $targetResourceGroupName
	}
}

function Test-AzureVMSelectiveDiskRestore
{
	$location = "eastus2euap"
	$tag = @{"ManagerAlias"="anubh";"Owner"="singhprab";"Workload"="IaaSVM";"TestType"="BVT";"DeleteBy"="12-2099"}
	$resourceGroupName = "PSTestRG" + @(Get-RandomSuffix)
	$targetResourceGroupName = $resourceGroupName + "1"
	$storageType = 'Standard_LRS'
	try
	{
		New-AzResourceGroup -Name $resourceGroupName -Location $location -Tag $tag | Out-Null
		New-AzResourceGroup -Name $targetResourceGroupName -Location $location -Tag $tag | Out-Null

		$saName = Create-PolicyCompliantSA $resourceGroupName $location
		$vault = Create-RecoveryServicesVault $resourceGroupName $location

		$vm = Create-VM $resourceGroupName $location
		$diskConfig = New-AzDiskConfig -SkuName $storageType -Location $location -CreateOption "Empty" -DiskSizeGB 32
		$dataDisk1 = New-AzDisk -DiskName "disk1" -Disk $diskConfig -ResourceGroupName $resourceGroupName
		$dataDisk2 = New-AzDisk -DiskName "disk2" -Disk $diskConfig -ResourceGroupName $resourceGroupName
		$dataDisk3 = New-AzDisk -DiskName "disk3" -Disk $diskConfig -ResourceGroupName $resourceGroupName

		$vm = Get-AzVM -Name $vm.Name -ResourceGroupName $resourceGroupName
		$vm = Add-AzVMDataDisk -VM $vm -Name "disk1" -CreateOption "Attach" -ManagedDiskId $dataDisk1.Id -Lun 0
		$vm = Add-AzVMDataDisk -VM $vm -Name "disk2" -CreateOption "Attach" -ManagedDiskId $dataDisk2.Id -Lun 1
		$vm = Add-AzVMDataDisk -VM $vm -Name "disk3" -CreateOption "Attach" -ManagedDiskId $dataDisk3.Id -Lun 2

		Update-AzVM -VM $vm -ResourceGroupName $resourceGroupName

		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID -Name "DefaultPolicy";

		Enable-AzRecoveryServicesBackupProtection `
		-VaultId $vault.ID `
		-Name $vm.Name `
		-Policy $policy `
		-ResourceGroupName	$resourceGroupName;

		$item = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-BackupManagementType "AzureVM" `
			-WorkloadType "AzureVM";

		Assert-True { $item.DiskLunList.Count -eq 0}

		$backupJob = Backup-Item $vault $item
		$backupStartTime = $backupJob.StartTime.AddMinutes(-1);
		$backupEndTime = $backupJob.EndTime.AddMinutes(1);
		$rp = Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-Item $item `
			-StartDate $backupStartTime `
			-EndDate $backupEndTime;

		Validate-SelectiveDiskRestore $vault $rp[0] $resourceGroupName $vm.Name $saName $targetResourceGroupName
	}
	finally
	{
		# Cleanup-ResourceGroup disables protection with -RemoveRecoveryPoints and deletes the vault before the RG.
		# Soft delete stays on as new vaults reject Set-AzRecoveryServicesVaultProperty -SoftDeleteFeatureState.
		cleanup-ResourceGroup $resourceGroupName
		cleanup-ResourceGroup $targetResourceGroupName
	}
}

function Test-AzureRestoreWithCVMOsDiskEncryptionSetId()
{
	$location = "eastus2euap"
	$resourceGroupName = "sgholap-rg"
	$vaultName = "PSTestingVault"
	$vmName = "PSCVMRestoreTestingVM"
	$saName = "sgholapecysa3"
	$targetVMName = "PSRestoreVM"
	$targetVNetName = "testadeecy-vnet"
	$targetRG = "asmaskarrg"
	$targetSubnetName = "default"
	$owner = "sgholap"
	$subscriptionId = "5288acd1-ba79-4377-9205-9f220331a44a"
	$cVMOSDiskEncryptionSetId = "/subscriptions/5288acd1-ba79-4377-9205-9f220331a44a/resourceGroups/sgholap-rg/providers/Microsoft.Compute/diskEncryptionSets/CVMPSRestoreDES"
	try
	{	
		# Setup		
		$vault = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName -Name $vaultName
		$namedContainer = Get-AzRecoveryServicesBackupContainer  -ContainerType "AzureVM" -FriendlyName $vmName -VaultId $vault.ID
		$backupitem = Get-AzRecoveryServicesBackupItem -Container $namedContainer  -WorkloadType "AzureVM" -VaultId $vault.ID
		Assert-NotNull $backupitem.LastBackupTime
		# Anchor the query to the recorded item so the request replays deterministically.
		$anchor = $backupitem.LastBackupTime.ToUniversalTime()
		$rp = Get-AzRecoveryServicesBackupRecoveryPoint -Item $backupitem -VaultId $vault.ID `
			-StartDate $anchor.AddDays(-30) -EndDate $anchor.AddDays(1) |
			Where-Object { $_.RecoveryPointTier -eq "SnapshotAndVaultStandard" } |
			Sort-Object RecoveryPointTime -Descending |
			Select-Object -First 1
		Assert-NotNull $rp

		# Test command by passing CVMOSDiskEncryptionSetId as non-empty string
		$restoreJob = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $targetRG -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetRG -TargetSubnetName $targetSubnetName -CVMOSDiskEncryptionSetId $cVMOSDiskEncryptionSetId
		
		$restoreJob = $restoreJob | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJob.Status -eq "Completed" }

		Delete-VM $targetRG $targetVMName

		# Test command by passing CVMOSDiskEncryptionSetId as empty string
		$cVMOSDiskEncryptionSetId = ""

		$restoreJob = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $targetRG -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetRG -TargetSubnetName $targetSubnetName -CVMOSDiskEncryptionSetId $cVMOSDiskEncryptionSetId
		
		$restoreJob = $restoreJob | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJob.Status -eq "Completed" }

		Delete-VM $targetRG $targetVMName

		# Test command without passing CVMOSDiskEncryptionSetId
		$restoreJob = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
			-RecoveryPoint $rp[0] -StorageAccountName $saName -StorageAccountResourceGroupName $vault.ResourceGroupName -TargetResourceGroupName $targetRG -TargetVMName $targetVMName -TargetVNetName $targetVNetName -TargetVNetResourceGroup $targetRG -TargetSubnetName $targetSubnetName
		
		$restoreJob = $restoreJob | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $restoreJob.Status -eq "Completed" }
	}
	finally
	{
		Delete-VM $targetRG $targetVMName
	}
}

# =====================================================================================================
# Cross Subscription Backup (CSB) scenario tests: the protected VM lives in a subscription DIFFERENT from
# the vault's. Recorded tests (Record mode runs live; otherwise replay from SessionRecords, so CI needs no
# Azure access). To re-record against your own resources, set AZURE_TEST_MODE=Record and update the values
# at the top of each test: $resourceGroupName (existing RG in the vault's subscription; a fresh vault is
# created in it per test), $location (must match the VM's region), $containerSubscriptionId (VM's sub, must
# differ from the vault's), $vmName/$vmResourceGroupName (a pre-existing VM in that sub - the framework
# can't provision a cross-sub VM), and $saName/$saResourceGroupName (RestoreOLR only: staging storage in the
# VM's sub). Vault names and $modifyPolicyName are created/deleted by the tests.
# =====================================================================================================
function Test-AzureVMCSBProtection
{
	# Test Owner - singhprab
	# Enable CSB protection, then switch the item to a different policy (modify protection).
	$resourceGroupName = "singhprab-csb-vault-rg-ea"
	$vaultName = "singhprab-csb-prot-vault"
	$location = "eastus2euap"
	$vmName = "testCsbPS"
	$vmResourceGroupName = "singhprab-rg-1c"
	$containerSubscriptionId = "80abcfe3-b410-42b2-983f-df23cba781dc"
	$modifyPolicyName = "csb-modify-policy"
	$tag = @{"MABUsed"="Yes";"Owner"="singhprab";"Purpose"="Testing";"DeleteBy"="12-2099"}

	$vault = $null

	try
	{
		# Fresh vault so the test runs from a clean state.
		New-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -Location $location -Tag $tag | Out-Null
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

		# Built-in Enhanced (V2) policy, plus a second one to switch to during modify protection.
		$policy = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name "EnhancedPolicy"
		$schedulePolicy = Get-AzRecoveryServicesBackupSchedulePolicyObject -WorkloadType AzureVM -BackupManagementType AzureVM -PolicySubType Enhanced -ScheduleRunFrequency Weekly
		$retentionPolicy = Get-AzRecoveryServicesBackupRetentionPolicyObject -WorkloadType AzureVM -BackupManagementType AzureVM -ScheduleRunFrequency Weekly
		$modifyPolicy = New-AzRecoveryServicesBackupProtectionPolicy -Name $modifyPolicyName -WorkloadType AzureVM -BackupManagementType AzureVM -RetentionPolicy $retentionPolicy -SchedulePolicy $schedulePolicy -VaultId $vault.ID

		# Enable protection for the cross-sub VM via -ContainerSubscriptionId (skips discovery).
		Enable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Policy $policy `
			-Name $vmName `
			-ResourceGroupName $vmResourceGroupName `
			-ContainerSubscriptionId $containerSubscriptionId;

		$item = Get-AzRecoveryServicesBackupItem `
			-BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID `
			| Where-Object { $_.Name -like "*;$vmResourceGroupName;$vmName" } | Select-Object -First 1

		Assert-NotNull $item;

		# Item must belong to the VM's subscription (not the vault's) and be on the initial policy.
		Assert-True { $item.SourceResourceId -match $vmName };
		Assert-True { $item.SourceResourceId -match $vmResourceGroupName };
		Assert-True { $item.ContainerSubscriptionId -eq $containerSubscriptionId };
		Assert-True { $item.ProtectionPolicyName -eq "EnhancedPolicy" };

		# Modify protection via the -Item parameter set (container derived from the item's ARM id).
		Enable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Policy $modifyPolicy `
			-Item $item;

		$modifiedItem = Get-AzRecoveryServicesBackupItem `
			-BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID `
			| Where-Object { $_.Name -like "*;$vmResourceGroupName;$vmName" } | Select-Object -First 1

		Assert-NotNull $modifiedItem;

		# Item now on the new policy and still a CSB item.
		Assert-True { $modifiedItem.ProtectionPolicyName -eq $modifyPolicyName };
		Assert-True { $modifiedItem.ContainerSubscriptionId -eq $containerSubscriptionId };
	}
	finally
	{
		# Cleanup: disable protection with delete-backup-data, then delete the fresh vault (Remove-AzRecoveryServicesVault purges the soft-deleted item; the vault has AlwaysOn soft delete).
		if ($vault -ne $null)
		{
			$cleanupItem = Get-AzRecoveryServicesBackupItem `
				-BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID `
				| Where-Object { $_.Name -like "*;$vmResourceGroupName;$vmName" } | Select-Object -First 1
			if ($cleanupItem -ne $null)
			{
				Disable-AzRecoveryServicesBackupProtection `
					-VaultId $vault.ID `
					-Item $cleanupItem `
					-RemoveRecoveryPoints -Force
			}
			Remove-AzRecoveryServicesVault -Vault $vault
		}
	}
}

function Test-AzureVMCSBRestoreOLR
{
	# Test Owner - singhprab
	# Original Location Recovery (OLR) of a CSB item: no target sub/RG needed - the VM's subscription is
	# derived from the recovery point, and the staging storage account is resolved there. Self-contained:
	# protect a cross-sub VM, back it up, restore to original location.
	$resourceGroupName = "singhprab-csb-vault-rg-ea"
	$vaultName = "singhprab-csb-rest-vault"
	$location = "eastus2euap"
	$vmName = "testCSBPS2"
	$vmResourceGroupName = "singhprab-rg-1c"
	$containerSubscriptionId = "80abcfe3-b410-42b2-983f-df23cba781dc"
	# Staging storage account, in the VM's subscription and same region.
	$saName = "singhprabzrssa"
	$saResourceGroupName = "crosssubscriptionbackup-test"
	$tag = @{"MABUsed"="Yes";"Owner"="singhprab";"Purpose"="Testing";"DeleteBy"="12-2099"}

	$vault = $null

	try
	{
		# Fresh vault so the test runs from a clean state.
		New-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName -Location $location -Tag $tag | Out-Null
		$vault = Get-AzRecoveryServicesVault -Name $vaultName -ResourceGroupName $resourceGroupName

		$policy = Get-AzRecoveryServicesBackupProtectionPolicy -VaultId $vault.ID -Name "EnhancedPolicy"

		# Enable protection for the cross-sub VM via -ContainerSubscriptionId.
		Enable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Policy $policy `
			-Name $vmName `
			-ResourceGroupName $vmResourceGroupName `
			-ContainerSubscriptionId $containerSubscriptionId;

		$item = Get-AzRecoveryServicesBackupItem `
			-BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID `
			| Where-Object { $_.Name -like "*;$vmResourceGroupName;$vmName" } | Select-Object -First 1

		Assert-NotNull $item;
		Assert-True { $item.ContainerSubscriptionId -eq $containerSubscriptionId };

		# On-demand backup to produce a recovery point.
		$backupJob = Backup-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Item $item | Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID

		Assert-True { $backupJob.Status -eq "Completed" };

		# Get-QueryDateInUtc keeps the date window deterministic for record/playback.
		$from = Get-QueryDateInUtc $((Get-Date).AddDays(-1)) "CSBOlrFrom"
		$to = Get-QueryDateInUtc $((Get-Date).AddDays(1)) "CSBOlrTo"
		$rps = @(Get-AzRecoveryServicesBackupRecoveryPoint `
			-VaultId $vault.ID `
			-Item $item `
			-StartDate $from `
			-EndDate $to)

		Assert-True { $rps.Count -gt 0 };
		$rp = $rps[0]

		Assert-True { $rp.SourceResourceId -match $containerSubscriptionId };

		# OLR (Replace Existing): no -TargetResourceGroupName/-TargetSubscriptionId; storage resolved in the
		# VM's sub from rp.SourceResourceId. Wait via -Job (not piped) - piping the restore cmdlet directly
		# into Wait resets the shared Logger.
		$restoreJob = Restore-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-VaultLocation $vault.Location `
			-RecoveryPoint $rp `
			-StorageAccountName $saName `
			-StorageAccountResourceGroupName $saResourceGroupName

		$restoreJob = Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID -Job $restoreJob

		Assert-True { $restoreJob.Status -eq "Completed" };

		# CSB job detail exposes ContainerSubscriptionId (from extendedInfo).
		$restoreJobDetail = Get-AzRecoveryServicesBackupJobDetail -VaultId $vault.ID -Job $restoreJob
		Assert-True { $restoreJobDetail.ContainerSubscriptionId -eq $containerSubscriptionId };
	}
	finally
	{
		# Cleanup: disable protection with delete-backup-data, then delete the fresh vault (Remove-AzRecoveryServicesVault purges the soft-deleted item; the vault has AlwaysOn soft delete).
		if ($vault -ne $null)
		{
			$cleanupItem = Get-AzRecoveryServicesBackupItem `
				-BackupManagementType AzureVM -WorkloadType AzureVM -VaultId $vault.ID `
				| Where-Object { $_.Name -like "*;$vmResourceGroupName;$vmName" } | Select-Object -First 1
			if ($cleanupItem -ne $null)
			{
				Disable-AzRecoveryServicesBackupProtection `
					-VaultId $vault.ID `
					-Item $cleanupItem `
					-RemoveRecoveryPoints -Force
			}
			Remove-AzRecoveryServicesVault -Vault $vault
		}
	}
}
