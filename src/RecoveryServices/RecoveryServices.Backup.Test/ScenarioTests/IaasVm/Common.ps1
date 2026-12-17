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

function Create-VM(
	[string] $resourceGroupName, 
	[string] $location, 
	[int] $nick = 0)
{
	$suffix = $(Get-RandomSuffix 5) + $nick
	$vmName = "PSTestVM" + $suffix

	$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName -ErrorAction Ignore

	if ($vm -eq $null)
	{
		$subnetConfigName = "PSTestSNC" + $suffix
		$subnetConfig = New-AzVirtualNetworkSubnetConfig -Name $subnetConfigName -AddressPrefix 192.168.1.0/24

		$vnetName = "PSTestVNET" + $suffix
		$vnet = New-AzVirtualNetwork -ResourceGroupName $resourceGroupName -Location $location `
			-Name $vnetName -AddressPrefix 192.168.0.0/16 -Subnet $subnetConfig -Force

		$pipName = "pstestpublicdns" + $suffix
		$pip = New-AzPublicIpAddress -ResourceGroupName $resourceGroupName -Location $location `
			-AllocationMethod Static -IdleTimeoutInMinutes 4 -Name $pipName -Force

		$nsgRuleRDPName = "PSTestNSGRuleRDP" + $suffix
		$nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name $nsgRuleRDPName  -Protocol Tcp `
			-Direction Inbound -Priority 1000 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * `
			-DestinationPortRange 3389 -Access Allow

		$nsgRuleWebName = "PSTestNSGRuleWeb" + $suffix
		$nsgRuleWeb = New-AzNetworkSecurityRuleConfig -Name $nsgRuleWebName  -Protocol Tcp `
			-Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * `
			-DestinationPortRange 80 -Access Allow

		$nsgName = "PSTestNSG" + $suffix
		$nsg = New-AzNetworkSecurityGroup -ResourceGroupName $resourceGroupName -Location $location `
			-Name $nsgName -SecurityRules $nsgRuleRDP,$nsgRuleWeb -Force

		$nicName = "PSTestNIC" + $suffix
		$nic = New-AzNetworkInterface -Name $nicName -ResourceGroupName $resourceGroupName -Location $location `
			-SubnetId $vnet.Subnets[0].Id -PublicIpAddressId $pip.Id -NetworkSecurityGroupId $nsg.Id -Force

		$UserName='demouser'
		$PasswordString = $(Get-RandomSuffix 12)
		$Password=$PasswordString + "Aa." | ConvertTo-SecureString -Force -AsPlainText
		$Credential=New-Object PSCredential($UserName,$Password)

		$tags = @{"MabUsed"="Yes"}
		$tags += @{"Owner"="sarath"}
		$tags += @{"Purpose"="PSTest"}
		$tags += @{"AutoShutDown"="No"}
		$tags += @{"DeleteBy"="06-2022"}

		$vmConfig = New-AzVMConfig -VMName $vmName -VMSize Standard_D1_v2 | `
			Set-AzVMOperatingSystem -Windows -ComputerName $vmName -Credential $Credential | `
			Set-AzVMSourceImage -PublisherName MicrosoftWindowsServer -Offer WindowsServer `
			-Skus 2016-Datacenter -Version latest | Add-AzVMNetworkInterface -Id $nic.Id

		New-AzVM -ResourceGroupName $resourceGroupName -Location $location -VM $vmConfig -Tag $tags | Out-Null
		$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
	}

	return $vm
}


function Create-UnmanagedVM(
	[string] $resourceGroupName,
	[string] $location,
	[string] $saname,
	[int] $nick = 0)
{
	$suffix = $(Get-RandomSuffix 5) + $nick
	$vmName = "PSTestVM" + $suffix

	$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName -ErrorAction Ignore

	if ($vm -eq $null)
	{
		$subnetConfigName = "PSTestSNC" + $suffix
		$subnetConfig = New-AzVirtualNetworkSubnetConfig -Name $subnetConfigName -AddressPrefix 192.168.1.0/24


		$vnetName = "PSTestVNET" + $suffix
		$vnet = New-AzVirtualNetwork -ResourceGroupName $resourceGroupName -Location $location `
			-Name $vnetName -AddressPrefix 192.168.0.0/16 -Subnet $subnetConfig -Force

		$pipName = "pstestpublicdns" + $suffix
		$pip = New-AzPublicIpAddress -ResourceGroupName $resourceGroupName -Location $location `
			-AllocationMethod Static -IdleTimeoutInMinutes 4 -Name $pipName -Force


		$nsgRuleRDPName = "PSTestNSGRuleRDP" + $suffix
		$nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name $nsgRuleRDPName  -Protocol Tcp `
			-Direction Inbound -Priority 1000 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * `
			-DestinationPortRange 3389 -Access Allow

		$nsgRuleWebName = "PSTestNSGRuleWeb" + $suffix
		$nsgRuleWeb = New-AzNetworkSecurityRuleConfig -Name $nsgRuleWebName  -Protocol Tcp `
			-Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * `
			-DestinationPortRange 80 -Access Allow

		$nsgName = "PSTestNSG" + $suffix
		$nsg = New-AzNetworkSecurityGroup -ResourceGroupName $resourceGroupName -Location $location `
			-Name $nsgName -SecurityRules $nsgRuleRDP,$nsgRuleWeb -Force


		$nicName = "PSTestNIC" + $suffix
		$nic = New-AzNetworkInterface -Name $nicName -ResourceGroupName $resourceGroupName -Location $location `
			-SubnetId $vnet.Subnets[0].Id -PublicIpAddressId $pip.Id -NetworkSecurityGroupId $nsg.Id -Force

		$UserName='demouser'
		$PasswordString = $(Get-RandomSuffix 12)
		$Password=$PasswordString| ConvertTo-SecureString -Force -AsPlainText
		$Credential=New-Object PSCredential($UserName,$Password)


		$vmsize = "Standard_D1"
		$vm = New-AzVMConfig -VMName $vmName -VMSize $vmSize
		$pubName = "MicrosoftWindowsServer"
		$offerName = "WindowsServer"
		$skuName = "2016-Datacenter"
		$vm = Set-AzVMOperatingSystem -VM $vm -Windows -ComputerName $vmName -Credential $Credential
		$vm = Set-AzVMSourceImage -VM $vm -PublisherName $pubName -Offer $offerName -Skus $skuName -Version "latest" 
		$vm = Add-AzVMNetworkInterface -VM $vm -Id $NIC.Id 

		$tags = @{"MabUsed"="Yes"}
		$tags += @{"Owner"="sarath"}
		$tags += @{"Purpose"="PSTest"}
		$tags += @{"AutoShutDown"="No"}
		$tags += @{"DeleteBy"="06-2022"}

		$sa = Get-AzStorageAccount -ResourceGroupName $resourceGroupName -Name $saname
		$diskName = "mydisk"
		$OSDiskUri = $sa.PrimaryEndpoints.Blob.ToString() + "vhds/" + $diskName? + ".vhd"

		$vm = Set-AzVMOSDisk -VM $vm -Name $diskName -VhdUri $OSDiskUri -CreateOption fromImage

		New-AzVM -ResourceGroupName $resourceGroupName -Location $location -VM $vm -Tag $tags | Out-Null
	}

	return $vm
}

function Create-GalleryVM(
	[string] $resourceGroupName, 
	[string] $location, 
	[int] $nick = 0)
{
	$suffix = $(Get-RandomSuffix 5) + $nick
	$vmName = "PSTestGVM" + $suffix

	$vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName -ErrorAction Ignore

	if ($vm -eq $null)
	{
		$subnetConfigName = "PSTestSNC" + $suffix
		$vnetName = "PSTestVNET" + $suffix
		$pipName = "pstestpublicdns" + $suffix
		$nsgName = "PSTestNSG" + $suffix
		$dnsLabel = "pstestdnslabel" + "-" + $suffix

		$UserName='demouser'
		$PasswordString = $(Get-RandomSuffix 12)
		$Password=$PasswordString| ConvertTo-SecureString -Force -AsPlainText
		$Credential=New-Object PSCredential($UserName,$Password)

		$vm = New-AzVm `
			-ResourceGroupName $resourceGroupName `
			-Name $vmName `
			-Location $location `
			-SubnetName $subnetConfigName `
			-SecurityGroupName $nsgName `
			-PublicIpAddressName $pipName `
			-ImageName "MicrosoftWindowsServer:WindowsServer:2012-R2-Datacenter:latest" `
			-Credential $Credential `
			-DomainNameLabel $dnsLabel
	}

	return $vm
}

 function Cleanup-ResourceGroup(
	[string] $resourceGroupName)
{
	$resourceGroup = Get-AzResourceGroup -Name $resourceGroupName -ErrorAction Ignore
 	if ($resourceGroup -ne $null)
	{
		# Cleanup Vaults
		$vaults = Get-AzRecoveryServicesVault -ResourceGroupName $resourceGroupName
		foreach ($vault in $vaults)
		{
			Delete-Vault $vault
		}
	
		# Cleanup RG. This cleans up all VMs and Storage Accounts.
		Remove-AzResourceGroup -Name $resourceGroupName -Force
	}
}

function Delete-Vault($vault)
{
	$containers = Get-AzRecoveryServicesBackupContainer `
		-VaultId $vault.ID `
		-ContainerType AzureVM
	foreach ($container in $containers)
	{
		$items = Get-AzRecoveryServicesBackupItem `
			-VaultId $vault.ID `
			-Container $container `
			-WorkloadType AzureVM
		foreach ($item in $items)
		{
			Disable-AzRecoveryServicesBackupProtection `
				-VaultId $vault.ID `
				-Item $item `
				-RemoveRecoveryPoints -Force
		}
	}

	try {
		$remove = Remove-AzRecoveryServicesVault -Vault $vault
	}
	catch {
		if ($_.Exception.Message -like "*NotFound*" -or $_.Exception.Message -like "*not found*") {
			# Vault not found - continue silently as it's already deleted
			Write-Verbose "Vault $($vault.Name) not found - already deleted or doesn't exist"
		}
		else {
			# Re-throw other errors
			throw
		}
	}
}

function Delete-VM(
	[string] $rgName,
	[string] $vmName)
{
	Remove-AzVM -ResourceGroupName $rgName -Name $vmName -Force
}

function Delete-AllDisks(
	[string] $resourceGroupName,
	[string] $diskName)
{
	$disks = Get-AzDisk -ResourceGroupName $resourceGroupName | where { $_.Name -match $diskName }

	foreach ($disk in $disks){
		Remove-AzDisk -ResourceGroupName $resourceGroupName -DiskName $disk.Name -Force
	}
}

# Creates the restore staging storage account through ARM. The subscription policy needs allowBlobPublicAccess,
# publicNetworkAccess and the tags below, which the 2017-10-01 New-AzStorageAccount in AzureRM.Storage.ps1 can't set.
function Create-PolicyCompliantSA(
	[string] $resourceGroupName,
	[string] $location)
{
	$name = ("PSTestSA" + @(Get-RandomSuffix)).ToLower()
	$subscriptionId = (Get-AzContext).Subscription.Id
	$payload = @{
		location = $location
		kind = "StorageV2"
		sku = @{ name = "Standard_LRS" }
		tags = @{"DisableLocalAuth"="False";"Reason"="Testing";"ETA"="12-2099";"Owner"="singhprab";"IsMABUsed"="Yes";"Purpose"="Testing";"DeleteBy"="12-2099"}
		properties = @{
			allowSharedKeyAccess = $true
			allowBlobPublicAccess = $false
			publicNetworkAccess = "Disabled"
			minimumTlsVersion = "TLS1_2"
			networkAcls = @{ defaultAction = "Deny"; bypass = "AzureServices" }
		}
	} | ConvertTo-Json -Depth 5

	$response = Invoke-AzRestMethod -Method PUT -WaitForCompletion -ErrorAction Stop `
		-Path "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/providers/Microsoft.Storage/storageAccounts/$($name)?api-version=2023-05-01" `
		-Payload $payload
	$null = Assert-True { $response.StatusCode -eq 200 }

	return $name
}

# Returns the managed disk IDs of a VM keyed by LUN, with -1 for the OS disk
function Get-VMDiskIdsByLun($vm)
{
	$diskIds = @{}
	$diskIds[-1] = $vm.StorageProfile.OsDisk.ManagedDisk.Id
	foreach ($dataDisk in $vm.StorageProfile.DataDisks)
	{
		$diskIds[[int]$dataDisk.Lun] = $dataDisk.ManagedDisk.Id
	}
	return $diskIds
}

# Returns the "Restored disk(s)" entry of a restore job, sorted and comma separated
function Get-RestoredDiskNames($vault, $restoreJob)
{
	$restoreJobDetail = Get-AzRecoveryServicesBackupJobDetail -VaultId $vault.ID -Job $restoreJob
	return (@($restoreJobDetail.Properties["Restored disk(s)"].Split(";") | foreach { $_.Trim() }) | sort) -join ","
}

# Runs ALR, RestoreDisks and OLR with a disk selection against a VM whose recovery point has the
# OS disk and data disks at LUN 0 and 1. LUN -1 identifies the OS disk.
# $targetResourceGroupName must be empty so the disks created by RestoreDisks can be counted.
function Validate-SelectiveDiskRestore(
	$vault,
	$rp,
	[string] $resourceGroupName,
	[string] $vmName,
	[string] $saName,
	[string] $targetResourceGroupName)
{
	$targetVMName = "PSTestALRVM"
	$vnet = Get-AzVirtualNetwork -ResourceGroupName $resourceGroupName

	# Job details list the source names of the restored disks under "Restored disk(s)", in no fixed order
	$sourceVM = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
	$sourceDiskIds = Get-VMDiskIdsByLun $sourceVM
	$sourceDiskNames = @{}
	$sourceDiskNames[-1] = $sourceVM.StorageProfile.OsDisk.Name
	foreach ($dataDisk in $sourceVM.StorageProfile.DataDisks)
	{
		$sourceDiskNames[[int]$dataDisk.Lun] = $dataDisk.Name
	}

	# ALR with only the OS disk.
	# Wait via -Job (not piped) - piping the restore cmdlet directly into Wait resets the shared Logger.
	$alrLuns = @(-1)
	$restoreJobALR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
		-RecoveryPoint $rp -StorageAccountName $saName -StorageAccountResourceGroupName $resourceGroupName `
		-TargetResourceGroupName $resourceGroupName -TargetVMName $targetVMName -TargetVNetName $vnet.Name `
		-TargetVNetResourceGroup $resourceGroupName -TargetSubnetName $vnet.Subnets[0].Name `
		-RestoreDiskList ($alrLuns | foreach { "$_" })
	$restoreJobALR = Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID -Job $restoreJobALR

	Assert-True { $restoreJobALR.Status -eq "Completed" }
	Assert-True { (Get-RestoredDiskNames $vault $restoreJobALR) -eq ((@($alrLuns | foreach { $sourceDiskNames[$_] }) | sort) -join ",") }

	# The new VM has exactly the requested data LUNs, and every requested disk is a new disk, not the source disk
	$alrVM = Get-AzVM -ResourceGroupName $resourceGroupName -Name $targetVMName
	$alrDiskIds = Get-VMDiskIdsByLun $alrVM
	Assert-True { ((@($alrVM.StorageProfile.DataDisks | foreach { [int]$_.Lun }) | sort) -join ",") -eq ((@($alrLuns | where { $_ -ne -1 }) | sort) -join ",") }
	foreach ($lun in $alrLuns)
	{
		Assert-True { $alrDiskIds[$lun] -ne $null }
		Assert-True { $alrDiskIds[$lun] -ne $sourceDiskIds[$lun] }
	}

	# RestoreDisks with the OS disk and LUN 1, only those two disks are created along with the VM template
	$rdLuns = @(-1, 1)
	$restoreJobRD = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
		-RecoveryPoint $rp -StorageAccountName $saName -StorageAccountResourceGroupName $resourceGroupName `
		-TargetResourceGroupName $targetResourceGroupName `
		-RestoreDiskList ($rdLuns | foreach { "$_" })
	$restoreJobRD = Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID -Job $restoreJobRD

	Assert-True { $restoreJobRD.Status -eq "Completed" }
	Assert-True { (Get-RestoredDiskNames $vault $restoreJobRD) -eq ((@($rdLuns | foreach { $sourceDiskNames[$_] }) | sort) -join ",") }

	$restoreJobDetailRD = Get-AzRecoveryServicesBackupJobDetail -VaultId $vault.ID -Job $restoreJobRD
	Assert-False { [string]::IsNullOrWhiteSpace($restoreJobDetailRD.Properties["Config Blob Uri"]) }
	Assert-False { [string]::IsNullOrWhiteSpace($restoreJobDetailRD.Properties["Create VM Template Blob Uri"]) }

	$restoredDisks = @(Get-AzDisk -ResourceGroupName $targetResourceGroupName)
	Assert-True { $restoredDisks.Count -eq 2 }
	Assert-True { @($restoredDisks | where { $_.Name -like "*-osdisk-*" }).Count -eq 1 }
	Assert-True { @($restoredDisks | where { $_.Name -like "*-datadisk-001-*" }).Count -eq 1 }

	# Data-only RestoreDisks with LUN 0, only that disk is created and no VM template is generated
	$rdDataLuns = @(0)
	$restoreJobRDData = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
		-RecoveryPoint $rp -StorageAccountName $saName -StorageAccountResourceGroupName $resourceGroupName `
		-TargetResourceGroupName $targetResourceGroupName `
		-RestoreDiskList ($rdDataLuns | foreach { "$_" })
	$restoreJobRDData = Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID -Job $restoreJobRDData

	Assert-True { $restoreJobRDData.Status -eq "Completed" }
	Assert-True { (Get-RestoredDiskNames $vault $restoreJobRDData) -eq ((@($rdDataLuns | foreach { $sourceDiskNames[$_] }) | sort) -join ",") }

	$restoreJobDetailRDData = Get-AzRecoveryServicesBackupJobDetail -VaultId $vault.ID -Job $restoreJobRDData
	Assert-True { [string]::IsNullOrWhiteSpace($restoreJobDetailRDData.Properties["Create VM Template Blob Uri"]) }

	$newDisks = @(Get-AzDisk -ResourceGroupName $targetResourceGroupName | where { $restoredDisks.Id -notcontains $_.Id })
	Assert-True { $newDisks.Count -eq 1 }
	Assert-True { $newDisks[0].Name -like "*-datadisk-000-*" }

	# OLR with data disks at LUN 0 and 1 only, the OS disk and LUN 2 stay attached unchanged
	$olrLuns = @(0, 1)
	$vmBeforeOLR = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
	$diskIdsBeforeOLR = Get-VMDiskIdsByLun $vmBeforeOLR

	$restoreJobOLR = Restore-AzRecoveryServicesBackupItem -VaultId $vault.ID -VaultLocation $vault.Location `
		-RecoveryPoint $rp -StorageAccountName $saName -StorageAccountResourceGroupName $resourceGroupName `
		-RestoreDiskList ($olrLuns | foreach { "$_" })
	$restoreJobOLR = Wait-AzRecoveryServicesBackupJob -VaultId $vault.ID -Job $restoreJobOLR

	Assert-True { $restoreJobOLR.Status -eq "Completed" }
	Assert-True { (Get-RestoredDiskNames $vault $restoreJobOLR) -eq ((@($olrLuns | foreach { $sourceDiskNames[$_] }) | sort) -join ",") }

	$vmAfterOLR = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
	$diskIdsAfterOLR = Get-VMDiskIdsByLun $vmAfterOLR

	# LUNs after the restore are the LUNs from before plus the requested ones
	Assert-True { ((@($diskIdsAfterOLR.Keys) | sort) -join ",") -eq ((@($diskIdsBeforeOLR.Keys) + $olrLuns | sort -Unique) -join ",") }
	foreach ($lun in $diskIdsBeforeOLR.Keys)
	{
		if ($olrLuns -contains $lun)
		{
			Assert-True { $diskIdsAfterOLR[$lun] -ne $null }
			Assert-True { $diskIdsAfterOLR[$lun] -ne $diskIdsBeforeOLR[$lun] }
		}
		else
		{
			Assert-True { $diskIdsAfterOLR[$lun] -eq $diskIdsBeforeOLR[$lun] }
		}
	}

	# The VM is running after OLR, the power state can take a few minutes to be reported
	$powerState = $null
	for ($i = 0; $i -lt 10; $i++)
	{
		$vmStatus = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName -Status
		$powerState = ($vmStatus.Statuses | where { $_.Code -like "PowerState/*" } | select -First 1).Code
		if ($powerState -eq "PowerState/running")
		{
			break
		}
		Start-TestSleep -Seconds 30
	}
	Assert-True { $powerState -eq "PowerState/running" }
}

function Enable-Protection(
	$vault, 
	$vm,
	[string] $resourceGroupName = "")
{
    # Sleep to give the service time to add the default policy to the vault
    Start-TestSleep -Seconds 5
	$container = Get-AzRecoveryServicesBackupContainer `
		-VaultId $vault.ID `
		-ContainerType AzureVM `
		-FriendlyName $vm.Name;

	if($resourceGroupName -eq "")
	{
		$resourceGroupName = $vm.ResourceGroupName
	}

	if ($container -eq $null -or $container.Status -ne "Registered")
	{
		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID `
			-Name "DefaultPolicy";

		if($container -ne $null -and $container.Status -eq "SoftDeleted"){
			$item = Get-AzRecoveryServicesBackupItem `
			  -VaultId $vault.ID `
			  -Container $container `
			  -WorkloadType AzureVM `
			  -Name $vm.Name

			if ($item.ProtectionState -eq "ProtectionStopped")
			{
				Undo-AzRecoveryServicesBackupItemDeletion -Item $item -VaultId $vault.ID -Force
			}
		}
	
		Enable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Policy $policy `
			-Name $vm.Name `
			-ResourceGroupName $resourceGroupName | Out-Null

		$container = Get-AzRecoveryServicesBackupContainer `
			-VaultId $vault.ID `
			-ContainerType AzureVM `
			-FriendlyName $vm.Name;
	}
	
	$item = Get-AzRecoveryServicesBackupItem `
		-VaultId $vault.ID `
		-Container $container `
		-WorkloadType AzureVM `
		-Name $vm.Name

	if ($item -eq $null -or $item.ProtectionState -eq "ProtectionStopped")
	{
		if ($item.ProtectionState -eq "ProtectionStopped")
		{
			Undo-AzRecoveryServicesBackupItemDeletion -Item $item -VaultId $vault.ID -Force
		}

		$policy = Get-AzRecoveryServicesBackupProtectionPolicy `
			-VaultId $vault.ID `
			-Name "DefaultPolicy";

		Enable-AzRecoveryServicesBackupProtection `
			-VaultId $vault.ID `
			-Policy $policy `
			-Name $vm.Name `
			-ResourceGroupName $resourceGroupName | Out-Null

		$item = Get-AzRecoveryServicesBackupItem `
		-VaultId $vault.ID `
		-Container $container `
		-WorkloadType AzureVM `
		-Name $vm.Name
	}

	return $item
}