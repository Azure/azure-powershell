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
Test Virtual Machines
.DESCRIPTION
SmokeTest
#>
function Test-VirtualMachine
{
    param ($loc, [bool] $hasManagedDisks = $false)
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        if ($loc -eq $null)
        {
            $loc = Get-ComputeVMLocation;
        }
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;


        if($hasManagedDisks -eq $false)
        {
            $osDiskName = 'osDisk';
            $osDiskCaching = 'ReadWrite';
            $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
            $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
            $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
            $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

            $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

            $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
            $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
            $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
            $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

            Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
            Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
            Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
            Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
            Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
            Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
            Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
            Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
            Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
            Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
            Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
            Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;
        }
        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Create-ComputeVMImageObject -loc "eastus2euap" -publisherName "MicrosoftWindowsServer" -offer "WindowsServer" -skus "2012-R2-Datacenter" -version "4.127.20180315";
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname -DisplayHint Expand;

        # VM Expand output
        $a = $vm1 | Out-String;
        Write-Verbose("Get-AzVM output:");
        Write-Verbose($a);
        Assert-NotNull $a
        Assert-True {$a.Contains("Sku");}

        # VM Compact output
        $vm1.DisplayHint = "Compact";
        $a = $vm1 | Out-String;
        Assert-NotNull $a
        Assert-False {$a.Contains("Sku");}

        # Table format output
        $a = $vm1 | Format-Table | Out-String;
        Write-Verbose("Get-AzVM | Format-Table output:");
        Write-Verbose($a);

        Assert-NotNull $vm1.VmId;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        Assert-AreEqual "BGInfo" $vm1.Extensions[0].VirtualMachineExtensionType
        Assert-AreEqual "Microsoft.Compute" $vm1.Extensions[0].Publisher

        $job = Start-AzVM -Id $vm1.Id -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;
        $st = $job | Receive-Job;
        Verify-PSComputeLongRunningOperation $st;

        $job = Restart-AzVM -Id $vm1.Id -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;
        $st = $job | Receive-Job;
        Verify-PSComputeLongRunningOperation $st;

        $job = Stop-AzVM -Id $vm1.Id -Force -StayProvisioned -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;
        $st = $job | Receive-Job;
        Verify-PSComputeLongRunningOperation $st;

        # Update
        $p.Location = $vm1.Location;
        Update-AzVM -ResourceGroupName $rgname -VM $p;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $null $vm2.Zones;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm2.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        $vms = Get-AzVM -ResourceGroupName $rgname;
        $a = $vms | Out-String;
        Write-Verbose("Get-AzVM (List) output:");
        Write-Verbose($a);
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        $wildcardRgQuery = ($rgname -replace ".$") + "*"
        $wildcardNameQuery = ($vmname -replace ".$") + "*"

        $vms = Get-AzVM;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-AreNotEqual $vms $null;

        $vms = Get-AzVM -ResourceGroupName $wildcardRgQuery;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        $vms = Get-AzVM -Name $vmname;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        $vms = Get-AzVM -Name $wildcardNameQuery;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        $vms = Get-AzVM -ResourceGroupName $wildcardRgQuery -Name $vmname;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        $vms = Get-AzVM -ResourceGroupName $wildcardRgQuery -Name $wildcardNameQuery;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        $vms = Get-AzVM -ResourceGroupName $rgname -Name $wildcardNameQuery;
        $a = $vms | Out-String;
        Assert-NotNull $a
        Assert-True{$a.Contains("NIC");}
        Assert-AreNotEqual $vms $null;

        Assert-NotNull $vms[0]
        # VM Compact output
        $a = $vms[0] | Format-Custom | Out-String;
        Assert-NotNull $a
        Assert-False {$a.Contains("Sku");}

        # VM Expand output
        $vms[0].DisplayHint = "Expand";
        $a = $vms[0] | Format-Custom | Out-String;
        Assert-NotNull $a
        Assert-True {$a.Contains("Sku");}

        # Remove All VMs
        $job = Get-AzVM -ResourceGroupName $rgname | Remove-AzVM -ResourceGroupName $rgname -Force -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;
        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreEqual $vms $null;

        # Availability Set
        $asetName = 'aset' + $rgname;
        $asetSkuName = 'Classic';
        $UD = 3;
        $FD = 3;
        if($hasManagedDisks -eq $true)
        {
            $asetSkuName = 'Aligned';
            $FD = 2;
        }

        New-AzAvailabilitySet -ResourceGroupName $rgname -Name $asetName -Location $loc -PlatformUpdateDomainCount $UD -PlatformFaultDomainCount $FD -Sku $asetSkuName;

        $asets = Get-AzAvailabilitySet -ResourceGroupName $rgname;
        Assert-NotNull $asets;
        Assert-AreEqual $asetName $asets[0].Name;

        $aset = Get-AzAvailabilitySet -ResourceGroupName $rgname -Name $asetName;
        Assert-NotNull $aset;
        Assert-AreEqual $asetName $aset.Name;
        Assert-AreEqual $UD $aset.PlatformUpdateDomainCount;
        Assert-AreEqual $FD $aset.PlatformFaultDomainCount;
        Assert-AreEqual $asetSkuName $aset.Sku;
        Assert-NotNull $asets[0].RequestId;
        Assert-NotNull $asets[0].StatusCode;

        $subId = Get-SubscriptionIdFromResourceGroup $rgname;

        $asetId = ('/subscriptions/' + $subId + '/resourceGroups/' + $rgname + '/providers/Microsoft.Compute/availabilitySets/' + $asetName);
        $vmname2 = $vmname + '2';
        $p2 = New-AzVMConfig -VMName $vmname2 -VMSize $vmsize -AvailabilitySetId $asetId -SecurityType $stnd;
        $p2.HardwareProfile = $p.HardwareProfile;
        $p2.OSProfile = $p.OSProfile;
        $p2.NetworkProfile = $p.NetworkProfile;
        $p2.StorageProfile = $p.StorageProfile;

        $p2.StorageProfile.DataDisks = $null;
        if($hasManagedDisks -eq $false)
        {
            $p2.StorageProfile.OsDisk.Vhd.Uri = "https://$stoname.blob.core.windows.net/test/os2.vhd";
        }
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p2;

        $vm2 = Get-AzVM -Name $vmname2 -ResourceGroupName $rgname;
        Assert-NotNull $vm2;
        $vm2_out = $vm2 | Out-String
        Assert-True {$vm2_out.Contains("AvailabilitySetReference")};
        Assert-AreEqual $vm2.AvailabilitySetReference.Id $asetId;
        Assert-True { $vm2.ResourceGroupName -eq $rgname }

        # Remove
        $st = Remove-AzVM -Id $vm2.Id -Force;
        Verify-PSComputeLongRunningOperation $st;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineInEdgeZone
{
    $ResourceGroup = Get-ComputeTestResourceName;
    $LocationName = "eastus2euap";
    $EdgeZone = "microsoftrrdclab1";
    $VMName = "MyVM";

    try
    {
        New-AzResourceGroup -Name $ResourceGroup -Location $LocationName -Force;

        $VMLocalAdminUser = "LocalAdminUser";
        $VMLocalAdminSecurePassword = ConvertTo-SecureString $PLACEHOLDER -AsPlainText -Force;

        $VMSize = "Standard_B1ls";
        $ComputerName = "MyComputer";
        $NetworkName = "MyNet";
        $NICName = "MyNIC";
        $SubnetName = "MySubnet";
        $SubnetAddressPrefix = "10.0.0.0/24";
        $VnetAddressPrefix = "10.0.0.0/16";

        $SingleSubnet = New-AzVirtualNetworkSubnetConfig -Name $SubnetName -AddressPrefix $SubnetAddressPrefix;
        $Vnet = New-AzVirtualNetwork -Name $NetworkName -ResourceGroupName $ResourceGroup -Location $LocationName -EdgeZone $EdgeZone -AddressPrefix $VnetAddressPrefix -Subnet $SingleSubnet;
        $NIC = New-AzNetworkInterface -Name $NICName -ResourceGroupName $ResourceGroup -Location $LocationName -EdgeZone $EdgeZone -SubnetId $Vnet.Subnets[0].Id;

        $Credential = New-Object System.Management.Automation.PSCredential ($VMLocalAdminUser, $VMLocalAdminSecurePassword);

        $securityTypeStnd = "Standard";
        $VirtualMachine = New-AzVMConfig -VMName $VMName -VMSize $VMSize -SecurityType $securityTypeStnd;
        $VirtualMachine = Set-AzVMOperatingSystem -VM $VirtualMachine -Windows -ComputerName $ComputerName -Credential $Credential -ProvisionVMAgent -EnableAutoUpdate;
        $VirtualMachine = Add-AzVMNetworkInterface -VM $VirtualMachine -Id $NIC.Id;
        $VirtualMachine = Set-AzVMSourceImage -VM $VirtualMachine -PublisherName 'MicrosoftWindowsServer' -Offer 'WindowsServer' -Skus '2016-DataCenter' -Version 'latest';

        New-AzVM -ResourceGroupName $ResourceGroup -Location $LocationName -EdgeZone $EdgeZone -VM $VirtualMachine;

        $vm = Get-AzVm -ResourceGroupName $ResourceGroup -Name $VMName

        Assert-AreEqual $vm.ExtendedLocation.Name $EdgeZone;

         # validate that extendedlocation is propagated correctly in this cmdlet
        Update-AzVM -VM $vm -ResourceGroupName $ResourceGroup;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $ResourceGroup;
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachinePiping
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOSDisk -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage `
             | Add-AzVMDataDisk -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty `
             | Add-AzVMDataDisk -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred;

        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        Assert-AreEqual $vm1.Extensions[0].AutoUpgradeMinorVersion $true;
        Assert-AreEqual $vm1.Extensions[0].Publisher "Microsoft.Compute"
        Assert-AreEqual $vm1.Extensions[0].VirtualMachineExtensionType "BGInfo";

        $st = Get-AzVM -ResourceGroupName $rgname | Start-AzVM;
        Verify-PSComputeLongRunningOperation $st;
        $st = Get-AzVM -ResourceGroupName $rgname | Restart-AzVM;
        Verify-PSComputeLongRunningOperation $st;
        $st = Get-AzVM -ResourceGroupName $rgname | Stop-AzVM -Force -StayProvisioned;
        Verify-PSComputeLongRunningOperation $st;

        # Update VM
        Get-AzVM -ResourceGroupName $rgname -Name $vmname `
        | Add-AzVMDataDisk -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty `
        | Update-AzVM;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 3;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        Get-AzVM -ResourceGroupName $rgname | Stop-AzVM -Force;
        Get-AzVM -ResourceGroupName $rgname | Set-AzVM -Generalize;

        $dest = Get-ComputeTestResourceName;
        $templatePath = Join-Path $TestOutputRoot "template.txt";
        $job = Get-AzVM -ResourceGroupName $rgname | Save-AzVMImage -DestinationContainerName $dest -VHDNamePrefix 'pslib' -Overwrite -Path $templatePath -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;
        $st = $job | Receive-Job;
        Verify-PSComputeLongRunningOperation $st;

        $template = Get-Content $templatePath;
        Assert-True { $template[1].Contains("$schema"); }

        # Remove All VMs
        Get-AzVM -ResourceGroupName $rgname | Remove-AzVM -Force;
        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreEqual $vms $null;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Update Virtual Machines without NIC (Negative Test)
#>
function Test-VirtualMachineUpdateWithoutNic
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        # $vmsize = 'Standard_A4';
        $vmsize = "Standard_DS2_v2";
        $vmname = 'vm' + $rgname;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOSDisk -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage `
             | Add-AzVMDataDisk -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty `
             | Add-AzVMDataDisk -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred;

        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = Set-AzVMSourceImage -VM $p -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest';
        # $job = $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc -AsJob;
        $job = New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p -AsJob;

        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        Assert-AreEqual $vm1.Extensions[0].AutoUpgradeMinorVersion $true;
        Assert-AreEqual $vm1.Extensions[0].Publisher "Microsoft.Compute";
        Assert-AreEqual $vm1.Extensions[0].VirtualMachineExtensionType "BGInfo";

        # Update VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname | Remove-AzVMNetworkInterface;

        Assert-ThrowsContains { Update-AzVM -ResourceGroupName $rgname -VM $vm; } "must have at least one network interface"
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}


<#
.SYNOPSIS
Test Virtual Machine Size and Usage
#>
function Test-VirtualMachineList
{
    $s1 = Get-AzVM;
    $s2 = Get-AzVM;

    if ($s2 -ne $null)
    {
        Assert-NotNull $s2[0].Id;
    }
}

<#
.SYNOPSIS
Test Virtual Machine Size and Usage
#>
function Test-VirtualMachineImageList
{
    # Setup
    $passed = $false;

    try
    {
        $locStr = Get-ComputeVMLocation;

        # List Tests
        $foundAnyImage = $false;
        $pubNames = Get-AzVMImagePublisher -Location $locStr | select -ExpandProperty PublisherName;
        $maxPubCheck = 3;
        $numPubCheck = 1;
        $pubNameFilter = '*Windows*';
        foreach ($pub in $pubNames)
        {
            # Filter Windows Images
            if (-not ($pub -like $pubNameFilter)) { continue; }

            $s2 = Get-AzVMImageOffer -Location $locStr -PublisherName $pub;
            if ($s2.Count -gt 0)
            {
                # Check "$maxPubCheck" publishers at most
                $numPubCheck = $numPubCheck + 1;
                if ($numPubCheck -gt $maxPubCheck) { break; }

                $offerNames = $s2 | select -ExpandProperty Offer;
                foreach ($offer in $offerNames)
                {
                    $s3 = Get-AzVMImageSku -Location $locStr -PublisherName $pub -Offer $offer;
                    if ($s3.Count -gt 0)
                    {
                        $skus = $s3 | select -ExpandProperty Skus;
                        foreach ($sku in $skus)
                        {
                            $s4 = Get-AzVMImage -Location $locStr -PublisherName $pub -Offer $offer -Sku $sku -Version "*";
                            if ($s4.Count -gt 0)
                            {
                                $versions = $s4 | select -ExpandProperty Version;

                                foreach ($ver in $versions)
                                {
                                    if ($ver -eq $null -or $ver -eq '') { continue; }
                                    $s6 = Get-AzVMImage -Location $locStr -PublisherName $pub -Offer $offer -Sku $sku -Version $ver;
                                    Assert-NotNull $s6;
                                    $s6;

                                    Assert-True { $versions -contains $ver };
                                    Assert-True { $versions -contains $s6.Name };

                                    $s6.Id;

                                    $foundAnyImage = $true;
                                }
                            }
                        }
                    }
                }
            }
        }

        Assert-True { $foundAnyImage };

        # Test Extension Image
        $foundAnyExtensionImage = $false;
        $pubNameFilter = '*Microsoft.Compute*';

        foreach ($pub in $pubNames)
        {
            # Filter Windows Images
            if (-not ($pub -like $pubNameFilter)) { continue; }

            $s1 = Get-AzVMExtensionImageType -Location $locStr -PublisherName $pub;
            $types = $s1 | select -ExpandProperty Type;
            if ($types.Count -gt 0)
            {
                foreach ($type in $types)
                {
                    $s2 = Get-AzVMExtensionImage -Location $locStr -PublisherName $pub -Type $type -FilterExpression "startswith(name,'1')" -Version "*";
                    $versions = $s2 | select -ExpandProperty Version;
                    foreach ($ver in $versions)
                    {
                        $s3 = Get-AzVMExtensionImage -Location $locStr -PublisherName $pub -Type $type -Version $ver;

                        Assert-NotNull $s3;
                        Assert-True { $s3.Version -eq $ver; }
                        $s3.Id;

                        $foundAnyExtensionImage = $true;
                    }
                }
            }
        }

        Assert-True { $foundAnyExtensionImage };

        # Test Piping
        $pubNameFilter = '*Microsoft*Windows*Server*';
        $imgs = Get-AzVMImagePublisher -Location $locStr | where { $_.PublisherName -like $pubNameFilter } | Get-AzVMImageOffer | Get-AzVMImageSku | Get-AzVMImage | Get-AzVMImage;
        Assert-True { $imgs.Count -gt 0 };

        $pubNameFilter = '*Microsoft.Compute*';
        $extimgs = Get-AzVMImagePublisher -Location $locStr | where { $_.PublisherName -like $pubNameFilter } | Get-AzVMExtensionImageType | Get-AzVMExtensionImage | Get-AzVMExtensionImage;
        Assert-True { $extimgs.Count -gt 0 };

        # Negative Tests
        # VM Images
        $s1 = Get-AzVMImagePublisher -Location $locStr;
        Assert-NotNull $s1;

        $publisherName = Get-ComputeTestResourceName;
        Assert-ThrowsContains { $s2 = Get-AzVMImageOffer -Location $locStr -PublisherName $publisherName; } "$publisherName was not found";

        $offerName = Get-ComputeTestResourceName;
        Assert-ThrowsContains { $s3 = Get-AzVMImageSku -Location $locStr -PublisherName $publisherName -Offer $offerName; } "was not found";

        $skusName = Get-ComputeTestResourceName;
        Assert-ThrowsContains { $s4 = Get-AzVMImage -Location $locStr -PublisherName $publisherName -Offer $offerName -Skus $skusName; } "was not found";
        $version = '1.0.0';
        Assert-ThrowsContains { $s6 = Get-AzVMImage -Location $locStr -PublisherName $publisherName -Offer $offerName -Skus $skusName -Version $version; } "was not found";

        # Extension Images
        $type = Get-ComputeTestResourceName;

        Assert-ThrowsContains { $s8 = Get-AzVMExtensionImageType -Location $locStr -PublisherName $publisherName; } "was not found";

        $passed = $true;
    }
    finally
    {
        #Assert-True { $passed };
    }
}

<#
.SYNOPSIS
Test Virtual Machine Size and Usage
#>
function Test-VirtualMachineSizeAndUsage
{
    # Setup
    $rgname = Get-ComputeTestResourceName
    $passed = $false;

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Availability Set
        $asetName = 'aset' + $rgname;
        New-AzAvailabilitySet -ResourceGroupName $rgname -Name $asetName -Location $loc;
        $aset = Get-AzAvailabilitySet -ResourceGroupName $rgname -Name $asetName;

        # VM Profile & Hardware
        $vmsize = "Standard_DS2_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -AvailabilitySetId $aset.Id;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage -DiskSizeInGB 200;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.OSDisk.DiskSizeGB 200;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Image Reference
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = Set-AzVMSourceImage -VM $p -PublisherName $imgRef.PublisherName -Offer $imgRef.Offer -Skus $imgRef.Skus -Version $imgRef.Version;
        Assert-NotNull $p.StorageProfile.ImageReference;
        Assert-Null $p.StorageProfile.SourceImageId;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        # Validate Disks
        Assert-AreEqual $vm.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $vm.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $vm.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $vm.StorageProfile.OSDisk.DiskSizeGB 200;
        Assert-AreEqual $vm.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $vm.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $vm.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $vm.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $vm.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $vm.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $vm.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $vm.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $vm.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # Test Sizes 
        # CASE 1: List Virtual Machine Sizes parameter set deprecated 
        # s1 = Get-AzVMSize -Location ($loc -replace ' ');
        # Assert-NotNull $s1;
        # Assert-NotNull $s1.RequestId;
        # Assert-NotNull $s1.StatusCode;
        # Validate-VirtualMachineSize $vmsize $s1;

        $s2 = Get-AzVMSize -ResourceGroupName $rgname -VMName $vmname;
        Assert-NotNull $s2;
        Validate-VirtualMachineSize $vmsize $s2;

        $asetName = $aset.Name;
        $s3 = Get-AzVMSize -ResourceGroupName $rgname -AvailabilitySetName $asetName;
        Assert-NotNull $s3;
        Validate-VirtualMachineSize $vmsize $s3;

        # Test Usage
        $u1 = Get-AzVMUsage -Location ($loc -replace ' ');

        $usageOutput = $u1 | Out-String;
        Write-Verbose("Get-AzVMUsage: ");
        Write-Verbose($usageOutput);
        $usageOutput =  $u1 | Out-String;
        Write-Verbose("Get-AzVMUsage | Format-Custom : ");
        $usageOutput =  $u1 | Format-Custom | Out-String;
        Write-Verbose($usageOutput);
        Validate-VirtualMachineUsage $u1;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

function Validate-VirtualMachineSize
{
    param([string] $vmSize, $vmSizeList)

    $count = 0;

    foreach ($item in $vmSizeList)
    {
        if ($item.Name -eq $vmSize)
        {
            $count = $count + 1;
        }
    }

    $valid = $count -eq 1;

    return $valid;
}

function Validate-VirtualMachineUsage
{
    param($vmUsageList)

    $valid = $true;

    foreach ($item in $vmUsageList)
    {
        Assert-NotNull $item;
        Assert-NotNull $item.Name;
        Assert-NotNull $item.Name.Value;
        Assert-NotNull $item.Name.LocalizedValue;
        Assert-True { $item.CurrentValue -le $item.Limit };
        Assert-NotNull $item.RequestId;
        Assert-NotNull $item.StatusCode;
    }

    return $valid;
}

<#
.SYNOPSIS
Test Virtual Machines with PIR v2
#>
function Test-VirtualMachinePIRv2
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Image Reference
        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);
        Assert-NotNull $p.StorageProfile.ImageReference;
        Assert-Null $p.StorageProfile.SourceImageId;

        # TODO: Remove Data Disks for now
        $p.StorageProfile.DataDisks = $null;

        # Virtual Machine
        # TODO: Still need to do retry for New-AzVM for SA, even it's returned in Get-.
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Remove
        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines Capture
#>
function Test-VirtualMachineCapture
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Image Reference
        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # TODO: Remove Data Disks for now
        $p.StorageProfile.DataDisks = $null;

        # Virtual Machine
        # TODO: Still need to do retry for New-AzVM for SA, even it's returned in Get-.
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Stop the VM before Capture
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -Force;

        Set-AzVM -Generalize -ResourceGroupName $rgname -Name $vmname;

        $dest = Get-ComputeTestResourceName;
        $templatePath = Join-Path $TestOutputRoot "template.txt";
        $st = Save-AzVMImage -ResourceGroupName $rgname -VMName $vmname -DestinationContainerName $dest -VHDNamePrefix 'pslib' -Overwrite -Path $templatePath;
        $template = Get-Content $templatePath;
        Assert-True { $template[1].Contains("$schema"); }
        Verify-PSComputeLongRunningOperation $st;

        # Remove
        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines Capture
#>
function Test-VirtualMachineCaptureNegative
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Image Reference
        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Capture the VM without stopping.
        Assert-ThrowsContains `
            {Set-AzVM -Generalize -ResourceGroupName $rgname -Name $vmname;} `
            "Please power off";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

function Test-VirtualMachineDataDisk
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";
        $dataDiskName1 = 'testDataDisk1';
        $dataDiskName2 = 'testDataDisk2';
        $dataDiskName3 = 'testDataDisk3';

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name $dataDiskName1 -Caching 'ReadOnly' -DiskSizeInGB 5 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name $dataDiskName2 -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name $dataDiskName3 -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name $dataDiskName3;

        $p = Set-AzVMDataDisk -VM $p -Name $dataDiskName1 -DiskSizeInGB 10;
        Assert-ThrowsContains { Set-AzVMDataDisk -VM $p -Name $dataDiskName3 -Caching 'ReadWrite'; } "not currently assigned for this VM";

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;

        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Name $dataDiskName1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].CreateOption 'Empty';

        Assert-AreEqual $p.StorageProfile.DataDisks[1].Name $dataDiskName2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].CreateOption 'Empty';

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        # TODO: Still need to do retry for New-AzVM for SA, even it's returned in Get-.
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[0].Name $dataDiskName1;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $vm1.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[0].CreateOption 'Empty';

        Assert-AreEqual $vm1.StorageProfile.DataDisks[1].Name $dataDiskName2;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $vm1.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;
        Assert-AreEqual $vm1.StorageProfile.DataDisks[1].CreateOption 'Empty';

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        $vm1 = Set-AzVMDataDisk -VM $vm1 -Caching 'ReadWrite' -Lun 1;
        $vm1 = Set-AzVMDataDisk -VM $vm1 -Name $dataDiskName2 -Caching 'ReadWrite';
        $vm1 = Add-AzVMDataDisk -VM $vm1 -Name $dataDiskName3 -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;

        # Update
        $job = Update-AzVM -ResourceGroupName $rgname -VM $vm1 -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm2.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 3;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].Name $dataDiskName1;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].Caching 'ReadWrite';
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].CreateOption 'Empty';

        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].Name $dataDiskName2;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].Caching 'ReadWrite';
        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].CreateOption 'Empty';

        Assert-AreEqual $vm2.StorageProfile.DataDisks[2].Name $dataDiskName3;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[2].Caching 'ReadOnly';
        Assert-AreEqual $vm2.StorageProfile.DataDisks[2].DiskSizeGB 12;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[2].Lun 3;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[2].Vhd.Uri $dataDiskVhdUri3;
        Assert-AreEqual $vm2.StorageProfile.DataDisks[2].CreateOption 'Empty';

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreNotEqual $vms $null;

        # Remove All VMs
        Get-AzVM -ResourceGroupName $rgname | Remove-AzVM -ResourceGroupName $rgname -Force;
        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreEqual $vms $null;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines Data Disks Negative
#>
function Test-VirtualMachineDataDiskNegative
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A0';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd;
        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # Image Reference
        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Negative Tests on A0 Size + 2 Data Disks
        Assert-ThrowsContains { New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p; } "The maximum number of data disks allowed to be attached to a VM of this size is 1.";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines Plan
#>
function Test-VirtualMachinePlan
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # Image Reference
        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        $plan = Get-ComputeTestResourceName;
        $p = Set-AzVMPlan -VM $p -Name $plan -Publisher $plan -Product $plan -PromotionCode $plan;

        # Negative Tests on non-existing Plan
        Assert-ThrowsContains { New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p; } "User failed validation to purchase resources";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}



<#
.SYNOPSIS
Test Virtual Machines Plan 2
.Description
AzureAutomationTest
#>
function Test-VirtualMachinePlan2
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = Get-DefaultStorageType;
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # Image Reference
        # Pick a VMM Image

        $pubFilter = 'MicrosoftWindowsServer';
        $offerFilter = '*';
        $imgs = Get-AzVMImagePublisher -Location $loc | where { $_.PublisherName -like $pubFilter } | Get-AzVMImageOffer | where { $_.Offer -like $offerFilter } | Get-AzVMImageSku | Get-AzVMImage | Get-AzVMImage | where { $_.PurchasePlan -ne $null } | Select-Object -First 1;

        $imgRef = $imgs[0];

        $plan = $imgRef.PurchasePlan;
        $p = Set-AzVMSourceImage -VM $p -PublisherName $imgRef.PublisherName -Offer $imgRef.Offer -Skus $imgRef.Skus -Version $imgRef.Version;
        $p = Set-AzVMPlan -VM $p -Name $plan.Name -Publisher $plan.Publisher -Product $plan.Product;
        $p.OSProfile.WindowsConfiguration = $null;

        # Negative Tests on non-purchased Plan
        Assert-ThrowsContains { New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p; } "You have not accepted the legal terms on this subscription";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}


<#
.SYNOPSIS
Test Virtual Machines Tags
#>
function Test-VirtualMachineTags
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        # $vmsize = 'Standard_A0';
        $vmsize = "Standard_DS2_v2";

        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # Image Reference
        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Test Tags
        $tags = @{test1 = "testval1"; test2 = "testval2" };
        $st = New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p -Tag $tags;
        #Assert-NotNull $st.RequestId;
        Assert-NotNull $st.StatusCode;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        $a = $vm | Out-String;
        Write-Verbose("Get-AzVM output:");
        Write-Verbose($a);

        Assert-NotNull $vm.RequestId;
        Assert-NotNull $vm.StatusCode;

        # Assert
        Assert-AreEqual "testval1" $vm.Tags["test1"];
        Assert-AreEqual "testval2" $vm.Tags["test2"];

        # Update VM
        $vm = $vm | Update-AzVM;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        Assert-NotNull $vm.RequestId;
        Assert-NotNull $vm.StatusCode;
        Assert-AreEqual "testval1" $vm.Tags["test1"];
        Assert-AreEqual "testval2" $vm.Tags["test2"];

        # Update VM with new Tags
        $new_tags = @{test1 = "testval3"; test2 = "testval4" };
        $st = $vm | Update-AzVM -Tag $new_tags;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        Assert-NotNull $vm.RequestId;
        Assert-NotNull $vm.StatusCode;
        Assert-AreEqual "testval3" $vm.Tags["test1"];
        Assert-AreEqual "testval4" $vm.Tags["test2"];

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines with VMAgent and AutoUpdate
.Description
AzureAutomationTest
#>
function Test-VirtualMachineWithVMAgentAutoUpdate
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS2_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";


        # $imgRef = Get-DefaultCRPWindowsImageOffline;
        # return Create-ComputeVMImageObject 'MicrosoftWindowsServer' 'WindowsServer' '2008-R2-SP1' 'latest';
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -EnableAutoUpdate;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-Null $p.OSProfile.WindowsConfiguration.AdditionalUnattendContent "NULL";

        # Virtual Machine
        # TODO: Still need to do retry for New-AzVM for SA, even it's returned in Get-.
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        # Remove
        # Remove-AzVM -Name $vmname -ResourceGroupName $rgname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines with VMAgent and AutoUpdate
.Description
AzureAutomationTest
#>
function Test-LinuxVirtualMachine
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $imgRef = Get-DefaultCRPLinuxImageOffline;

        $p = Set-AzVMOperatingSystem -VM $p -Linux -ComputerName $computerName -Credential $cred
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        # TODO: Still need to do retry for New-AzVM for SA, even it's returned in Get-.
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        # Remove
        Remove-AzVM -Name $vmname -ResourceGroupName $rgname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

# Test Image Cmdlet Output Format
<#
.Description
AzureAutomationTest
#>
function Test-VMImageCmdletOutputFormat
{
    $locStr = Get-ComputeVMLocation;
    $imgRef = Get-DefaultCRPImage -loc $locStr;
    $publisher = $imgRef.PublisherName;
    $offer = $imgRef.Offer;
    $sku = $imgRef.Skus;
    $ver = $imgRef.Version;

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr } @('Id', 'Location', 'PublisherName');

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } } @('Id', 'Location', 'PublisherName');

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } | Get-AzVMImageOffer } @('Id', 'Location', 'PublisherName', 'Offer');

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } | Get-AzVMImageOffer | Get-AzVMImageSku } @('Publisher', 'Offer', 'Skus');

    # Updated Get-AzVmImage list output. No need to output sku when user inputed that. There are more valuable information to display.
    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } | Get-AzVMImageOffer | Get-AzVMImageSku | Get-AzVMImage } @('Version', 'Location');

    Assert-OutputContains { Get-AzVMImage -Location $locStr -PublisherName $publisher -Offer $offer -Skus $sku -Version $ver } @('Id', 'Location', 'PublisherName', 'Offer', 'Sku', 'Version', 'Name', 'DataDiskImages', 'OSDiskImage', 'PurchasePlan');

    Assert-OutputContains { Get-AzVMImage -Location $locStr -PublisherName $publisher -Offer $offer -Skus $sku -Version $ver } @('Id', 'Location', 'PublisherName', 'Offer', 'Sku', 'Version', 'Name', 'DataDiskImages', 'OSDiskImage', 'PurchasePlan');
}

# Test Image Cmdlet Output Format with EdgeZone
<#
.Description
AzureAutomationTest
#>
function Test-VMImageEdgeZoneCmdletOutputFormat
{
    $locStr = "westus";
    $publisher = "MicrosoftWindowsServer";
    $offer = "WindowsServer";
    $sku = "2016-Datacenter";
    $ver = "14393.4048.2011170655";
    $edgeZone = "microsoftlosangeles1";

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } | Get-AzVMImageOffer -EdgeZone $edgeZone | Select EdgeZone, Location } @('microsoftlosangeles1', 'westus');

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } | Get-AzVMImageOffer -EdgeZone $edgeZone | Get-AzVMImageSku } @('Publisher', 'Offer', 'Skus');

    Assert-OutputContains { Get-AzVMImagePublisher -Location $locStr | ? { $_.PublisherName -eq $publisher } | Get-AzVMImageOffer -EdgeZone $edgeZone | Get-AzVMImageSku | Get-AzVMImage } @('Version', 'Location');

    Assert-OutputContains { Get-AzVMImage -Location $locStr -EdgeZone $edgeZone -PublisherName $publisher -Offer $offer -Skus $sku -Version $ver } @('Id', 'Location', 'PublisherName', 'Offer', 'Sku', 'Version', 'Name', 'DataDiskImages', 'OSDiskImage', 'PurchasePlan');

    Assert-OutputContains { Get-AzVMImage -Location $locStr -EdgeZone $edgeZone -PublisherName $publisher -Offer $offer -Skus $sku -Version $ver } @('Id', 'Location', 'PublisherName', 'Offer', 'Sku', 'Version', 'Name', 'DataDiskImages', 'OSDiskImage', 'PurchasePlan');
}

function get_all_vm_locations
{
    if ((Get-ComputeTestMode) -ne 'Playback')
    {
        $namespace = "Microsoft.Compute"
        $type = "virtualMachines"
        $location = Get-AzResourceProvider -ProviderNamespace $namespace | where {$_.ResourceTypes[0].ResourceTypeName -eq $type}

        if ($location -eq $null)
        {
            return @("East US")
        }
        else
        {
            return $location.Locations
        }
    }

    return @("East US")
}

<#
.SYNOPSIS
Test Virtual Machine List with Paging
#>
function Test-VirtualMachineListWithPaging
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeDefaultLocation;
        $st = New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $numberOfInstances = 51;
        $vmSize = 'Standard_A0';

        $templateFile = ".\Templates\azuredeploy.json";
        $paramFile = ".\Templates\azuredeploy-parameters-51vms.json";
        $paramContent =
@"
{
  "newStorageAccountName": {
    "value": "${rgname}sto"
  },
  "adminUsername": {
    "value": "Foo12"
  },
  "adminPassword": {
    "value": "BaR@123${rgname}"
  },
  "numberOfInstances": {
    "value": $numberOfInstances
  },
  "location": {
    "value": "$loc"
  },
  "vmSize": {
    "value": "$vmSize"
  }
}
"@;

        $st = Set-Content -Path $paramFile -Value $paramContent -Force;
        $st = New-AzResourceGroupDeployment -Name $rgname -ResourceGroupName $rgname -TemplateFile $templateFile -TemplateParameterFile $paramFile;

        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-True { $vms.Count -eq $numberOfInstances };

        $vms = Get-AzVM -Location $loc;
        Assert-True { $vms.Count -ge $numberOfInstances };

        $vms = Get-AzVM;
        Assert-True { $vms.Count -ge $numberOfInstances };
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}


<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineWithDifferentStorageResource
{
    # Setup
    $rgname = Get-ComputeTestResourceName
    $rgname_storage = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        New-AzResourceGroup -Name $rgname_storage  -Location $loc -Force;

        # VM Profile & Hardware
        # $vmsize = 'Standard_A4';
        $vmsize = "Standard_DS2_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname_storage -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname_storage -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        Assert-AreEqual $true $vm1.DiagnosticsProfile.BootDiagnostics.Enabled;
        Assert-AreEqual $stoaccount.PrimaryEndpoints.Blob $vm1.DiagnosticsProfile.BootDiagnostics.StorageUri;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
        Clean-ResourceGroup $rgname_storage
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineWithPremiumStorageAccount
{
    # Setup
    $rgname = Get-ComputeTestResourceName
    $rgname_storage = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;

        # Create a Storage Account in a difference resource group
        New-AzResourceGroup -Name $rgname_storage  -Location $loc -Force;
        $stoname1 = 'sto' + $rgname_storage;
        $stotype1 = 'Standard_GRS';
        $stoaccount1 = New-AzStorageAccount -ResourceGroupName $rgname_storage -Name $stoname1 -Location $loc -Type $stotype1;

        # Create a resource group
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Create a premium Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Premium_LRS';
        $stoaccount = New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS1';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        Assert-AreEqual $true $vm1.DiagnosticsProfile.BootDiagnostics.Enabled;
        Assert-AreNotEqual $stoaccount.PrimaryEndpoints.Blob $vm1.DiagnosticsProfile.BootDiagnostics.StorageUri;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
        Clean-ResourceGroup $rgname_storage
    }
}


<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineWithEmptyAuc
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        # $vmsize = 'Standard_A4';
        $vmsize = "Standard_DS2_v2";
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -EnableAutoUpdate;

        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        Assert-AreEqual $true $vm1.DiagnosticsProfile.BootDiagnostics.Enabled;
        Assert-AreEqual $stoaccount.PrimaryEndpoints.Blob $vm1.DiagnosticsProfile.BootDiagnostics.StorageUri;

        # Update VM with an empty additional unattend content
        $vm1 = Set-AzVMDataDisk -VM $vm1 -Name 'testDataDisk1' -Caching 'None'

        $aucSetting = "AutoLogon";
        $aucContent = "<UserAccounts><AdministratorPassword><Value>" + $password + "</Value><PlainText>true</PlainText></AdministratorPassword></UserAccounts>";
        $vm1 = Add-AzVMAdditionalUnattendContent -VM $vm1 -Content $aucContent -SettingName $aucSetting;
        [System.Collections.Generic.List[Microsoft.Azure.Management.Compute.Models.AdditionalUnattendContent]]$emptyAUC=@();
        $vm1.OSProfile.WindowsConfiguration.AdditionalUnattendContent.RemoveAt(0)

        # Verify Additional Unattend Content
        Assert-NotNull $vm1.OSProfile.WindowsConfiguration.AdditionalUnattendContent;
        Assert-AreEqual 0 $vm1.OSProfile.WindowsConfiguration.AdditionalUnattendContent.Count;

        Update-AzVM -ResourceGroupName $rgname -VM $vm1;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm2.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm2.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        Assert-AreEqual $true $vm2.DiagnosticsProfile.BootDiagnostics.Enabled;
        Assert-AreEqual $stoaccount.PrimaryEndpoints.Blob $vm2.DiagnosticsProfile.BootDiagnostics.StorageUri;

        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreNotEqual $vms $null;

        # Remove All VMs
        Get-AzVM -ResourceGroupName $rgname | Remove-AzVM -ResourceGroupName $rgname -Force;
        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreEqual $vms $null;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineWithBYOL
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        [string]$loc = Get-ComputeVMLocation;
        $loc = $loc.Replace(' ', '');
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = "mybyolosimage";

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $userImageUrl = "https://$stoname.blob.core.windows.net/vhdsrc/win2012-tag0.vhd";

        $p = Set-AzVMOSDisk -VM $p -Windows -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -SourceImage $userImageUrl -CreateOption FromImage;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $licenseType = "Windows_Server";

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -EnableAutoUpdate;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -LicenseType $licenseType -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        $output = $vm1 | Out-String;
        Write-Verbose ('Output String   : ' + $output);
        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;
        Assert-AreEqual $vm1.LicenseType $licenseType;

        Assert-AreEqual $true $vm1.DiagnosticsProfile.BootDiagnostics.Enabled;

        Get-AzVM -ResourceGroupName $rgname -Name $vmname `
        | Add-AzVMDataDisk -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri2 -CreateOption Empty `
        | Update-AzVM;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 2;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-AreEqual $vm2.LicenseType $licenseType;
        Assert-NotNull $vm2.Location;

        # Remove All VMs
        Get-AzVM -ResourceGroupName $rgname | Remove-AzVM -ResourceGroupName $rgname -Force;
        $vms = Get-AzVM -ResourceGroupName $rgname;
        Assert-AreEqual $vms $null;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines Redeploy
#>
function Test-VirtualMachineRedeploy
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";#$vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Image Reference
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 2;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        # Redeploy the VM
        $job = Set-AzVM -Id $vm2.Id -Redeploy -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 2;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        # Remove
        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines Reapply
#>
function Test-VirtualMachineReapply
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServerHPCPack" -offer "WindowsServerHPCPack" -skus "2012R2" -version "4.5.5198";


        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Create a Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname -DisplayHint Expand;

        Assert-AreEqual $vmname $vm.Name;
        Assert-AreEqual "Succeeded" $vm.ProvisioningState;

        # Reapply the VM
        $job = Set-AzVM -Id $vm.Id -Reapply -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        $vm2 = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        Assert-AreEqual $vmname $vm2.Name;
        Assert-AreEqual "Succeeded" $vm2.ProvisioningState;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineGetStatus
{
    param ($loc)
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        if ($loc -eq $null)
        {
            $loc = Get-ComputeVMLocation;
        }
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        $a = $vm1 | Out-String;
        Write-Verbose("Get-AzVM output:");
        Write-Verbose($a);
        $a = $vm1 | Format-Table | Out-String;
        Write-Verbose("Get-AzVM | Format-Table output:");
        Write-Verbose($a);

        Assert-AreEqual $vm1.Name $vmname;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm1.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        Assert-AreEqual $vm1.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $vm1.StorageProfile.ImageReference.Version $imgRef.Version;

        Assert-AreEqual $vm1.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm1.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm1.HardwareProfile.VmSize $vmsize;

        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname -Status;

        Assert-True {$vm.OsName -like "*windows*"}
        Assert-NotNullOrEmpty $vm.OsVersion
        Assert-NotNullOrEmpty $vm.HyperVGeneration
        $a = $vm | Out-String;
        Write-Verbose($a);
        Assert-True {$a.Contains("Statuses");}

        $vms = Get-AzVM -ResourceGroupName $rgname -Status;
        Assert-AreEqual "VM running" ($vms | ? {$_.Name -eq $vmname}).PowerState;
        Assert-True {($vms | ? {$_.Name -eq $vmname}).OsName -like "*windows*"}
        Assert-NotNullOrEmpty ($vms | ? {$_.Name -eq $vmname}).OsVersion
        Assert-NotNullOrEmpty ($vms | ? {$_.Name -eq $vmname}).HyperVGeneration
        $a = $vms | Out-String;
        Write-Verbose($a);
        Assert-True {$a.Contains("VM running")};

        $vms = Get-AzVM -Status;
        Assert-AreEqual "VM running" ($vms | ? {$_.Name -eq $vmname}).PowerState;
        Assert-True {($vms | ? {$_.Name -eq $vmname}).OsName -like "*windows*"}
        Assert-NotNullOrEmpty ($vms | ? {$_.Name -eq $vmname}).OsVersion
        Assert-NotNullOrEmpty ($vms | ? {$_.Name -eq $vmname}).HyperVGeneration
        $a = $vms | Out-String;
        Write-Verbose($a);
        Assert-True {$a.Contains("VM running")};

        # VM Compact output
        $a = $vms[0] | Format-Custom | Out-String;
        Assert-False{$a.Contains("Sku");};

        # VM Expand output
        $vms[0].DisplayHint = "Expand"
        $a = $vms[0] | Format-Custom | Out-String;
        Assert-True{$a.Contains("Sku");};

        # Remove
        Remove-AzVM -Name $vmname -ResourceGroupName $rgname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines's Status With Health Extension
Description:
This test creates a virtual machine and adds a vm health extension
and gets the virtual machine with -Status flag which returns the instance
view of the virtual machine. Since the vm has a health extension,
the vm's instance view should have the "vmHealth" field present in its return
object.
#>
function Test-VirtualMachineGetStatusWithHealhtExtension
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        $loc = $loc.Replace(' ', '');

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS2_v2';
        $vmname = 'vm' + $rgname;

        # OS & Image
        $username = "admin01";
        $password = $PLACEHOLDER | ConvertTo-SecureString -AsPlainText -Force;
        $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password;
        [string]$domainNameLabel = "vcrptestps7691-6f2166";
        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -DomainNameLabel $domainNameLabel -Name $vmname -Credential $cred -Size $vmsize;

        # Adding health extension on VM
        $publicConfig = @{"protocol" = "http"; "port" = 80; "requestPath" = "/healthEndpoint"};
        $extensionName = "myHealthExtension"
        $extensionType = "ApplicationHealthWindows"
        $publisher = "Microsoft.ManagedServices"
        Set-AzVMExtension -ResourceGroupName $rgname -VMName $vmname -Publisher $publisher -Settings $publicConfig -ExtensionType $extensionType -ExtensionName $extensionName -Loc $loc -TypeHandlerVersion "1.0"

        # Get VM
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname -Status;

        # Check for VmHealth Property
        Assert-NotNull $vm.VMHealth
        Assert-NotNull $vm.VMHealth.Status
        Assert-NotNull $vm.VMHealth.Status.Code
        Assert-NotNull $vm.VMHealth.Status.Level
        Assert-NotNull $vm.VMHealth.Status.DisplayStatus
        Assert-NotNull $vm.VMHealth.Status.Time

        # Remove
        Remove-AzVM -Name $vmname -ResourceGroupName $rgname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines's Remove Extension.
Description:
This test creates a virtual machine and adds a vm health extension. It then removes the health Extension and tests Remove-AzVMExtension.
#>
function Test-VirtualMachineRemoveExtension
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
       # Common
       $loc = Get-ComputeVMLocation;
       $loc = $loc.Replace(' ', '');

       New-AzResourceGroup -Name $rgname -Location $loc -Force;

       # VM Profile & Hardware
       $vmname = 'vm' + $rgname;

       # OS & Image
       $username = "admin01";
       $password = $PLACEHOLDER | ConvertTo-SecureString -AsPlainText -Force;
       $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password;
       $domainNameLabel = "d" + $rgname;

       # Virtual Machine
       New-AzVM -ResourceGroupName $rgname -Location $loc -DomainNameLabel $domainNameLabel -Name $vmname -Credential $cred;

       # Adding health extension on VM
       $publicConfig = @{"protocol" = "http"; "port" = 80; "requestPath" = "/healthEndpoint"};
       $extensionName = "myHealthExtension";
       $extensionType = "ApplicationHealthWindows";
       $publisher = "Microsoft.ManagedServices";
       Set-AzVMExtension -ResourceGroupName $rgname -VMName $vmname -Publisher $publisher -Settings $publicConfig -ExtensionType $extensionType -ExtensionName $extensionName -Loc $loc -TypeHandlerVersion "1.0";

       # Get VM
       $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname -Status;

       #Check for VmHealth Extension after removal
       Remove-AzVMExtension -ResourceGroupName $rgname -Name $extensionName -VMName $vmname -Force;
       Assert-ThrowsContains {
            Get-AzVMExtension -ResourceGroupName $rgname -VMName $vmname -Name $extensionName -Status; } `
            "was not found";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineGetHost
{
    param ($loc)
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-Location "Microsoft.Resources" "resourceGroups" "East US 2 EUAP";
        $loc = $loc.Replace(' ', '');

        # Creating the resource group
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Hostgroup and Hostgroupname
        $hostGroupName = $rgname + "HostGroup";
        New-AzHostGroup -ResourceGroupName $rgname -Name $hostGroupName -Location $loc -PlatformFaultDomain 1 -Zone "2" -Tag @{key1 = "val1"};

        $Sku = "ESv3-Type1";
        $hostGroup = Get-AzHostGroup -ResourceGroupName $rgname -Name $hostGroupName;
        $hostName = $rgname + "Host";
        New-AzHost -ResourceGroupName $rgname -HostGroupName $hostGroupName -Name $hostName -Location $loc -Sku $Sku -Tag @{key1  = "val2"};
        $dedicatedHost = Get-AzHost -ResourceGroupName $rgname -HostGroupName $hostGroupName -Name $hostName;
        $host2 = Get-AzHost -ResourceId $dedicatedHost.Id;

        Assert-NotNull $host2.Id;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machines
#>
function Test-VirtualMachineGetStatusWithAssignedHost
{
    param ($loc)
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        [string]$loc = Get-Location "Microsoft.Resources" "resourceGroups" "East US 2 EUAP";
        $loc = $loc.Replace(' ', '');
        $stnd = "Standard";

        # Creating the resource group
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Hostgroup and Hostgroupname
        $hostGroupName = $rgname + "HostGroup"
        $hostGroup = New-AzHostGroup -ResourceGroupName $rgname -Name $hostGroupName -Location $loc -PlatformFaultDomain 2 -Zone "2" -SupportAutomaticPlacement $true -Tag @{key1 = "val1"};


        $Sku = "Esv3-Type1"
        $hostName = $rgname + "Host"
        New-AzHost -ResourceGroupName $rgname -HostGroupName $hostGroupName -Name $hostName -Location $loc -Sku $Sku -PlatformFaultDomain 1 -Tag @{test = "true"}

        # VM Profile & Hardware
        $vmsize = 'Standard_E2s_v3';
        $vmname = $rgname + 'Vm';

        # Creating a VM using simple parameter set
        $user = "Foo2";
        $password = Get-PasswordForVM
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname -Credential $cred -Zone "2" -Size $vmsize -DomainNameLabel "crptestps2532vm-1d1de" -HostGroupId $hostGroup.Id -SecurityType $stnd;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status
        $a = $vm | Out-String

        Assert-True {$a.Contains("AssignedHost")};
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine managed disk conversion
#>
function Test-VirtualMachineManagedDiskConversion
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        if ($loc -eq $null)
        {
            $loc = Get-ComputeVMLocation;
        }
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType "Standard";
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 2;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        Assert-Null  $vm2.StorageProfile.OSDisk.ManagedDisk
        Assert-Null  $vm2.StorageProfile.DataDisks[0].ManagedDisk
        Assert-Null  $vm2.StorageProfile.DataDisks[1].ManagedDisk

        # Deallocate the VM before conversion
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -Force

        # Convert VM to managed disks
        $job = ConvertTo-AzVMManagedDisk -ResourceGroupName $rgname -VMName $vmname -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-NotNull  $vm2.StorageProfile.OSDisk.ManagedDisk
        Assert-NotNull  $vm2.StorageProfile.DataDisks[0].ManagedDisk
        Assert-NotNull  $vm2.StorageProfile.DataDisks[1].ManagedDisk

        # Remove
        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine managed disk delete option
#>
function Test-VirtualMachineDiskDeleteOption
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        if ($loc -eq $null)
        {
            $loc = Get-ComputeVMLocation;
        }
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd;
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Adding the same Nic but not set it Primary
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId -Primary;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Primary $true;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage -DeleteOption "Delete";

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty  -DeleteOption "Delete";
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty  -DeleteOption "Detach";
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.OSDisk.DeleteOption "Delete";
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DeleteOption "Delete";
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DeleteOption "Detach";

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imgRef.Offer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imgRef.PublisherName;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imgRef.Skus;
        Assert-AreEqual $p.StorageProfile.ImageReference.Version $imgRef.Version;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $vm2.NetworkProfile.NetworkInterfaces[0].Id $nicId;
        Assert-AreEqual $vm2.StorageProfile.DataDisks.Count 2;

        Assert-AreEqual $vm2.OSProfile.AdminUsername $user;
        Assert-AreEqual $vm2.OSProfile.ComputerName $computerName;
        Assert-AreEqual $vm2.HardwareProfile.VmSize $vmsize;
        Assert-NotNull $vm2.Location;

        Assert-Null  $vm2.StorageProfile.OSDisk.ManagedDisk
        Assert-Null  $vm2.StorageProfile.DataDisks[0].ManagedDisk
        Assert-Null  $vm2.StorageProfile.DataDisks[1].ManagedDisk

        # Deallocate the VM before conversion
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -Force

        # Convert VM to managed disks
        $job = ConvertTo-AzVMManagedDisk -ResourceGroupName $rgname -VMName $vmname -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        $vm2 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-NotNull  $vm2.StorageProfile.OSDisk.ManagedDisk
        Assert-AreEqual $vm2.StorageProfile.OSDisk.DeleteOption "Delete"
        Assert-NotNull  $vm2.StorageProfile.DataDisks[0].ManagedDisk
        Assert-AreEqual $vm2.StorageProfile.DataDisks[0].DeleteOption "Delete"
        Assert-NotNull  $vm2.StorageProfile.DataDisks[1].ManagedDisk
        Assert-AreEqual $vm2.StorageProfile.DataDisks[1].DeleteOption "Detach"

        # Remove
        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Performance Maintenance
#>
function Test-VirtualMachinePerformanceMaintenance
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';# $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        $stoaccount = New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType "Standard" `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOSDisk -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;

        #$imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        #$publisherName = "MicrosoftWindowsServer"
        #$offer = "WindowsServer"
        #$sku = "2019-DataCenter"
        #$imgRef.PublisherName = $publisherName;
        #$imgRef.Offer = $offer;
        #$imgRef.Skus = $sku;
        #$imgRef.Version = 'latest';

        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        $vm = Get-AzVM -ResourceGroupName $rgname

        Assert-ThrowsContains {
            Restart-AzVM -PerformMaintenance -ResourceGroupName $rgname -Name $vmname; } `
            "since the Subscription of this VM is not eligible.";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Identity
#>
function Test-VirtualMachineIdentity
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";

        # OS & Image
        $securityTypeStnd = "Standard";
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -IdentityType "SystemAssigned" -SecurityType $securityTypeStnd `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOSDisk -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname -DisplayHint "Expand";

        Assert-AreEqual "SystemAssigned" $vm1.Identity.Type;
        Assert-NotNull $vm1.Identity.PrincipalId;
        Assert-NotNull $vm1.Identity.TenantId;
        $vm1_output = $vm1 | Out-String;
        Write-Verbose($vm1_output);

        $vms = Get-AzVM -ResourceGroupName $rgname
        $vms_output = $vms | Out-String;
        Write-Verbose($vms_output);
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Identity Update
#>
function Test-VirtualMachineIdentityUpdate
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        [string]$loc = Get-ComputeVMLocation;
        $loc = $loc.Replace(' ', '');

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_A4';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOSDisk -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-Null $vm1.Identity;
        $vm1_output = $vm1 | Out-String;
        Write-Verbose($vm1_output);

        $vms = Get-AzVM -ResourceGroupName $rgname
        $vms_output = $vms | Out-String;
        Write-Verbose($vms_output);

        $st = $vm1 | Update-AzVM -IdentityType "SystemAssigned";

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname -DisplayHint "Expand";

        Assert-AreEqual "SystemAssigned" $vm1.Identity.Type;
        Assert-NotNull $vm1.Identity.PrincipalId;
        Assert-NotNull $vm1.Identity.TenantId;
        $vm1_output = $vm1 | Out-String;
        Write-Verbose($vm1_output);

        $vms = Get-AzVM -ResourceGroupName $rgname
        $vms_output = $vms | Out-String;
        Write-Verbose($vms_output);
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Write Accelerator Update
#>
function Test-VirtualMachineWriteAcceleratorUpdate
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        [string]$loc = Get-ComputeVMLocation;
        $loc = $loc.Replace(' ', '');

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS1_v2';
        $vmname = 'vm' + $rgname;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServerHPCPack" -offer "WindowsServerHPCPack" -skus "2012R2" -version "4.5.5198";
        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm1 = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        $vm1_output = $vm1 | Out-String;
        Write-Verbose($vm1_output);

        Assert-ThrowsContains {
            $st = $vm1 | Update-AzVM -OsDiskWriteAccelerator $true; } `
             "not supported on disks with Write Accelerator enabled";

        $output = $error | Out-String;
        Assert-True {$output.Contains("Target");}

        $st = $vm1 | Update-AzVM -OsDiskWriteAccelerator $false;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Managed Disk
#>
function Test-VirtualMachineManagedDisk
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS1';
        $vmname = 'vm' + $rgname;
        $securityTypeStandard = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStandard;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        Assert-NotNull $vm.StorageProfile.OsDisk.ManagedDisk.Id;
        Assert-AreEqual 'Premium_LRS' $vm.StorageProfile.OsDisk.ManagedDisk.StorageAccountType;

        # Create OS snapshot from the VM
        $snapshotConfig = New-AzSnapshotConfig -SourceUri $vm.Storageprofile.OsDisk.ManagedDisk.Id -Location $loc -CreateOption Copy;
        $snapshotname = "ossnapshot";
        Update-AzSnapshot -Snapshot $snapshotConfig -SnapshotName $snapshotname -ResourceGroupName $rgname;
        $snapshot = Get-AzSnapshot -SnapshotName $snapshotname -ResourceGroupName $rgname;

        Assert-NotNull $snapshot.Id;
        Assert-AreEqual $snapshotname $snapshot.Name;
        Assert-AreEqual 'Standard_LRS' $snapshot.Sku.Name;

        # Create an OS disk from the snapshot
        $osdiskConfig = New-AzDiskConfig -Location $loc -CreateOption Copy -SourceUri $snapshot.Id;
        $osdiskname = "osdisk";
        New-AzDisk -ResourceGroupName $rgname -DiskName $osdiskname -Disk $osdiskConfig;
        $osdisk = Get-AzDisk -ResourceGroupName $rgname -DiskName $osdiskname;

        Assert-NotNull $osdisk.Id;
        Assert-AreEqual $osdiskname $osdisk.Name;
        Assert-AreEqual 'Standard_LRS' $osdisk.Sku.Name;

        # Stop the VM
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -Force;

        # Change the OS disk of the VM
        $vm = Set-AzVMOSDisk -VM $vm -Name $osdiskname -ManagedDiskId $osdisk.Id;

        # Create an empty disk
        $datadiskconfig = New-AzDiskConfig -Location $loc -CreateOption Empty -AccountType 'Standard_LRS' -DiskSizeGB 10;
        $datadiskname = "datadisk";
        New-AzDisk -ResourceGroupName $rgname -DiskName $datadiskname -Disk $datadiskconfig;
        $datadisk = Get-AzDisk -ResourceGroupName $rgname -DiskName $datadiskname;

        Assert-NotNull $datadisk.Id;
        Assert-AreEqual $datadiskname $datadisk.Name;
        Assert-AreEqual 'Standard_LRS' $datadisk.Sku.Name;

        # Add the disk to the VM
        $vm = Add-AzVMDataDisk -VM $vm -Name $datadiskname -ManagedDiskId $dataDisk.Id -Lun 2 -CreateOption Attach -Caching 'ReadWrite';

        # Update and start the VM
        Update-AzVM -ResourceGroupName $rgname -VM $vm;
        Start-AzVM -ResourceGroupName $rgname -Name $vmname;

        # Get the updated VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        Assert-NotNull $vm.VmId;
        Assert-AreEqual $vmname $vm.Name ;
        Assert-AreEqual 1 $vm.NetworkProfile.NetworkInterfaces.Count;
        Assert-AreEqual $nicId $vm.NetworkProfile.NetworkInterfaces[0].Id;

        Assert-AreEqual $imgRef.Offer $vm.StorageProfile.ImageReference.Offer;
        Assert-AreEqual $imgRef.PublisherName $vm.StorageProfile.ImageReference.Publisher;
        Assert-AreEqual $imgRef.Skus $vm.StorageProfile.ImageReference.Sku;
        Assert-AreEqual $imgRef.Version $vm.StorageProfile.ImageReference.Version;

        Assert-AreEqual $user $vm.OSProfile.AdminUsername;
        Assert-AreEqual $computerName $vm.OSProfile.ComputerName;
        Assert-AreEqual $vmsize $vm.HardwareProfile.VmSize;

        Assert-True {$vm.DiagnosticsProfile.BootDiagnostics.Enabled;};

        Assert-AreEqual "BGInfo" $vm.Extensions[0].VirtualMachineExtensionType;
        Assert-AreEqual "Microsoft.Compute" $vm.Extensions[0].Publisher;

        Assert-AreEqual $osdisk.Id $vm.StorageProfile.OsDisk.ManagedDisk.Id;
        Assert-AreEqual 'Standard_LRS' $vm.StorageProfile.OsDisk.ManagedDisk.StorageAccountType;
        Assert-AreEqual $datadisk.Id $vm.StorageProfile.DataDisks[0].ManagedDisk.Id;
        Assert-AreEqual 'Standard_LRS' $vm.StorageProfile.DataDisks[0].ManagedDisk.StorageAccountType;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Reimage
#>
function Test-VirtualMachineReimage
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = "eastus2euap";#Get-ComputeVMLocation;

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS3_v2";
        $vmname = 'vm' + $rgname;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred `
             | Set-AzVMOSDisk -DiffDiskSetting "Local" -Caching 'ReadOnly' -CreateOption FromImage;

        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        $vm_output = $vm | Out-String;
        Write-Verbose($vm_output);

        Invoke-AzVMReimage -ResourceGroupName $rgname -Name $vmname -TempDisk;
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Virtual Machine Managed Disk
#>
function Test-VirtualMachineStop
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = "Standard_DS2_v2";
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # $imgRef = Get-DefaultCRPImage -loc $loc;
        $imgRef = New-Object -TypeName 'Microsoft.Azure.Commands.Compute.Models.PSVirtualMachineImage';
        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $imgRef.PublisherName = $publisherName;
        $imgRef.Offer = $offer;
        $imgRef.Skus = $sku;
        $imgRef.Version = 'latest';

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;
        Assert-AreEqual "PowerState/running" $vmstate.Statuses[1].Code;

        # Stop the VM
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -StayProvisioned -SkipShutdown -Force;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;
        Assert-AreEqual "PowerState/stopped" $vmstate.Statuses[1].Code;

        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Stop-AzVM ForceDeallocate parameter metadata and parameter set behavior.
#>
function Test-VirtualMachineStopForceDeallocate
{
    # Step 1: Verify the new parameter is exposed on the cmdlet as an optional switch.
    $stopVmCommand = Get-Command Stop-AzVM -ErrorAction Stop;
    $forceDeallocateParameter = $stopVmCommand.Parameters["ForceDeallocate"];

    Assert-NotNull $forceDeallocateParameter;
    Assert-AreEqual ([System.Management.Automation.SwitchParameter].FullName) $forceDeallocateParameter.ParameterType.FullName;

    # ForceDeallocate is offered on the non-hibernate stop sets (like -StayProvisioned / -SkipShutdown),
    # so it binds with the plain resource-group and id stop scenarios but not with -Hibernate.
    Assert-True { $forceDeallocateParameter.ParameterSets.Keys -contains "ResourceGroupNameParameterSetName" };
    Assert-True { $forceDeallocateParameter.ParameterSets.Keys -contains "IdParameterSetName" };
    Assert-True { -not ($forceDeallocateParameter.ParameterSets.Keys -contains "ResourceGroupHibernateParameterSet") };
    Assert-True { -not ($forceDeallocateParameter.ParameterSets.Keys -contains "IdHibernateParameterSet") };

    # Step 2: Verify supported combinations bind successfully without issuing live requests.
    $vmId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm";
    Stop-AzVM -ResourceGroupName "rg" -Name "vm" -ForceDeallocate -Force -WhatIf;
    Stop-AzVM -Id $vmId -ForceDeallocate -Force -WhatIf;

    # Step 3: Verify existing stop combinations still bind successfully.
    Stop-AzVM -ResourceGroupName "rg" -Name "vm" -Force -WhatIf;
    Stop-AzVM -ResourceGroupName "rg" -Name "vm" -StayProvisioned -SkipShutdown -Force -WhatIf;
    Stop-AzVM -ResourceGroupName "rg" -Name "vm" -Hibernate -Force -WhatIf;

    # Step 4: Verify ForceDeallocate cannot be combined with Hibernate, StayProvisioned, or
    # SkipShutdown. Hibernate lives in a separate parameter set, so the combination fails at
    # parameter binding; StayProvisioned / SkipShutdown share ForceDeallocate's sets and are
    # rejected by the cmdlet's runtime validation.
    Assert-ThrowsContains { Stop-AzVM -ResourceGroupName "rg" -Name "vm" -ForceDeallocate -Hibernate -Force -WhatIf -ErrorAction Stop; } "Parameter set cannot be resolved";
    Assert-ThrowsContains { Stop-AzVM -ResourceGroupName "rg" -Name "vm" -ForceDeallocate -StayProvisioned -Force -WhatIf -ErrorAction Stop; } "cannot be used together";
    Assert-ThrowsContains { Stop-AzVM -ResourceGroupName "rg" -Name "vm" -ForceDeallocate -SkipShutdown -Force -WhatIf -ErrorAction Stop; } "cannot be used together";
}

<#
.SYNOPSIS
Test Stop-AzVM -ForceDeallocate end to end against a live virtual machine.

.DESCRIPTION
This scenario creates a real VM and force deallocates it via Stop-AzVM -ForceDeallocate,
then asserts the VM reaches the deallocated power state. It must be recorded in Record mode
against a live subscription (see documentation/testing-docs/using-azure-test-framework.md).

NOTE: -ForceDeallocate is intended for VMs with ZoneMovement enabled. The enablement cmdlet
(Set-AzVMZoneMovement) is delivered in a separate change; when recording this test, target a
subscription/VM where the ForceDeallocate operation is accepted by the service.
#>
function Test-VirtualMachineStopForceDeallocateExecution
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    # Zone movement (and therefore -ForceDeallocate) is available in the eastus2euap canary region.
    $loc = "eastus2euap";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Create a zone-resilient VM pinned to a specific availability zone.
        $vmname = 'vm' + $rgname;
        $vmsize = "Standard_D2s_v4";
        $domainNameLabel = "d1" + $rgname;
        $zone = "3";
        $vmconfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize -Zone $zone -SecurityType "Standard";

        # Linux image (the subscription policy disallows non-compliant Windows VMs).
        $publisherName = "Canonical";
        $offer = "0001-com-ubuntu-server-jammy";
        $sku = "22_04-lts-gen2";
        $vmconfig = Set-AzVMSourceImage -VM $vmconfig -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest';

        # A zone-resilient VM requires a zone-redundant (ZRS) OS disk.
        $vmconfig = Set-AzVMOSDisk -VM $vmconfig -Name ($vmname + '-osdisk') -StorageAccountType "StandardSSD_ZRS" -CreateOption FromImage -Caching ReadWrite;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -Sku Standard -AllocationMethod Static -Zone $zone -DomainNameLabel $domainNameLabel;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $vmconfig = Add-AzVMNetworkInterface -VM $vmconfig -Id $nic.Id;

        # OS & credentials
        $user = "usertest";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vmconfig = Set-AzVMOperatingSystem -VM $vmconfig -Linux -ComputerName $computerName -Credential $cred;

        # Enable zone movement so the VM qualifies for -ForceDeallocate.
        $vmconfig = Set-AzVMZoneMovement -VM $vmconfig -IsEnabled $true;
        Assert-AreEqual $true $vmconfig.ResiliencyProfile.ZoneMovement.IsEnabled;

        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmconfig;

        # Confirm zone movement is enabled on the created VM.
        $createdVm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $true $createdVm.ResiliencyProfile.ZoneMovement.IsEnabled;

        # Force deallocate the running VM.
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -ForceDeallocate -Force;

        # Verify the VM reached the deallocated power state.
        $vmStatus = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;
        $powerState = ($vmStatus.Statuses | Where-Object { $_.Code -like "PowerState/*" }).Code;
        Assert-AreEqual "PowerState/deallocated" $powerState;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine Managed Disk
#>
function Test-VirtualMachineRemoteDesktop
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmSize = "Standard_E64s_v3";
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -EnableUltraSSD -Zone "1" -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServerHPCPack" -offer "WindowsServerHPCPack" -skus "2012R2" -version "4.5.5198";

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine

        $p.AdditionalCapabilities.UltraSSDEnabled = $false;
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-False {$vm.AdditionalCapabilities.UltraSSDEnabled};
        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;

        Assert-ThrowsContains { `
            Get-AzRemoteDesktopFile -ResourceGroupName $rgname -Name $vmname -LocalPath ".\file.rdp"; } `
            "The RDP file cannot be generated because the network interface of the virtual machine does not reference a PublicIP or an InboundNatRule of a public load balancer.";

        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -Zone "1" -Sku "Standard" -AllocationMethod "Static" -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;

        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nic | Set-AzNetworkInterfaceIpConfig -Name 'ipconfig1' -SubnetId $subnetId -PublicIpAddressId $pubip.Id | Set-AzNetworkInterface;

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;

        Get-AzRemoteDesktopFile -ResourceGroupName $rgname -Name $vmname -LocalPath ".\file.rdp";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Low Priority Virtual Machine
#>
function Test-LowPriorityVirtualMachine
{
# Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS2_v2';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -Priority 'Low' -EvictionPolicy 'Deallocate' -MaxPrice 0.1538 -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Create a Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname -DisplayHint Expand;
        Assert-AreEqual "Low" $vm.Priority;
        Assert-AreEqual "Deallocate" $vm.EvictionPolicy;
        Assert-AreEqual 0.1538 $vm.BillingProfile.MaxPrice;
        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;
        Assert-AreEqual "PowerState/running" $vmstate.Statuses[1].Code;

        Set-AzVM -ResourceGroupName $rgname -Name $vmname -SimulateEviction;

        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual "Low" $vm.Priority;
        Assert-AreEqual "Deallocate" $vm.EvictionPolicy;
        Assert-AreEqual 0.1538 $vm.BillingProfile.MaxPrice;

        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;
        Assert-AreEqual "PowerState/running" $vmstate.Statuses[1].Code;

        # Update the max price of the VM
        Assert-ThrowsContains { Update-AzVM -ResourceGroupName $rgname -VM $vm -MaxPrice 0.2; } `
            "Max price change is not allowed.";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test EncryptionAtHost Virtual Machine
#>
function Test-EncryptionAtHostVMNull
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS2_v2';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        [string]$domainNameLabel = "$vmname-$vmname".tolower();

        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -SecurityType $stnd;
        Assert-AreEqual $null $vm.SecurityProfile.encryptionathost

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $null $vm.SecurityProfile.encryptionAtHost
        Assert-AreEqual $null $vm.encryptionAtHost

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test EncryptionAtHost Virtual Machine
#>
function Test-EncryptionAtHostVM
{
# Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware

        $vmsize = 'Standard_DS2_v2';
        $vmname = 'vm' + $rgname;
        [string]$domainNameLabel = "$vmname-$vmname".tolower();

        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $stnd = "Standard";

        New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -EncryptionAtHost -SecurityType $stnd;

        # Get VM
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual True $vm.SecurityProfile.encryptionAtHost
        Assert-ThrowsContains { Update-AzVM -ResourceGroupName $rgname -VM $vm -EncryptionAtHost $false; } "can be updated only when VM is in deallocated state"

        #update vm with encryptionathost false
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
        Update-AzVM -ResourceGroupName $rgname -VM $vm -EncryptionAtHost $false;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual False $vm.SecurityProfile.encryptionAtHost

        #update vm with encryptionathost false
        Update-AzVM -ResourceGroupName $rgname -VM $vm -EncryptionAtHost $true;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual True $vm.SecurityProfile.encryptionAtHost
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}
<#
.SYNOPSIS
Test EncryptionAtHost Virtual Machine Default Param Set
#>
function Test-EncryptionAtHostVMDefaultParamSet
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS2_v2';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -EncryptionAtHost -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        # Storage Account (SA)
        $stoname = 'sto' + $rgname;
        $stotype = 'Standard_GRS';
        New-AzStorageAccount -ResourceGroupName $rgname -Name $stoname -Location $loc -Type $stotype;
        $stoaccount = Get-AzStorageAccount -ResourceGroupName $rgname -Name $stoname;

        $osDiskName = 'osDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/os.vhd";
        $dataDiskVhdUri1 = "https://$stoname.blob.core.windows.net/test/data1.vhd";
        $dataDiskVhdUri2 = "https://$stoname.blob.core.windows.net/test/data2.vhd";
        $dataDiskVhdUri3 = "https://$stoname.blob.core.windows.net/test/data3.vhd";

        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -VhdUri $osDiskVhdUri -Caching $osDiskCaching -CreateOption FromImage;

        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk1' -Caching 'ReadOnly' -DiskSizeInGB 10 -Lun 1 -VhdUri $dataDiskVhdUri1 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk2' -Caching 'ReadOnly' -DiskSizeInGB 11 -Lun 2 -VhdUri $dataDiskVhdUri2 -CreateOption Empty;
        $p = Add-AzVMDataDisk -VM $p -Name 'testDataDisk3' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -VhdUri $dataDiskVhdUri3 -CreateOption Empty;
        $p = Remove-AzVMDataDisk -VM $p -Name 'testDataDisk3';

        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        Assert-AreEqual $p.StorageProfile.OSDisk.Vhd.Uri $osDiskVhdUri;
        Assert-AreEqual $p.StorageProfile.DataDisks.Count 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[0].DiskSizeGB 10;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Lun 1;
        Assert-AreEqual $p.StorageProfile.DataDisks[0].Vhd.Uri $dataDiskVhdUri1;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Caching 'ReadOnly';
        Assert-AreEqual $p.StorageProfile.DataDisks[1].DiskSizeGB 11;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Lun 2;
        Assert-AreEqual $p.StorageProfile.DataDisks[1].Vhd.Uri $dataDiskVhdUri2;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";
        $img = 'a699494373c04fc0bc8f2bb1389d6106__Windows-Server-2012-Datacenter-201503.01-en.us-127GB.vhd';

        # $p.StorageProfile.OSDisk = $null;
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;

        # Image Reference
        $imgRef = Get-DefaultCRPImage -loc $loc;
        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        $p.StorageProfile.DataDisks = $null;

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual True $vm.SecurityProfile.encryptionAtHost

        # Remove
        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Set-AzVMOperatingSystem
#>
function Test-SetAzVMOperatingSystem
{
# Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS1_v2';
        $vmname = 'vm' + $rgname;
        $vmname2 = 'vm2' + $rgname;
        $vmname3 = 'vm3' + $rgname;
        $stnd = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;
        $p2 = New-AzVMConfig -VMName $vmname2 -VMSize $vmsize -SecurityType $stnd;
        $p3 = New-AzVMConfig -VMName $vmname3 -VMSize $vmsize -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        #1
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;
        #2
        $pubip2 = New-AzPublicIpAddress -Force -Name ('pubip2' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip2' + $rgname);
        $pubip2 = Get-AzPublicIpAddress -Name ('pubip2' + $rgname) -ResourceGroupName $rgname;
        $pubipId2 = $pubip2.Id;
        $nic2 = New-AzNetworkInterface -Force -Name ('nic2' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip2.Id;
        $nic2 = Get-AzNetworkInterface -Name ('nic2' + $rgname) -ResourceGroupName $rgname;
        $nicId2 = $nic2.Id;
        #3
        $pubip3 = New-AzPublicIpAddress -Force -Name ('pubip3' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip3' + $rgname);
        $pubip3 = Get-AzPublicIpAddress -Name ('pubip3' + $rgname) -ResourceGroupName $rgname;
        $pubipId3 = $pubip3.Id;
        $nic3 = New-AzNetworkInterface -Force -Name ('nic3' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip3.Id;
        $nic3 = Get-AzNetworkInterface -Name ('nic3' + $rgname) -ResourceGroupName $rgname;
        $nicId3 = $nic3.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        $p2 = Add-AzVMNetworkInterface -VM $p2 -Id $nicId2;
        $p3 = Add-AzVMNetworkInterface -VM $p3 -Id $nicId3;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -EnableAutoUpdate:$false -PatchMode "Manual";
        $p2 = Set-AzVMOperatingSystem -VM $p2 -Windows -ComputerName $computerName -Credential $cred -EnableAutoUpdate;
        $p3 = Set-AzVMOperatingSystem -VM $p3 -Windows -ComputerName $computerName -Credential $cred -EnableAutoUpdate -PatchMode "AutomaticByPlatform";

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServer" -offer "WindowsServer" -skus "2012-R2-Datacenter" -version "4.127.20180315";

        $p = ($imgRef | Set-AzVMSourceImage -VM $p);
        $p2 = ($imgRef | Set-AzVMSourceImage -VM $p2);
        $p3 = ($imgRef | Set-AzVMSourceImage -VM $p3);

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p2;
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p3;

        # Get VM
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname;
        $vm2 = Get-AzVM -Name $vmname2 -ResourceGroupName $rgname;
        $vm3 = Get-AzVM -Name $vmname3 -ResourceGroupName $rgname;
        Assert-AreEqual $vm.osProfile.WindowsConfiguration.PatchSettings.Patchmode "Manual"
        Assert-AreEqual $vm2.osProfile.WindowsConfiguration.PatchSettings.Patchmode "AutomaticByOS"
        Assert-AreEqual $vm3.osProfile.WindowsConfiguration.PatchSettings.Patchmode "AutomaticByPlatform"


        #updating existing VM using Set-AzVMOperatingSystem    "AutomaticByPlatform -> AutomaticByOS"
        $vm3 = Set-AzVMOperatingSystem -VM $vm3 -Windows -ComputerName $computerName -Credential $cred -EnableAutoUpdate -PatchMode "AutomaticByOS";
        Update-AzVM $rgname -vm $vm3;
        $vm3 = Get-AzVM -Name $vmname3 -ResourceGroupName $rgname;
        Assert-AreEqual $vm3.osProfile.WindowsConfiguration.PatchSettings.Patchmode "AutomaticByOS"

        #updating existing VM using Set-AzVMOperatingSystem    "AutomaticByOS -> AutomaticByPlatform"
        $vm2 = Set-AzVMOperatingSystem -VM $vm2 -Windows -ComputerName $computerName -Credential $cred -EnableAutoUpdate -PatchMode "automaticbyplatform";
        Update-AzVM $rgname -vm $vm2;
        $vm2 = Get-AzVM -Name $vmname2 -ResourceGroupName $rgname;
        Assert-AreEqual $vm2.osProfile.WindowsConfiguration.PatchSettings.Patchmode "AutomaticByPlatform"

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Set-AzVMOperatingSystem: if PatchMode is set to AutomaticByPlatForm, both [-ProvisionVMAgent] [-EnableAutoUpdate] has to be true, other wise it is an error.
#>
function Test-SetAzVMOperatingSystemError
{
# Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS1_v2';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -EnableAutoUpdate -DisableVMAgent -Patchmode "AutomaticByPlatform";

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServerHPCPack" -offer "WindowsServerHPCPack" -skus "2012R2" -version "4.5.5198";


        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine
        Assert-ThrowsContains { New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p; } "The patchMode 'AutomaticByPlatform' is invalid. For patchMode 'AutomaticByPlatform', the property 'enableAutomaticUpdates' must be set to true. Also, this operation cannot be performed when extension operations are disallowed. To allow, please ensure VM Agent is installed on the VM and the osProfile.allowExtensionOperations property is true.";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test HostGroup property is set on a VM correctly when HostGroup.Id is passed as a parameter.
#>
function Test-HostGroupPropertySetOnVirtualMachine
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        [string]$loc = Get-Location "Microsoft.Resources" "resourceGroups" "East US 2 EUAP";
        $loc = $loc.Replace(' ', '');

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Create a VM first
        $hostGroupName = $rgname + 'hostgroup'
        $hostGroup = New-AzHostGroup -ResourceGroupName $rgname -Name $hostGroupName -Location $loc -PlatformFaultDomain 2 -Zone "2";

        $hostName = $rgname + 'host'
        New-AzHost -ResourceGroupName $rgname -HostGroupName $hostGroupName -Name $hostName -Location $loc -Sku "ESv3-Type1" -PlatformFaultDomain 1;

        # VM Profile & Hardware
        $vmsize = 'Standard_E2s_v3';
        $vmname0 = 'v' + $rgname;
        $stnd = "Standard";

        # Creating a VM using simple parameter set
        $username = "admin01"
        $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
        $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password
        [string]$domainNameLabel = "vcrptestps7691-6f2166";

        $vm0 = New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname0 -Credential $cred -Zone "2" -Size $vmsize -HostGroupId $hostGroup.Id -DomainNameLabel $domainNameLabel -SecurityType $stnd;

        Assert-AreEqual $hostGroup.Id $vm0.HostGroup.Id;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Get-AzVMImage new parameters -OrderBy and -Top.
#>
function Test-VirtualMachineImageListTopOrderExpand
{
    # Setup
    $loc = Get-ComputeVMLocation;

    try
    {
        $pubNames = "MicrosoftWindowsServer";
        $pubNameFilter = '*Windows*';
        $offer = "windowsserver";
        $sku = "2025-datacenter";
        $numRecords = 3;
        $orderNameDesc = "name desc";
        $orderNameAsc = "name asc";

        # Test -Top
        $vmImagesTop = Get-AzVMImage -Location $loc -PublisherName $pubNames -Offer $offer -Sku $sku -Top $numRecords -Expand "properties";
        Assert-AreEqual $numRecords $vmImagesTop.Count;
        Assert-NotNull $vmImagesTop[0].Architecture;
        Assert-NotNull $vmImagesTop[0].HyperVGeneration;

        $vmImagesTop = Get-AzVMImage -Location $loc -PublisherName $pubNames -Offer $offer -Sku $sku -Top $numRecords -Expand "properties/imageDeprecationStatus"
        Assert-NotNull $vmImagesTop[0].ImageDeprecationStatus

        # Test -OrderBy
        $vmImagesOrderDesc = Get-AzVMImage -Location $loc -PublisherName $pubNames -Offer $offer -Sku $sku -OrderBy $orderNameDesc;
        $vmImagesOrderAsc = Get-AzVMImage -Location $loc -PublisherName $pubNames -Offer $offer -Sku $sku -OrderBy $orderNameAsc;

        if ($vmImagesOrderDesc.Count -gt 0)
        {
            $isLessThan = $vmImagesOrderDesc[0].Version -ge $vmImagesOrderAsc[0].Version;
            Assert-True { $isLessThan };
        }
    }
    finally
    {

	}

}

<#
.SYNOPSIS
This test can only run in Record mode. Several lines need to be uncommented for it to test the cmdlet.
Downloads the managed boot diagnostics of a Windows machine to a local file path.
#>
function Test-VirtualMachineBootDiagnostics
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS1_v2';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";
        # Create the file path on your machine, then set this variable to it.
        # $localPath = "C:\Users\adsandor\Documents\bootDiags"

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $stnd;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        #1
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        # Windows OS test case.
        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServerHPCPack" -offer "WindowsServerHPCPack" -skus "2012R2" -version "4.5.5198";


        $p = ($imgRef | Set-AzVMSourceImage -VM $p);

        # Virtual Machine
        $vm = New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;
        Assert-NotNull $vm;

        # Get Managed Boot Diagnostics
        # uncomment this when running locally.
        # Get-AzVmBootDiagnosticsData -ResourceGroupName $rgname -Name $vmname -Windows -LocalPath $localPath;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
	  }
}

<#
.SYNOPSIS
Test the Get-AzVm cmdlet when using VMs with the
same name across multiple Resource Groups.
#>
function Test-VirtualMachineGetVMNameAcrossResourceGroups
{
    # Setup
    $loc = "eastus";
    $rgname = Get-ComputeTestResourceName;
    $rgname2 = Get-ComputeTestResourceName;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        New-AzResourceGroup -Name $rgname2 -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_E2s_v3';
        $vmname1 = 'v' + $rgname;
        $vmname3 = 'v3' + $rgname;
        $stnd = "Standard";

        # Creating a VM using simple parameter set
        $username = "admin01"
        $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
        $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password

        $domainNameLabel1 = "domain1" + $rgname;
        $domainNameLabel2 = "domain2" + $rgname;
        $domainNameLabel3 = "domain3" + $rgname;

        $vm1 = New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname1 -Credential $cred -Zone "2" -Size $vmsize -DomainNameLabel $domainNameLabel1 -SecurityType $stnd;
        $vm2 = New-AzVM -ResourceGroupName $rgname2 -Location $loc -Name $vmname1 -Credential $cred -Zone "2" -Size $vmsize -DomainNameLabel $domainNameLabel2 -SecurityType $stnd;
        $vm3 = New-AzVM -ResourceGroupName $rgname2 -Location $loc -Name $vmname3 -Credential $cred -Zone "2" -Size $vmsize -DomainNameLabel $domainNameLabel3 -SecurityType $stnd;

        $vms = Get-AzVm -Name $vmname1 -Status;

        Assert-AreEqual 2 $vms.Count;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
        Clean-ResourceGroup $rgname2;
    }
}

<#
.SYNOPSIS

#>
function Test-VirtualMachineGetVMExtensionPiping
{
    # Setup
    $loc = "eastus";
    $rgname = Get-ComputeTestResourceName;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_E2s_v3';
        $vmname = 'v' + $rgname;
        $stnd = "Standard";

        # Creating a VM using simple parameter set
        $username = "admin01"
        $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
        $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password
        $domainNameLabel1 = "domain1" + $rgname;

        $vm1 = New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname -Credential $cred -Zone "2" -Size $vmsize -DomainNameLabel $domainNameLabel1 -SecurityType $stnd;

        # No error is thrown
        $vmExt = Get-AzVM -VM $vm1 | Get-AzVMExtension;

        # Test expected error message when missing ResourceGroup.
        $vmname2 = "errorvm";
        $vmConfig = New-AzVMConfig -Name $vmname2 -VMSize $vmsize -SecurityType $stnd;
        Assert-ThrowsContains {
            $vmError = $vmconfig | Get-AzVMExtension; } "The incoming virtual machine must have a 'resourceGroupName'.";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Windows machine enable hot patching, linux machines patchmode
#>
function Test-VirtualMachinePatchAPI
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_E2s_v3';
        $vmname0 = 'v' + $rgname;
        $stnd = "Standard";

        # Creating a VM using simple parameter set
        $username = "admin01";
        $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password;
        [string]$domainNameLabel = "d"+ $rgname;
        $computerName = 'test';
        $patchMode = "AutomaticByPlatform";

        # EnableHotPatching for Windows machine.
        $vm0 = New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname0 -Credential $cred -Zone "2" -Size $vmsize -DomainNameLabel $domainNameLabel -SecurityType $stnd;
        $p = Set-AzVMOperatingSystem -VM $vm0 -Windows -ComputerName $computerName -Credential $cred -EnableHotpatching -PatchMode $patchMode;
        Assert-True {$vm0.OSProfile.WindowsConfiguration.PatchSettings.EnableHotpatching};
        Assert-AreEqual $vm0.OSProfile.WindowsConfiguration.PatchSettings.PatchMode $patchMode;

        # Test Linux VM PatchMode scenario.
        # This currently requires creating a Linux (Ubuntu) VM manually in the Azure Portal as the DefaultCRPLinuxImageOffline cmd uses a
        # storage account that Compute does not currently support.
        $rgname2 = "adamddeast";
        $vmname = "linuxtest";
        $linuxvm = Get-AzVM -ResourceGroupName $rgname2 -Name $vmname;
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "usertest";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $vmset = Set-AzVMOperatingSystem -VM $linuxvm -Linux -ComputerName $computerName -Credential $cred -PatchMode $patchMode;

        Assert-AreEqual $linuxvm.OSProfile.LinuxConfiguration.PatchSettings.PatchMode $patchMode;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
	}
}

<#
.SYNOPSIS
Create VM using New-AzVM non-Default parameter set to test the hardcoded default VM size Standard_D2s_v3.
#>
function Test-NewAzVMDefaultingSize
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "eastus";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $defaultSize = "Standard_D2s_v3";
        $domainNameLabel = "d1" + $rgname;

        # Creating a VM using simple parameter set
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;

        Assert-NotNull $vm;
        Assert-AreEqual $vm.HardwareProfile.Vmsize $defaultSize;

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
	}
}

<#
.SYNOPSIS

#>
function Test-InvokeAzVMInstallPatch
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "eastus";#Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'vm' + $rgname;
        $vmsize = "Standard_B1s";
        $domainNameLabel = "d1" + $rgname;
        $stnd = "Standard";

        # Creating a VM
        $p = New-AzVmConfig -VMName $vmname -vmsize $vmsize -SecurityType $stnd;

        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $p = Set-AzVMSourceImage -VM $p -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest'

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel $domainNameLabel;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        $vm = New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $p
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname

        Assert-NotNull $vm;

        $patchResult = Invoke-azvminstallpatch -VM $vm -windows -RebootSetting 'Never' -MaximumDuration PT1H -ClassificationToIncludeForWindows critical

        Assert-AreEqual 'Succeeded' $patchResult.Status


    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
	}
}

<#
.SYNOPSIS
Windows machine enable hot patching, linux machines patchmode
#>
function Test-VirtualMachineAssessmentMode
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'vm' + $rgname;
        $vmsize = "Standard_B1s";
        $domainNameLabel = "d1" + $rgname;
        $stnd = "Standard";

        # Creating a VM
        $p = New-AzVmConfig -VMName $vmname -vmsize $vmsize -SecurityType $stnd;

        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $p = Set-AzVMSourceImage -VM $p -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest'

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel $domainNameLabel;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $assessmentMode = "AutomaticByPlatform";

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -AssessmentMode $assessmentMode;

        $vm = New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $p;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        Assert-NotNull $vm;

        Assert-AreEqual $vm.osProfile.WindowsConfiguration.PatchSettings.AssessmentMode "AutomaticByPlatform";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Windows machine test ensuring the EnableAutoUpdate value on the
provided VM is not overwritten.
#>
function Test-VirtualMachineEnableAutoUpdate
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'vm' + $rgname;
        $vmsize = "Standard_B1s";
        $domainNameLabel = "d1" + $rgname;
        $computerName = "v" + $rgname;

        # VM Credential
        $user = Get-ComputeTestResourceName;
        $password = Get-PasswordForVM;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Creating a VM
        $vmConfig = New-AzVmConfig -VMName $vmname -vmsize $vmsize;

        $vmSet = Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $computerName -Credential $cred -provisionVMAgent -EnableAutoUpdate:$false;
        Assert-AreEqual $vmSet.OSProfile.WindowsConfiguration.EnableAutomaticUpdates $false;

        $vmSet2 = Set-AzVMOperatingSystem -VM $vmSet -Windows -ComputerName $computerName -Credential $cred -provisionVMAgent -EnableAutoUpdate;
        Assert-AreEqual $vmSet2.OSProfile.WindowsConfiguration.EnableAutomaticUpdates $true;

        $vmSet3 = Set-AzVMOperatingSystem -VM $vmSet2 -Windows -ComputerName $computerName -Credential $cred -provisionVMAgent;
        Assert-AreEqual $vmSet3.OSProfile.WindowsConfiguration.EnableAutomaticUpdates $true;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Windows machine test ensuring the EnableAutoUpdate value on the
provided VM is not overwritten.
#>
function Test-CapacityReservation
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = 'indiasouthcentral';

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Tag @{ Owner = 'ComputeTest' } -Force;

        # create a CRG
        $CRGName = 'CRG' + $rgname
        New-AzCapacityReservationGroup -ResourceGroupName $rgname -Name $CRGName -Location $loc

        # Create 2 CR in CRG with two different skus
        $CRName1 = "cr1" + $rgname
        $Sku1 = "Standard_D2s_v3"
        $CRName2 = "cr2" + $rgname
        $Sku2 = "Standard_D4s_v3"
        $cr1 = New-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName1 -Sku $Sku1 -CapacityToReserve 4 -location $loc
        $cr2 = New-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2 -Sku $Sku2 -CapacityToReserve 4 -location $loc

        # try Get-CRG with InstanceView
        $CRG = Get-AzCapacityReservationGroup -ResourceGroupName $rgname -Name $CRGName -InstanceView
        Assert-AreEqual 2 $crg.InstanceView.CapacityReservations.count

        # try Get-CR  count == 2
        $CR = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName
        Assert-AreEqual 2 $CR.count

        # create credential
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation
        $vmname1 = '1' + $rgname;
        $domainNameLabel1 = "d1" + $rgname;
        $stnd = "Standard";
        $vnetName = 'vnet' + $rgname;
        $subnetConfig = New-AzVirtualNetworkSubnetConfig -Name 'default' -AddressPrefix '10.0.0.0/24' -DefaultOutboundAccess $false;
        New-AzVirtualNetwork -Name $vnetName -ResourceGroupName $rgname -Location $loc -AddressPrefix '10.0.0.0/16' -Subnet $subnetConfig | Out-Null;
        $vm1 = New-AzVM -ResourceGroupName $rgname -Name $vmname1 -Credential $cred -DomainNameLabel $domainNameLabel1 -CapacityReservationGroupId $CRG.id -Size $Sku1 -Location $loc -SecurityType $stnd -VirtualNetworkName $vnetName -SubnetName 'default'

        # Create one VM then update to associate with CRG
        $vmname2 = '2' + $rgname;
        $domainNameLabel2 = "d2" + $rgname;
        $vm2 = New-AzVM -ResourceGroupName $rgname -Name $vmname2 -Credential $cred -DomainNameLabel $domainNameLabel2 -Size $Sku2 -Location $loc -SecurityType $stnd -VirtualNetworkName $vnetName -SubnetName 'default'
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname2 -Force
        Update-AzVm -ResourceGroupName $rgname -vm $vm2 -CapacityReservationGroupId $CRG.id

        # get instance view of CR. verify
        $vm2 = Get-AzVM -ResourceGroupName $rgname -Name $vmname2
        $cr1 = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName1 -InstanceView
        $cr2 = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2 -InstanceView
        Assert-AreEqual $vm2.CapacityReservation.CapacityReservationGroup.id $CRG.id
        Assert-AreEqual $cr1.InstanceView.UtilizationInfo.VirtualMachinesAllocated.id $vm1.id
        Assert-AreEqual $cr2.VirtualMachinesAssociated[0].id $vm2.id

        # remove VMs
        Remove-AzVm -ResourceGroupName $rgname -Name $vmname1 -Force
        Remove-AzVm -ResourceGroupName $rgname -Name $vmname2 -Force

        # remove CRs
        Remove-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName1
        Remove-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2
        $CR = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName
        Assert-AreEqual 0 $CR.count

        # remove CRG
        Remove-AzCapacityReservationGroup -ResourceGroupName $rgname -Name $CRGName
        $CRG = Get-AzCapacityReservationGroup -ResourceGroupName $rgname
        Assert-AreEqual 0 $CRG.count

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Tests the creation of Future capacity reservations using the ScheduleProfileStart and
MinimumCommitmentDayCount parameters of New-AzCapacityReservation, and verifies the read-only
ScheduleProfile and instance view ReservationStateInfo returned by Get-AzCapacityReservation.

.NOTES
Re-recording this test (Record mode) requires:
- The target region ('eastus2euap') to have Future Capacity Reservations enabled.
- The subscription to have one of the AFEC feature flags registered:
  Microsoft.Compute/TestSubscription or Microsoft.Compute/FutureCapacityReservation.
#>
function Test-CapacityReservationFutureReservation
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = 'eastus2euap';
    $zone = "1"

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Tag @{ Owner = 'ComputeTest' } -Force;

        # Step 1: create a capacity reservation group
        $CRGName = 'CRG' + $rgname;
        New-AzCapacityReservationGroup -ResourceGroupName $rgname -Name $CRGName -Location $loc -Zone $zone;

        $sku1 = "Standard_DS1_v2"
        $sku2 = "Standard_A2_v2"

        # The start dates are computed from the current date, so the exact value returned by the
        # service is only deterministic when the test runs live. Guard the start-date assertions to
        # Record mode; in Playback the recorded response carries the date from the recording session.
        $testMode = Get-ComputeTestMode;

        # ModifiableUntil is only populated if the start date is 8+ weeks away from today
        $start1 = (Get-Date).AddDays(10).ToString("yyyy-MM-dd");

        # start2 includes an explicit time component and offset, which should also be accepted,
        # though the service will only consider the date when setting the scheduled start
        $start2Date = (Get-Date).AddDays(90).ToString("yyyy-MM-dd");
        $start2 = $start2Date + "T02:30:00+00:00";

        # Step 2: create a future reservation with only ScheduleProfileStart. The service
        # populates MinimumCommitmentDays with a default value.
        $CRName1 = "cr1" + $rgname;
        $cr1 = New-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName1 -Sku $sku1 -CapacityToReserve 4 -Location $loc -Zone $zone -ScheduleProfileStart $start1;
        Assert-NotNull $cr1.ScheduleProfile;
        if ($testMode -eq 'Record') {
            Assert-AreEqual ([datetimeoffset]$start1).Date ([datetimeoffset]$cr1.ScheduleProfile.Start).Date;
        }
        Assert-NotNull $cr1.ScheduleProfile.MinimumCommitmentDays;
        Assert-Null $cr1.ScheduleProfile.ModifiableUntil;

        # Step 3: create a future reservation with both ScheduleProfileStart and MinimumCommitmentDayCount
        $CRName2 = "cr2" + $rgname;
        $cr2 = New-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2 -Sku $sku2 -CapacityToReserve 4 -Location $loc -Zone $zone -ScheduleProfileStart $start2 -MinimumCommitmentDayCount 30;
        if ($testMode -eq 'Record') {
            Assert-AreEqual ([datetimeoffset]$start2).Date ([datetimeoffset]$cr2.ScheduleProfile.Start).Date;
        }
        Assert-AreEqual 30 $cr2.ScheduleProfile.MinimumCommitmentDays;

        # Step 4: verify the schedule profile persisted server-side, including the read-only ModifiableUntil
        $cr2 = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2;
        if ($testMode -eq 'Record') {
            Assert-AreEqual ([datetimeoffset]$start2).Date ([datetimeoffset]$cr2.ScheduleProfile.Start).Date;
        }
        Assert-AreEqual 30 $cr2.ScheduleProfile.MinimumCommitmentDays;
        Assert-NotNull $cr2.ScheduleProfile.ModifiableUntil;

        # Step 5: the instance view of a future reservation contains the reservation state
        $cr2InstanceView = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2 -InstanceView;
        Assert-NotNull $cr2InstanceView.InstanceView.ReservationStateInfo;
        Assert-NotNull $cr2InstanceView.InstanceView.ReservationStateInfo.ReservationState;

        # remove CRs
        Remove-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName1
        Remove-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName -Name $CRName2
        $CR = Get-AzCapacityReservation -ResourceGroupName $rgname -ReservationGroupName $CRGName
        Assert-AreEqual 0 $CR.count
    }
    finally
    {
        # Cleanup
        Remove-AzResourceGroup -Name $rgname -Force -ErrorAction SilentlyContinue;
    }
}

function Test-VMwithSSHKey
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;


        # create credential
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation
        $vmname = '1' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $sshKeyName = "s" + $rgname
        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -Image CentOS85Gen2 -DomainNameLabel $domainNameLabel -SshKeyname $sshKeyName -generateSshkey

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname
        $sshKey = Get-AzSshKey -ResourceGroupName $rgname -Name $sshKeyName

        #assert compare
        Assert-AreEqual $vm.OSProfile.LinuxConfiguration.Ssh.PublicKeys[0].KeyData $sshKey.publickey

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine UserData feature.
#>
function Test-VMUserData
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $defaultSize = "Standard_D2s_v3";
        $domainNameLabel = "d1" + $rgname;
        $stnd = "Standard";

        $text = "this isvm encoded";
        $bytes = [System.Text.Encoding]::Unicode.GetBytes($text);
        $encodedText = [Convert]::ToBase64String($bytes);
        $userData = $encodedText;

        # Creating a VM using simple parameter set
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -UserData $userData -SecurityType $stnd;

        $vmGet = Get-AzVM -ResourceGroupName $rgname -Name $vmname -UserData;
        Assert-AreEqual $userData $vmGet.UserData;

        #Update Userdata test
        $text = "this is vm update";
        $bytes = [System.Text.Encoding]::Unicode.GetBytes($text);
        $encodedTextVMUp = [Convert]::ToBase64String($bytes);

        Stop-AzVM -ResourceGroupName $rgname -Name $vmname -Force;
        Update-AzVM -ResourceGroupName $rgname -VM $vmGet -UserData $encodedTextVMUp;

        $vmGet2 = Get-AzVM -ResourceGroupName $rgname -Name $vmname -UserData;
        Assert-AreEqual $encodedTextVMUp $vmGet2.UserData;

        #Null UserData test
        Update-AzVm -ResourceGroupName $rgname -VM $vmGet -UserData "";
        $vmGet3 = Get-AzVM -ResourceGroupName $rgname -Name $vmname -UserData;
        Assert-Null $vmGet3.Userdata;

        #New-AzVMConfig test
        $vmname2 = 'vm2' + $rgname;
        $vmsize2 = "Standard_B1s";
        $domainNameLabel2 = "d2" + $rgname;
        $computerName2 = "v2" + $rgname;
        $identityType = "SystemAssigned";
        $text3 = "this is vm third encoded";
        $bytes3 = [System.Text.Encoding]::Unicode.GetBytes($text3);
        $encodedText3 = [Convert]::ToBase64String($bytes3);

        # Creating a VM
        $p = New-AzVmConfig -VMName $vmname2 -vmsize $vmsize2 -Userdata $encodedText3 -IdentityType $identityType -SecurityType $stnd;
        Assert-AreEqual $encodedText3 $p.UserData;

        $publisherName = "MicrosoftWindowsServer"
        $offer = "WindowsServer"
        $sku = "2019-DataCenter"
        $p = Set-AzVMSourceImage -VM $p -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest'

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel $domainNameLabel2;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent;

        $vm = New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $p;
        $vmGet2 = Get-AzVM -ResourceGroupName $rgname -Name $vmname2 -UserData;
        Assert-AreEqual $encodedText3 $vmGet2.Userdata;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine UserData feature.
#>
function Test-VMUserDataBase64Encoded
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $defaultSize = "Standard_D2s_v3";
        $domainNameLabel = "d1" + $rgname;

        $text = "this isvm encoded";
        $bytes = [System.Text.Encoding]::Unicode.GetBytes($text);
        $encodedText = [Convert]::ToBase64String($bytes);
        $userData = $encodedText;

        # Creating a VM using simple parameter set
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        Start-Transcript -Path "transcript.txt";
        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -UserData $text;
        Stop-Transcript;

        $wordToFind= "The provided UserData parameter value was not Base64 encoded.";
        $file = (Get-Content -path "transcript.txt") -join ' ';
        Assert-True { $file -match $wordToFind } ;

        $vmGet = Get-AzVM -ResourceGroupName $rgname -Name $vmname -UserData;
        Assert-AreEqual $userData $vmGet.UserData;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine creation process does not create a Public IP Address when it is
not provided as a parameter.
When using a VM Config object, this problem does not occur.
#>
function Test-VMNoPublicIPAddress
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $domainNameLabel = "d1" + $rgname;

        # Creating a VM using simple parameter set
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;

        # Check that no PublicIPAddress resource was created.
        $publicIPAddress = Get-AzPublicIpAddress -ResourceGroupName $rgname;
        Assert-Null $publicIPAddress;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine creation process with a Public IP Address when it is
provided as a parameter.
When PublicIpSku is not specified, it should be Standard Sku by default 
(Since Az 13.0.0 and Az.Compute 9.0.0).
#>
function Test-VMWithPublicIPAddressStandardSku
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        $pipName = "test-pip-standard";
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $domainNameLabel = "d1" + $rgname;

        # Creating a VM using simple parameter set
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -PublicIPAddressName $pipName;

        # Check that no PublicIPAddress resource was created.
        $publicIPAddress = Get-AzPublicIpAddress -ResourceGroupName $rgname -Name $pipName;
        Assert-AreEqual $publicIPAddress.Sku.Name "Standard";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine Force Delete
#>
function Test-ForceDelete
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $domainNameLabel = "d1" + $rgname;

        # Creating a VM using simple parameterset
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;

        Remove-AzVM -ResourceGroupName $rgname -Name $vmname -ForceDeletion $true -Force;

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machine DiffDiskPlacement feature.
#>
function Test-VirtualMachineDiffDiskPlacement
{
    # Setup
    $rgname = Get-ComputeTestResourceName;

    try
    {
        ## Cache Disk Test ##
        # Common
        $loc = Get-ComputeVMLocation;

        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_DS3_v2';
        $vmname = 'vm' + $rgname;
        $securityTypeStnd = "Standard";

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        # OS & Image
        $user = "Foo12";
        $password = Get-PasswordForVM;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $diffDiskPlacement = "CacheDisk";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOperatingSystem -Windows -ComputerName $computerName -Credential $cred `
             | Set-AzVMOSDisk -DiffDiskSetting "Local" -DiffDiskPlacement $diffDiskPlacement -Caching 'ReadOnly' -CreateOption FromImage;

        $imgRef = Create-ComputeVMImageObject -loc "eastus" -publisherName "MicrosoftWindowsServerHPCPack" -offer "WindowsServerHPCPack" -skus "2012R2" -version "4.5.5198";
        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname -Location $loc;

        # Get VM
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname;

        # Validate DiffDiskPlacement
        Assert-AreEqual $vm.StorageProfile.OsDisk.DiffDiskSettings.Placement $diffDiskPlacement;


        ## Resource Disk Test ##
        $loc = "eastus2euap";
        $rgname2 = Get-ComputeTestResourceName;
        New-AzResourceGroup -Name $rgname2 -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'vm' + $rgname2;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname2) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname2) -ResourceGroupName $rgname2 -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname2) -ResourceGroupName $rgname2 -Location $loc -AllocationMethod Dynamic -DomainNameLabel ('pubip' + $rgname2);
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname2) -ResourceGroupName $rgname2 -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nicId = $nic.Id;

        # OS & Image
        $user = "Foo12";
        $password = Get-PasswordForVM;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $diffDiskPlacement = "ResourceDisk";
        $vmsize = 'Standard_B4ms';

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -SecurityType $securityTypeStnd `
             | Add-AzVMNetworkInterface -Id $nicId -Primary `
             | Set-AzVMOperatingSystem -Linux -ComputerName $computerName -Credential $cred `
             | Set-AzVMOSDisk -DiffDiskSetting "Local" -DiffDiskPlacement $diffDiskPlacement -Caching 'ReadOnly' -CreateOption FromImage;# -DiskSizeInGB 30;# tried adding disksize

        # I had to create a VM and Capture an image from it to meet the size requirements for the Resource Disk value.
        # The VM I made with a source image of Ubuntu 18.04 LTS Gen 1, and size Standard_B4ms.
        # Choose the 'Capture a managed version' option when capturing the image.
        $imgRef = Get-AzImage -ResourceGroupName "adsandordiff" -ImageName "vmdiffubunImage";
        $imgRef | Set-AzVMSourceImage -VM $p | New-AzVM -ResourceGroupName $rgname2 -Location $loc;

        # Get VM
        $vm = Get-AzVM -Name $vmname -ResourceGroupName $rgname2;

        # Validate DiffDiskPlacement
        Assert-AreEqual $vm.StorageProfile.OsDisk.DiffDiskSettings.Placement $diffDiskPlacement;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
        Clean-ResourceGroup $rgname2;
    }
}

<#
.SYNOPSIS
Test Virtual Machine Hibernate feature.
#>
function Test-VirtualMachineHibernate
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "eastus";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # New-AzVMConfig test
        $vmname = 'vm2' + $rgname;
        $vmsize = "Standard_B1s";
        $domainNameLabel2 = "d2" + $rgname;
        $computerName2 = "v2" + $rgname;
        $identityType = "SystemAssigned";
        $hibernationEnabled = $true;
        $hibernationDisabled = $false;

        # Creating a VM
        $securityTypeStnd = "Standard";
        $vmconfig = New-AzVmConfig -VMName $vmname -vmsize $vmsize -IdentityType $identityType -HibernationEnabled -SecurityType $securityTypeStnd;

        $publisherName = "MicrosoftWindowsServer";
        $offer = "WindowsServer";
        $sku = "2019-DataCenter";
        $vmconfig = Set-AzVMSourceImage -VM $vmconfig -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest';

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel $domainNameLabel2;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $vmconfig = Add-AzVMNetworkInterface -VM $vmconfig -Id $nicId;

        # OS & Image
        $user = "usertest";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $vmconfig = Set-AzVMOperatingSystem -VM $vmconfig -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent;

        New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $vmconfig;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $hibernationEnabled $vm.AdditionalCapabilities.HibernationEnabled;

        # Update HibernationEnabled
        $job = Stop-AzVm -ResourceGroupName $rgname -Name $vmname -Force -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Update-AzVm -ResourceGroupName $rgname -VM $vm -HibernationEnabled:$false;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $hibernationDisabled $vm.AdditionalCapabilities.HibernationEnabled;
        Update-AzVm -ResourceGroupName $rgname -VM $vm -HibernationEnabled:$true;

        $job = Start-AzVm -ResourceGroupName $rgname -Name $vmname -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;

        # Stop with Hibernate
        $job = Stop-AzVm -ResourceGroupName $rgname -Name $vmname -Hibernate -Force -AsJob;
        $result = $job | Wait-Job;
        Assert-AreEqual "Completed" $result.State;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test the VM vCPU feature in New-AzVm, New-AzVmConfig, and Update-AzVm.
#>
function Test-VMvCPUFeatures
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "eastus";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'v' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        #$vmSize = 'Standard_DS3_v2';
        $vmSize = 'Standard_D4s_v4';
        $vCPUsCore1 = 1;
        $vCPUsAvailable1 = 1;
        $vCPUsCoreInitial = 2;
        $vCPUsAvailableInitial = 4;
        $stnd = "Standard";

        # Creating a VM using simple parameter set
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -Size $vmSize -vCPUCountPerCore $vCPUsCoreInitial -vCPUCountAvailable $vCPUsAvailableInitial -SecurityType $stnd;
        Assert-AreEqual $vCPUsAvailableInitial $vm.HardwareProfile.VmSizeProperties.VCPUsAvailable;
        Assert-AreEqual $vCPUsCoreInitial $vm.HardwareProfile.VmSizeProperties.VCPUsPerCore;

        $vmUp = Update-AzVm -ResourceGroupName $rgname -VM $vm -vCPUCountAvailable $vCPUsAvailable1 -vCPUCountPerCore $vCPUsCore1;

        $vmGet = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $vCPUsAvailable1 $vmGet.HardwareProfile.VmSizeProperties.VCPUsAvailable;
        Assert-AreEqual $vCPUsCore1 $vmGet.HardwareProfile.VmSizeProperties.VCPUsPerCore;


        # New-AzVMConfig test
        $vmname = 'vm2' + $rgname;
        $vmSize = 'Standard_DS3_v2';
        $domainNameLabel2 = "d2" + $rgname;
        $computerName2 = "v2" + $rgname;
        $identityType = "SystemAssigned";

        # Creating a VM
        $vmconfig = New-AzVmConfig -VMName $vmname -vmsize $vmsize -IdentityType $identityType -vCPUCountAvailable $vCPUsAvailable1 -vCPUCountPerCore $vCPUsCore1 -SecurityType $stnd;

        $publisherName = "MicrosoftWindowsServer";
        $offer = "WindowsServer";
        $sku = "2019-DataCenter";
        $vmconfig = Set-AzVMSourceImage -VM $vmconfig -PublisherName $publisherName -Offer $offer -Skus $sku -Version 'latest';

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel $domainNameLabel2;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $vmconfig = Add-AzVMNetworkInterface -VM $vmconfig -Id $nicId;

        # OS & Image
        $user = "usertest";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $vmconfig = Set-AzVMOperatingSystem -VM $vmconfig -Windows -ComputerName $computerName -Credential $cred;

        New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $vmconfig;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $vCPUsAvailable1 $vm.HardwareProfile.VmSizeProperties.VCPUsAvailable;
        Assert-AreEqual $vCPUsCore1 $vm.HardwareProfile.VmSizeProperties.VCPUsPerCore;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test processor mode support in New-AzVMConfig, New-AzVM, and Update-AzVM.
#>
function Test-VMProcessorModeFeatures
{
    $rgname = Get-ComputeTestResourceName
    $loc = "eastus2euap"

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force

        # Step 1: Verify New-AzVMConfig processor mode values and omission behavior
        $vmConfigDeterministic = New-AzVMConfig -VMName ("det" + $rgname) -VMSize "Standard_E2pds_v8" -ProcessorMode "Deterministic"
        Assert-AreEqual "Deterministic" $vmConfigDeterministic.HardwareProfile.ProcessorMode

        $vmConfigOpportunistic = New-AzVMConfig -VMName ("opp" + $rgname) -VMSize "Standard_E2pds_v8" -ProcessorMode "Opportunistic"
        Assert-AreEqual "Opportunistic" $vmConfigOpportunistic.HardwareProfile.ProcessorMode

        $vmConfigDefault = New-AzVMConfig -VMName ("default" + $rgname) -VMSize "Standard_E2pds_v8"
        Assert-Null $vmConfigDefault.HardwareProfile.ProcessorMode

        # Step 2: Record the service validation response for the requested preview configuration
        $vmName = "vm" + $rgname
        $domainNameLabel = "d" + $rgname
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
        $cred = New-Object System.Management.Automation.PSCredential ("admin01", $securePassword)

        Assert-ThrowsContains {
            New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmName -Credential $cred -DomainNameLabel $domainNameLabel -Image "Win2019Datacenter" -Size "Standard_E2pds_v8" -ProcessorMode "Deterministic"
        } "Standard_E2pds_v8"
    }
    finally
    {
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test SpotPlus priority on a virtual machine.

.DESCRIPTION
SpotPlus is the next generation of Azure Spot. It is accepted wherever 'Spot' is accepted on the
-Priority parameter, and -EvictionPolicy / -MaxPrice keep their Spot semantics. Priority is
create-time only and cannot be changed afterwards.
Requires the 'Microsoft.Compute/SpotPlus' subscription feature and a region where it is enabled.
#>
function Test-VirtualMachineSpotPlusPriority
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        $loc = 'eastus2';
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_D2s_v5';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";

        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -Priority 'SpotPlus' -EvictionPolicy 'Deallocate' -MaxPrice -1 -SecurityType $stnd;

        # SpotPlus maps onto the virtual machine model before the request is sent.
        Assert-AreEqual 'SpotPlus' $p.Priority;
        Assert-AreEqual 'Deallocate' $p.EvictionPolicy;
        Assert-AreEqual -1 $p.BillingProfile.MaxPrice;

        # NRP
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;

        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;

        # OS & Image
        $user = "Foo2";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';

        $p = Set-AzVMOperatingSystem -VM $p -Windows -ComputerName $computerName -Credential $cred;

        # Use an explicit image reference. Get-DefaultCRPImage queries 'locations/publishers',
        # which does not support the 2026-04-01 api-version that SpotPlus requires.
        $p = Set-AzVMSourceImage -VM $p -PublisherName 'MicrosoftWindowsServer' -Offer 'WindowsServer' -Skus '2019-Datacenter' -Version 'latest';

        # Create a SpotPlus Virtual Machine. This mirrors the documented New-AzVMConfig example:
        # a config object piped into New-AzVM, which uses the default parameter set and therefore
        # exercises the best-effort BGInfo extension step on the way through.
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;

        # The service round-trips SpotPlus and never downgrades it to Spot.
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname -DisplayHint Expand;
        Assert-AreEqual "SpotPlus" $vm.Priority;
        Assert-AreEqual "Deallocate" $vm.EvictionPolicy;
        Assert-AreEqual -1 $vm.BillingProfile.MaxPrice;

        $vmstate = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;
        Assert-AreEqual "PowerState/running" $vmstate.Statuses[1].Code;

        # Priority is create-time only, so the max price cannot be changed afterwards.
        Assert-ThrowsContains { Update-AzVM -ResourceGroupName $rgname -VM $vm -MaxPrice 0.2; } `
            "Max price change is not allowed.";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Test GetVirtualMachineById Parameter Set
#>
function Test-GetVirtualMachineById
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'testvm2';
        $domainNameLabel = "d1" + $rgname;

        # Creating a VM using simple parameterset
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;

        $res = "/subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/resourceGroups/"+$rgname+"/providers/Microsoft.Compute/virtualMachines/testvm2"
        $getvm = Get-AzVM -ResourceId $res
        Assert-NotNull $getvm
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test VM PlatformFaultDomain
#>
function Test-VirtualMachinePlatformFaultDomain
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;

        $vnetname = "myVnet";
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $vmssName = "vmss" + $rgname;
        $FaultDomainNumber = 2;
        $vmssFaultDomain = 3;

        $OSDiskName = $vmname + "-osdisk";
        $NICName = $vmname+ "-nic";
        $NSGName = $vmname + "-NSG";
        $OSDiskSizeinGB = 128;
        $VMSize = "Standard_DS2_v2";
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2019-Datacenter";
        $stnd = "Standard";

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;

        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;

        $vmssConfig = New-AzVmssConfig -Location $loc -PlatformFaultDomainCount $vmssFaultDomain -SkuName $vmsize -SecurityType $stnd;
        $VMSS = New-AzVmss -ResourceGroupName $RGName -Name $VMSSName -VirtualMachineScaleSet $vmssConfig -Verbose;

        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $RGName -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $RGName -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM
        $vmConfig = New-AzVMConfig -VMName $vmName -VMSize $VMSize  -VmssId $VMSS.Id -PlatformFaultDomain $FaultDomainNumber -SecurityType $stnd ;
        Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmName -Credential $cred ;
        Set-AzVMOSDisk -VM $vmConfig -StorageAccountType "Premium_LRS" -Caching ReadWrite -Name $OSDiskName -DiskSizeInGB $OSDiskSizeinGB -CreateOption FromImage ;
        Set-AzVMSourceImage -VM $vmConfig -PublisherName $PublisherName -Offer $Offer -Skus $SKU -Version latest ;
        Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        New-AzVM -ResourceGroupName $RGName -Location $loc -VM $vmConfig ;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmName;

        Assert-AreEqual $vm.PlatformFaultDomain $FaultDomainNumber;

        # Create VM using Default Parameter set
        $domainNameLabel = "d1" + $rgname;
        $vmnameDef = "defvm" + $rgname;
        $platformFaultDomainVMDefaultSet = 2;
        $vmDef = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel -PlatformFaultDomain $platformFaultDomainVMDefaultSet -VmssId $VMSS.Id -SecurityType "Standard";

        Assert-AreEqual $vmDef.PlatformFaultDomain $platformFaultDomainVMDefaultSet;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test to ensure the TimeCreated property is returned in the VM and VMSS models.
#>
function Test-VMandVMSSTimeCreated
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vnetname = "myVnet";
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $vmssName = "vmss" + $rgname;
        $FaultDomainNumber = 2;
        $vmssFaultDomain = 3;

        # Creating a new vmss
        $VmSku = "Standard_E2s_v3"
        $domainNameLabel = "d1"+ $rgname;
        $vmssname = "MyVmss"
        $username = "admin01"
        $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
        $cred = new-object -typename System.Management.Automation.PSCredential -argumentlist $username, $password
        New-AzVmss -Name $vmssname -ResourceGroup $rgname -Credential $cred -HostGroupId $hostGroup.Id -Zone $zone -VmSize $VmSku -DomainNameLabel $domainNameLabel
        $vmss = Get-AzVmss -ResourceGroupName $rgname -Name $vmssname;
        Assert-NotNull $vmss.TimeCreated;


        # Creating a VM using Simple parameterset
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Create VM using Default Parameter set
        $domainNameLabel = "d2" + $rgname;
        $vmname = "vmnam";
        New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-NotNull $vm.TimeCreated;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test confidential vm set-azvmosdisk SecureEncryptionType feature
#>
function Test-ConfidentialVMSetAzVmOsDisk
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "northeurope";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Set-AzVmOsDisk test, VMGuestStateOnly scenario.
        $vmname = 'vm' + $rgname;
        $vmSize = "Standard_DC2as_v5";
        $domainNameLabel2 = "d2" + $rgname;
        $computerName = "v2" + $rgname;
        $identityType = "SystemAssigned";
        $loc = 'northeurope';
        $secureEncrypt = 'VMGuestStateOnly';
        $vmSecurityType = "ConfidentialVM";
        $user = "admin01";
        $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $virtualMachine = New-AzVMConfig -VMName $VMName -VMSize $vmSize;
        $VirtualMachine = Set-AzVMOperatingSystem -VM $VirtualMachine -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -EnableAutoUpdate;
        $VirtualMachine = Set-AzVMSourceImage -VM $VirtualMachine -PublisherName 'MicrosoftWindowsServer' -Offer 'windowsserver' -Skus '2022-datacenter-smalldisk-g2' -Version "latest";

        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel $domainNameLabel2;
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;


        $VirtualMachine = Add-AzVMNetworkInterface -VM $VirtualMachine -Id $nicId;

        $VirtualMachine = Set-AzVMOSDisk -VM $VirtualMachine -StorageAccountType "StandardSSD_LRS" -CreateOption "FromImage" -SecurityEncryptionType $secureEncrypt;
        $VirtualMachine = Set-AzVmSecurityProfile -VM $VirtualMachine -SecurityType $vmSecurityType;
        $VirtualMachine = Set-AzVmUefi -VM $VirtualMachine -EnableVtpm $true -EnableSecureBoot $true;

        New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $VirtualMachine;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $secureEncrypt $vm.StorageProfile.OsDisk.ManagedDisk.SecurityProfile.SecurityEncryptionType;


        # Set-AzVmOsDisk test, DiskWithVMGuestState scenario.
        $secureEncryptDisk = 'DiskWithVMGuestState';
        $vmname = 'vm3' + $rgname;
        $vmSize = "Standard_DC2as_v5";
        $domainNameLabel2 = "d3" + $rgname;
        $computerName = "v3" + $rgname;
        $identityType = "SystemAssigned";
        $loc = 'northeurope';
        $subnetPrefix = "subnet2";
        $vnetPrefix = "vnet2";
        $pubIpPrefix = "pubip2";
        $nicPrefix = "nic2";
        $secureEncryptGuestState = 'DiskWithVMGuestState';
        $vmSecurityType = "ConfidentialVM";

        $virtualMachine = New-AzVMConfig -VMName $VMName -VMSize $vmSize;
        $VirtualMachine = Set-AzVMOperatingSystem -VM $VirtualMachine -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -EnableAutoUpdate;
        $VirtualMachine = Set-AzVMSourceImage -VM $VirtualMachine -PublisherName 'MicrosoftWindowsServer' -Offer 'windowsserver' -Skus '2022-datacenter-smalldisk-g2' -Version "latest";

        $subnet = New-AzVirtualNetworkSubnetConfig -Name ($subnetPrefix + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ($vnetPrefix + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ($vnetPrefix + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ($pubIpPrefix + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Dynamic -DomainNameLabel $domainNameLabel2;
        $pubip = Get-AzPublicIpAddress -Name ($pubIpPrefix + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ($nicPrefix + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ($nicPrefix + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;


        $VirtualMachine = Add-AzVMNetworkInterface -VM $VirtualMachine -Id $nicId;

        $VirtualMachine = Set-AzVMOSDisk -VM $VirtualMachine -StorageAccountType "StandardSSD_LRS" -CreateOption "FromImage" -SecurityEncryptionType $secureEncryptGuestState;
        $VirtualMachine = Set-AzVmSecurityProfile -VM $VirtualMachine -SecurityType $vmSecurityType;
        $VirtualMachine = Set-AzVmUefi -VM $VirtualMachine -EnableVtpm $true -EnableSecureBoot $true;

        New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $VirtualMachine;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;

        Assert-AreEqual $secureEncryptDisk $vm.StorageProfile.OsDisk.ManagedDisk.SecurityProfile.SecurityEncryptionType;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test confidential vm, set-azvmosdisk based on these wiki steps.
New parameters are
1) SecurityEncryptionType
2) SecureVMDiskEncryptionSet
https://dev.azure.com/msazure/AzureWiki/_wiki/wikis/AzureWiki.wiki/232000/How-to-Provision-a-CVM-with-customer-managed-key-(CMK)-using-Azure-CLI
#>
function Test-ManualConfidentialVMSetAzVmOsDiskDesIdDiskWithVMGuest
{
    # Setup
    #$rgname = Get-ComputeTestResourceName;
    $loc = "northeurope";
    $rgname = "adsandwiki57";

    try
    {
        <#
        The below script runs assuming that these below steps were manually run beforehand.
        This script uses Data Plane Operations, which our test framework does not support.
        $rgname = "adsandwiki57";
        $loc = 'northeurope';
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $vmname = 'v' + 'vmdesnop';
        $vmSize = "Standard_DC2as_v5";
        $domainNameLabel2 = "d" + $rgname;
        $computerName = "c" + "compnam";
        $identityType = "SystemAssigned";
        $subnetPrefix = "subnet2";
        $vnetPrefix = "vnet2";
        $pubIpPrefix = "pubip2";
        $nicPrefix = "nic2";
        $secureEncryptGuestState = 'DiskWithVMGuestState';
        $vmSecurityType = "ConfidentialVM";
        $user = "admin01";
        $password = $PLACEHOLDER;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $kvname = "kv" + $rgname;
        $keyname = "k" + $rgname;
        $desName= "des" + $rgname;

        # New-AzKeyVault -Name $kvName -Location $loc -ResourceGroupName $rgName -Sku Premium -EnablePurgeProtection -EnabledForDiskEncryption;
        $KeyVault = $kvName;
        $resourceGroup = $rgname;
        $region = $loc;
        New-AzKeyVault -Name $KeyVault -Location $loc -ResourceGroupName $rgName -Sku Premium -EnablePurgeProtection -EnabledForDiskEncryption;

        #  install-module -name "Az.Resources" -AllowClobber -Force
        $cvmAgent = Get-AzADServicePrincipal -ApplicationId 'bf7b6499-ff71-4aa2-97a4-f372087be7f0';
        Set-AzKeyVaultAccessPolicy -VaultName $kvName -ResourceGroupName $rgname -ObjectId $cvmAgent.id -PermissionsToKeys get,release;

        # Add Key vault Key
        $KeyName = $keyname;
        $KeySize = 3072;

        Add-AzKeyVaultKey -VaultName $kvname -Name $KeyName -Size $KeySize -KeyOps wrapKey,unwrapKey -KeyType RSA -Destination HSM -Exportable -UseDefaultCVMPolicy;

        # Capture Keyvault and key details
        $encryptionKeyVaultId = (Get-AzKeyVault -VaultName $kvName -ResourceGroupName $rgName).ResourceId;
        $encryptionKeyURL = (Get-AzKeyVaultKey -VaultName $kvName -KeyName $keyName).Key.Kid;
        #>

        $vmname = 'v' + 'vmdesnop';
        $vmSize = "Standard_DC2as_v5";
        $domainNameLabel2 = "d" + $rgname;
        $computerName = "c" + "compnam";
        $identityType = "SystemAssigned";
        $subnetPrefix = "subnet2";
        $vnetPrefix = "vnet2";
        $pubIpPrefix = "pubip2";
        $nicPrefix = "nic2";
        $secureEncryptGuestState = 'DiskWithVMGuestState';
        $vmSecurityType = "ConfidentialVM";
        $user = "admin01";
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $kvname = "kv" + $rgname;
        $keyname = "k" + $rgname;
        $desName= "des" + $rgname;

        $encryptionKeyVaultId = "/subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/resourceGroups/adsandwiki57/providers/Microsoft.KeyVault/vaults/kvadsandwiki57";
        $encryptionKeyURL = "https://kvadsandwiki57.vault.azure.net/keys/kadsandwiki57/3bacce5d72d147a785ecf79d4b1dc9b0";

        # Create new DES Config and DES
        $diskEncryptionType = "ConfidentialVmEncryptedWithCustomerKey";
        $desConfig = New-AzDiskEncryptionSetConfig -Location $loc -SourceVaultId $encryptionKeyVaultId -KeyUrl $encryptionKeyURL -IdentityType SystemAssigned -EncryptionType $diskEncryptionType;
        New-AzDiskEncryptionSet -ResourceGroupName $rgName -Name $desName -DiskEncryptionSet $desConfig;

        $diskencset = Get-AzDiskEncryptionSet -ResourceGroupName $rgname -Name $desName;

        # Assign DES Access Policy to key vault
        $desIdentity = (Get-AzDiskEncryptionSet -Name $desName -ResourceGroupName $rgName).Identity.PrincipalId;

        Set-AzKeyVaultAccessPolicy -VaultName $kvName -ResourceGroupName $rgname -ObjectId $desIdentity -PermissionsToKeys wrapKey,unwrapKey,get -BypassObjectIdValidation;

        $virtualMachine = New-AzVMConfig -VMName $VMName -VMSize $vmSize;
        $VirtualMachine = Set-AzVMOperatingSystem -VM $VirtualMachine -Windows -ComputerName $computerName -Credential $cred -ProvisionVMAgent -EnableAutoUpdate;
        $VirtualMachine = Set-AzVMSourceImage -VM $VirtualMachine -PublisherName 'MicrosoftWindowsServer' -Offer 'windowsserver' -Skus '2022-datacenter-smalldisk-g2' -Version "latest";

        $subnet = New-AzVirtualNetworkSubnetConfig -Name ($subnetPrefix + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ($vnetPrefix + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ($vnetPrefix + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ($pubIpPrefix + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel $domainNameLabel2;
        $pubip = Get-AzPublicIpAddress -Name ($pubIpPrefix + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ($nicPrefix + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ($nicPrefix + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;


        $VirtualMachine = Add-AzVMNetworkInterface -VM $VirtualMachine -Id $nicId;

        $VirtualMachine = Set-AzVMOSDisk -VM $VirtualMachine -StorageAccountType "StandardSSD_LRS" -CreateOption "FromImage" -SecurityEncryptionType $secureEncryptGuestState -SecureVMDiskEncryptionSet $diskencset.Id;
        $VirtualMachine = Set-AzVmSecurityProfile -VM $VirtualMachine -SecurityType $vmSecurityType;
        $VirtualMachine = Set-AzVmUefi -VM $VirtualMachine -EnableVtpm $true -EnableSecureBoot $true;

        New-AzVM -ResourceGroupName $rgname -Location $loc -Vm $VirtualMachine;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;

        Assert-AreEqual $secureEncryptGuestState $vm.StorageProfile.OsDisk.ManagedDisk.SecurityProfile.SecurityEncryptionType;

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test conf vm set-azvmsecurityprofile SecurityType feature:
New values are
ConfidentialVM
#>
function Test-ConfVMSetAzVMSecurityProfile
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $LocationName = "northeurope";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $LocationName -Force;

        $ResourceGroupName = $rgname;
        $vmSize = "Standard_DC2as_v5";
        $DNSNameLabel = "cvm1" +$ResourceGroupName;
        $NetworkName = "MyNet1";
        $NICName = "MyNIC1";
        $PublicIPAddressName = "MyPIP1";
        $SubnetName = "MySubnet1";
        $SubnetAddressPrefix = "10.0.0.0/24";
        $VnetAddressPrefix = "10.0.0.0/16";

        $user = "admin01";
        $password = Get-PasswordForVM |ConvertTo-SecureString -AsPlainText -Force;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $credential = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $ComputerName = "CVM";
        $VMName = "CVM";
        $securityType = "ConfidentialVM";
        $vmDiskSecurityEncryptionType = "VMGuestStateOnly";
        $VirtualMachine = New-AzVMConfig -VMName $VMName -VMSize $VMSize;

        $SingleSubnet = New-AzVirtualNetworkSubnetConfig -Name $SubnetName -AddressPrefix $SubnetAddressPrefix;
        $Vnet = New-AzVirtualNetwork -Name $NetworkName -ResourceGroupName $rgname -Location $LocationName -AddressPrefix $VnetAddressPrefix -Subnet $SingleSubnet;
        $PIP = New-AzPublicIpAddress -Name $PublicIPAddressName -DomainNameLabel $DNSNameLabel -ResourceGroupName $rgname -Location $LocationName -AllocationMethod Dynamic;
        $NIC = New-AzNetworkInterface -Name $NICName -ResourceGroupName $rgname -Location $LocationName -SubnetId $Vnet.Subnets[0].Id -PublicIpAddressId $PIP.Id;
        $VirtualMachine = Set-AzVMOperatingSystem -VM $VirtualMachine -Windows -ComputerName $ComputerName -Credential $Credential -ProvisionVMAgent -EnableAutoUpdate;
        $VirtualMachine = Add-AzVMNetworkInterface -VM $VirtualMachine -Id $NIC.Id;
        $VirtualMachine = Set-AzVMSourceImage -VM $VirtualMachine -PublisherName 'MicrosoftWindowsServer' -Offer 'windowsserver' -Skus '2022-datacenter-smalldisk-g2' -Version "latest";
        $VirtualMachine = Set-AzVMOSDisk -VM $VirtualMachine -StorageAccountType "StandardSSD_LRS" -CreateOption "FromImage";

        $VirtualMachine = Set-AzVmSecurityProfile -VM $VirtualMachine -SecurityType $securityType;
        $VirtualMachine = Set-AzVmUefi -VM $VirtualMachine -EnableVtpm $true -EnableSecureBoot $true;

        $VirtualMachine = Set-AzVMOSDisk -VM $VirtualMachine  -StorageAccountType "StandardSSD_LRS" -CreateOption "FromImage" -SecurityEncryptionType $vmDiskSEcurityEncryptionType;

        $vm = New-AzVM -ResourceGroupName $rgname -Location $LocationName -VM $VirtualMachine;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;
        Assert-AreEqual $securityType $vm.SecurityProfile.SecurityType;


    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test confidential vm Set-AzDiskSecurityProfile SecurityType feature with some manual setup.
New values for SecurityType are are
	ConfidentialVM_DiskEncryptedWithCustomerKey
#>
function Test-ConfVMSetAzDiskSecurityProfile
{
    # Setup
    $rgname = "adsanddes2";
    $loc = "northeurope";

    try
    {
        <#
        $rgname = "adsanddes2";
        $loc = "northeurope";
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        # Create New key vault
        $kvname = "val" + $rgname;
        $keyname = "key" + $rgname;
        $desName= "des" + $rgname;
        $KeySize = 3072;

        # Creating a VM using simple parameterset
        $securePassword = "*****" | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        New-AzKeyVault -Name $kvName -Location $loc -ResourceGroupName $rgName -Sku Premium -EnablePurgeProtection -EnabledForDiskEncryption;

        # Add Key vault Key
        # Currently requires downloading a particular policy file.
        #Add-AzKeyVaultKey -VaultName $kvName -Name $keyName -Size 3072 -KeyOps wrapKey,unwrapKey -KeyType RSA -Destination HSM;, this wasn't working for some reason, had to use cli.'

        #az keyvault key create --vault-name $kvname --name $KeyName --ops wrapKey unwrapkey --kty RSA-HSM --size $KeySize --exportable true --policy "C:\repos\ps\skr-policy.json";
        Add-AzKeyVaultKey -VaultName $kvname -Name $keyname -Size $KeySize -KeyOps wrapKey,unwrapKey -KeyType RSA -Destination HSM -Exportable -UseDefaultCVMPolicy;


        # Capture Keyvault and key details
        $keyvaultId = (Get-AzKeyVault -VaultName $kvName -ResourceGroupName $rgName).ResourceId;
        $keyUrl = (Get-AzKeyVaultKey -VaultName $kvName -KeyName $keyname).Key.Kid;
        #>

        $kvname = "val" + $rgname;
        $keyname = "key" + $rgname;
        $desName= "des" + $rgname;
        $KeySize = 3072;
        $keyVaultId = "/subscriptions/0b1f6471-1bf0-4dda-aec3-cb9272f09590/resourceGroups/adsanddes2/providers/Microsoft.KeyVault/vaults/valadsanddes2";
        $keyUrl = "https://valadsanddes2.vault.azure.net/keys/keyadsanddes2/186432bab3ba4f829f483670988a2996";

        # Create new DES Config and DES
        $diskEncryptionType = "ConfidentialVmEncryptedWithCustomerKey";
        $desConfig = New-AzDiskEncryptionSetConfig -Location $loc -SourceVaultId $keyvaultId -KeyUrl $keyUrl -IdentityType SystemAssigned -EncryptionType $diskEncryptionType;
        New-AzDiskEncryptionSet -ResourceGroupName $rgName -Name $desName -DiskEncryptionSet $desConfig;
        $diskencset = Get-AzDiskEncryptionSet -ResourceGroupName $rgname -Name $desName;

        # Assign DES Access Policy to key vault
        $desIdentity = (Get-AzDiskEncryptionSet -Name $desName -ResourceGroupName $rgName).Identity.PrincipalId;
        Set-AzKeyVaultAccessPolicy -VaultName $kvName -ResourceGroupName $rgname -ObjectId $desIdentity -PermissionsToKeys wrapKey,unwrapKey,get -BypassObjectIdValidation;

        $diskSecurityType = "ConfidentialVM_DiskEncryptedWithCustomerKey";
        $diskName = "diskname";
        $diskconfig = New-AzDiskConfig -AccountType Premium_LRS -OsType Windows -CreateOption FromImage -Location $loc;
        $diskconfig = Set-AzDiskImageReference -Disk $diskconfig -Id "/Subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/Providers/Microsoft.Compute/Locations/northeurope/Publishers/MicrosoftWindowsServer/ArtifactTypes/VMImage/Offers/windows-cvm/Skus/2019-datacenter-cvm/Versions/latest";
        $diskconfig = Set-AzDiskSecurityProfile -Disk $diskconfig -SecurityType $diskSecurityType -SecureVMDiskEncryptionSet $diskencset.id;
        New-AzDisk -ResourceGroupName $rgname -DiskName $diskName -Disk $diskconfig;
        $disk = Get-AzDisk -ResourceGroupName $rgname -DiskName $diskName;
        Assert-AreEqual $disk.SecurityProfile.SecurityType $diskSecurityType;

    }
    finally
    {
        # Cleanup
        # Clean-ResourceGroup $rgname;
    }
}


<#
.SYNOPSIS
Test confidential vm Set-AzDiskSecurityProfile SecurityType feature. No Disk Encryption Set.
New values are
    ConfidentialVM_DiskEncryptedWithPlatformKey
    ConfidentialVM_VMGuestStateOnlyEncryptedWithPlatformKey
#>
function Test-ConfVMSetAzDiskSecurityProfileNoDES
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "northeurope";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        # Create New key vault
        $kvname = "val" + $rgname;
        $keyname = "key" + $rgname;
        $desName= "des" + $rgname;

        # Creating a VM using simple parameterset
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $securityTypeDSP = "ConfidentialVM_DiskEncryptedWithPlatformKey";

        $diskName = "disk1";
        $diskconfig = New-AzDiskConfig  -AccountType Premium_LRS -OsType Linux -CreateOption "FromImage" -Location $loc;
        $diskconfig = Set-AzDiskImageReference -Disk $diskconfig -Id "/Subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/Providers/Microsoft.Compute/Locations/northeurope/Publishers/MicrosoftWindowsServer/ArtifactTypes/VMImage/Offers/windows-cvm/Skus/2019-datacenter-cvm/Versions/latest";
        $diskconfig = Set-AzDiskSecurityProfile -Disk $diskconfig -SecurityType $securityTypeDSP;
        New-AzDisk -ResourceGroupName $rgname -DiskName $diskName -Disk $diskconfig;
        $disk = Get-AzDisk -ResourceGroupName $rgname -DiskName $diskName;

        Assert-AreEqual $disk.SecurityProfile.SecurityType $securityTypeDSP;

        $securityTypeDSP2 = "ConfidentialVM_VMGuestStateOnlyEncryptedWithPlatformKey";
        $diskName = "disk2";
        $diskconfig = New-AzDiskConfig  -AccountType Premium_LRS -OsType Linux -CreateOption "FromImage" -Location $loc;
        $diskconfig = Set-AzDiskImageReference -Disk $diskconfig -Id "/Subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/Providers/Microsoft.Compute/Locations/northeurope/Publishers/MicrosoftWindowsServer/ArtifactTypes/VMImage/Offers/windows-cvm/Skus/2019-datacenter-cvm/Versions/latest";
        $diskconfig = Set-AzDiskSecurityProfile -Disk $diskconfig -SecurityType $securityTypeDSP2;
        New-AzDisk -ResourceGroupName $rgname -DiskName $diskName -Disk $diskconfig;
        $disk2 = Get-AzDisk -ResourceGroupName $rgname -DiskName $diskName;

        Assert-AreEqual $disk2.SecurityProfile.SecurityType $securityTypeDSP2;

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}


<#
.SYNOPSIS
Manual test conf vm Set-AzDiskEncryptionSetConfig EncryptionType feature:
New values are
ConfidentialVmEncryptedWithCustomerKey
#>
function Test-ConfVMSetAzDiskEncryptionSetConfig
{
    # Setup
    $rgname = "adsanddescon1";
    $loc = "northeurope";

    try
    {
        <# Manual steps that need to be run prior to running this test.
        $rgname = "adsanddescon1";
        $loc = "northeurope";
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        # Create New key vault
        $kvname = "kv" + $rgname;
        $keyname = "k" + $rgname;
        $desName= "des" + $rgname;

        # Creating a VM using simple parameterset
        $password = "*****";
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        New-AzKeyVault -Name $kvName -Location WestUS -ResourceGroupName $rgName -Sku Premium -EnablePurgeProtection -EnabledForDiskEncryption;

        # Add Key vault Key
        # Currently requires downloading a particular policy file.
        #Add-AzKeyVaultKey -VaultName $kvname -Name $keyname -Size 3072 -KeyOps wrapKey,unwrapKey -KeyType RSA -Destination HSM;
        $KeySize = 3072;
        Add-AzKeyVaultKey -VaultName $kvname -Name $keyname -Size $KeySize -KeyOps wrapKey,unwrapKey -KeyType RSA -Destination HSM -Exportable -UseDefaultCVMPolicy;


        # Capture Keyvault and key details
        $keyvaultId = (Get-AzKeyVault -VaultName $kvName -ResourceGroupName $rgName).ResourceId;
        $keyUrl = (Get-AzKeyVaultKey -VaultName $kvName -KeyName $keyName).Key.Kid;
        #>
        $kvname = "kv" + $rgname;
        $keyname = "k" + $rgname;
        $desName= "des" + $rgname;
        $keyvaultId = "/subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/resourceGroups/adsanddescon1/providers/Microsoft.KeyVault/vaults/kvadsanddescon1";
        $keyUrl = "https://kvadsanddescon1.vault.azure.net/keys/kadsanddescon1/a07a0b98ac3c4139b627190699e0804e";
        $encryptionType = "ConfidentialVmEncryptedWithCustomerKey";

        # Create new DES Config and DES
        $desConfig = New-AzDiskEncryptionSetConfig -Location $loc -SourceVaultId $keyvaultId -KeyUrl $keyUrl -IdentityType SystemAssigned -EncryptionType $encryptionType;
        New-AzDiskEncryptionSet -ResourceGroupName $rgName -Name $desName -DiskEncryptionSet $desConfig;
        $diskES = Get-AzDiskEncryptionSet -ResourceGroupName $rgname -Name $desName;
        Assert-AreEqual $diskES.EncryptionType $encryptionType;
    }
    finally
    {
        # Cleanup
        # Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test New-AzVM with Edgezone using Simple Parameter set
#>
function Test-VirtualMachineEdgeZoneSimpleParameterSet
{
    $rgname = Get-ComputeTestResourceName;
    $loc = "eastus2";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $vmname = "v" + $rgname;
        $edgezone = "microsoftmiami1";
        $ConfirmPreference = "Low";

        $user = Get-ComputeTestResourceName;
        $password = Get-PasswordForVM;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $domainNameLabel = "d" + $rgname;

        New-AzVM -ResourceGroupName $rgname -Location $loc -name $vmname -edgezone $edgezone -credential $cred -DomainNameLabel $domainNameLabel -Confirm:$false;

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;

        Assert-AreEqual $vm.ExtendedLocation.Name $EdgeZone;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $ResourceGroup;
    }
}

<#
.SYNOPSIS
Test Flags VTpmEnabled and SecureBootEnabled for TrustedLaunch SecurityType.
#>
function Test-VirtualMachineSecurityType
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "westus2";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $domainNameLabel = "d1" + $rgname;
        $vmsize = 'Standard_D4s_v3';
        $vmname = $rgname + 'Vm';
        $securityType_TL = "TrustedLaunch";
        $vnetname = "myVnet";
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $OSDiskName = $vmname + "-osdisk";
        $NICName = $vmname+ "-nic";
        $NSGName = $vmname + "-NSG";
        $OSDiskSizeinGB = 128;
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2016-datacenter-gensecond";
        $disable = $false;
        $enable = $true;

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;

        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;

        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $rgname -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $rgname -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname -Credential $cred;
        Set-AzVMSourceImage -VM $vmConfig -PublisherName $PublisherName -Offer $Offer -Skus $SKU -Version latest ;
        Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        #Case 1: -SecurityType = TrustedLaunch || ConfidentialVM
        # validate that for -SecurityType "TrustedLaunch" "-Vtpm" and -"SecureBoot" are "Enabled/true"
        $vmConfig = Set-AzVMSecurityProfile -VM $vmConfig -SecurityType $securityType_TL;
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityType_TL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $true;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $true;

        # validate GA extension
        # This logic was actually removed from VM and VMSS creation.
        # This may be added back in the future, so keeping this here for future reference.
        <#
        $extDefaultName = "GuestAttestation";
        $vmGADefaultIDentity = "SystemAssigned";
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmName;
        $vmExt = Get-AzVMExtension -ResourceGroupName $rgname -VMName $vmName -Name $extDefaultName;
        Assert-AreEqual $extDefaultName $vmExt.Name;
        Assert-True {$vmExt.EnableAutomaticUpgrade};
        #Assert-AreEqual $vmGADefaultIDentity $vm.Identity.Type;
        $output2 = $vm.Identity.Type| Out-String;
        Assert-True { $output2.Contains($vmGADefaultIDentity) };
        #>

        #Case 2: -SecurityType = "TrustedLaunch" || "ConfidentialVM" -EnableVtpm $false -EnableSecureBoot $true
        $vmname2 = "v2" + $rgname;
        $subnetname2 = $subnetname+ "2";
        $vnetname2 = $vnetname+ "2";
        $securityRuleName = "sec" + $rgname;
        $NSGName2 = $NSGName + "2";
        $NICName2 = $NICName + "2";
        $frontendSubnet2 = New-AzVirtualNetworkSubnetConfig -Name $subnetname2 -AddressPrefix $subnetAddress;

        $vnet2 = New-AzVirtualNetwork -Name $vnetname2 -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet2;

        $nsgRuleRDP2 = New-AzNetworkSecurityRuleConfig -Name $securityRuleName  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg2 = New-AzNetworkSecurityGroup -ResourceGroupName $rgname -Location $loc -Name $NSGName2  -SecurityRules $nsgRuleRDP2;
        $nic2 = New-AzNetworkInterface -Name $NICName2 -ResourceGroupName $rgname -Location $loc -SubnetId $vnet2.Subnets[0].Id -NetworkSecurityGroupId $nsg2.Id -EnableAcceleratedNetworking;


        $vmConfig = New-AzVMConfig -VMName $vmname2 -VMSize $vmsize;
        Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname2 -Credential $cred;
        Set-AzVMSourceImage -VM $vmConfig -PublisherName $PublisherName -Offer $Offer -Skus $SKU -Version latest ;
        Add-AzVMNetworkInterface -VM $vmConfig -Id $nic2.Id;
        $vmConfig = Set-AzVMSecurityProfile -VM $vmConfig -SecurityType $securityType_TL;

        $vmConfig = Set-AzVmUefi -VM $vmConfig -EnableVtpm $disable -EnableSecureBoot $enable;
        New-AzVM -ResourceGroupName $RGName -Location $loc -VM $vmConfig;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname2;

        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityType_TL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $false;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $true;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines SecurityType parameter without a config object.
Verifies that the GuestAttestation extension is installed.
#>
function Test-VirtualMachineSecurityTypeWithoutConfig
{
    # Setup
        $rgname = Get-ComputeTestResourceName;
        $loc = "eastus2euap";
    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $domainNameLabel1 = "d1" + $rgname;
        $domainNameLabel2 = "d2" + $rgname;
        $vmsize = 'Standard_D4s_v3';
        $vmname1 = $rgname + 'V';
        $vmname2 = $rgname + 'V2';
        $imageName = "Win2016DataCenterGenSecond";
        $disable = $false;
        $enable = $true;

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        #Case 1: -SecurityType = TrustedLaunch || ConfidentialVM
        # validate that for -SecurityType "TrustedLaunch" "-Vtpm" and -"SecureBoot" are "Enabled/true"
        New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname1 -Credential $cred -Size $vmsize -Image $imageName -DomainNameLabel $domainNameLabel1 -SecurityType "TrustedLaunch";
        $vm1 = Get-AzVM -ResourceGroupName $rgname -Name $vmname1;

        Assert-AreEqual $vm1.SecurityProfile.SecurityType "TrustedLaunch";
        Assert-AreEqual $vm1.SecurityProfile.UefiSettings.VTpmEnabled $true;
        Assert-AreEqual $vm1.SecurityProfile.UefiSettings.SecureBootEnabled $true;

        #Case 2: -SecurityType = "TrustedLaunch" || "ConfidentialVM" -EnableVtpm $false -EnableSecureBoot $true
        $vmname2 = "v2" + $rgname;
        $res= New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname2 -Credential $cred -Size $vmsize -Image $imageName -DomainNameLabel $domainNameLabel2 -SecurityType "TrustedLaunch" -EnableVtpm $disable;
        $vm2 = Get-AzVM -ResourceGroupName $rgname -Name $vmname2;

        Assert-AreEqual $vm2.SecurityProfile.SecurityType "TrustedLaunch";
        Assert-AreEqual $vm2.SecurityProfile.UefiSettings.VTpmEnabled $false;
        Assert-AreEqual $vm2.SecurityProfile.UefiSettings.SecureBootEnabled $true;

        # Update AzVm test
        Update-AzVm -ResourceGroupName $rgname -VM $res -EnableVtpm:$true;
        $updated_vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname2;

        Assert-AreEqual $updated_vm.SecurityProfile.UefiSettings.VTpmEnabled $true;

        # Update SecurityType to Standard. Errors - Changing property 'securityProfile.securityType' is not allowed.
        Stop-AzVM -ResourceGroupName $rgname -Name $vmname2 -Force
        Update-AzVm -ResourceGroupName $rgname -VM $res -SecurityType "Standard"
        Start-AzVM -ResourceGroupName $rgname -Name $vmname2
        $updated_vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname2;

        Assert-Null $updated_vm.SecurityProfile.SecurityType;
        Assert-Null $updated_vm.SecurityProfile.UefiSettings;
        Assert-Null $updated_vm.SecurityProfile.SecurityType;

        # validate GA extension
        # We removed this logic as per request fro the feature team.
        # Keeping this code here as this may be added back in the future.
        <#
        $extDefaultName = "GuestAttestation";
        $vmGADefaultIDentity = "SystemAssignedUserAssigned";
        $vmname = $vmname1;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmName;
        $vmExt = Get-AzVMExtension -ResourceGroupName $rgname -VMName $vmName -Name $extDefaultName;
        Assert-AreEqual $extDefaultName $vmExt.Name;
        Assert-True {$vmExt.EnableAutomaticUpgrade};
        Assert-AreEqual $vmGADefaultIDentity $vm.Identity.Type;
        #>
    }
    finally
    {
         # Cleanup
         Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines SecurityType parameter with the Standard value.
This should prevent the TrustedLaunch value from being defaulted in.
No SecurityProfile value should be made at this time.
#>
function Test-VirtualMachineSecurityTypeStandard
{
    # Setup
        $rgname = Get-ComputeTestResourceName;
        $loc = "Westus2"
    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $domainNameLabel1 = "d1" + $rgname;
        $vmsize = 'Standard_D4s_v3';
        $vmname1 = $rgname + 'V';
        $imageName = "Win2016DataCenterGenSecond";
        $disable = $false;
        $enable = $true;
        $securityTypeStnd = "Standard";

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $user = Get-ComputeTestResourceName;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Create Vmss
        New-AzVM -ResourceGroupName $rgname -Location $loc -Name $vmname1 -Credential $cred -Size $vmsize -Image $imageName -DomainNameLabel $domainNameLabel1 -SecurityType $securityTypeStnd;
        # Verify security value
        $vm1 = Get-AzVM -ResourceGroupName $rgname -Name $vmname1;

        # VM Gets created with SecurityType: Standard but response has securityProfile null  
        Assert-Null $vm1.SecurityProfile;
        #Assert-AreEqual $vm1.SecurityProfile.SecurityType "Standard";

        # validate GA extension is not installed by default.
        $extDefaultName = "GuestAttestation";
        $vmGADefaultIDentity = "SystemAssignedUserAssigned";
        $vmname = $vmname1;
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmName;
        Assert-ThrowsContains { Get-AzVMExtension -ResourceGroupName $rgname -VMName $vmName -Name $extDefaultName; } "was not found. For more details please go to"
    }
    finally
    {
         # Cleanup
         Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines SecurityType parameter with the Standard value with New-AzVMConfig.
No SecurityProfile should be made at this time.
#>
function Test-VirtualMachineSecurityTypeStandardWithConfig
{
    # Setup
        $rgname = Get-ComputeTestResourceName;
        $loc = Get-ComputeVMLocation;
    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        $domainNameLabel = "d1" + $rgname;
        $vmsize = 'Standard_D4s_v3';
        $vmname = $rgname + 'Vm';
        $securityTypeStnd = "Standard";
        $vnetname = "vn" + $rgname;
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $OSDiskName = $vmname + "-osdisk";
        $NICName = $vmname+ "-nic";
        $NSGName = $vmname + "-NSG";
        $OSDiskSizeinGB = 128;
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2016-datacenter-gensecond";
        $disable = $false;
        $enable = $true;

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $user = Get-ComputeTestResourceName;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;

        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;

        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $rgname -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $rgname -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname -Credential $cred;
        Set-AzVMSourceImage -VM $vmConfig -PublisherName $PublisherName -Offer $Offer -Skus $SKU -Version latest ;
        Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        # Create Vmss
        $vmConfig = Set-AzVMSecurityProfile -VM $vmConfig -SecurityType $securityTypeStnd;
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig;
        # Verify security value
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        # used for defaulting in value Standard now.
        Assert-Null $vm.SecurityProfile;
    }
    finally
    {
         # Cleanup
         Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines default to SecurityType = TrustedLaunch.
Other necessary defaults also occur for TL support.
Feature request 1240
#>
function Test-VMDefaultsToTrustedLaunch
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "westus2"

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # SimpleParameterSet, no config, scenario.
        # create credential
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $securityType_TL = "TrustedLaunch";
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2022-datacenter-azure-edition";
        $version = "latest";
        $disable = $false;
        $enable = $true;

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;

        # Validate
        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityType_TL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $enable;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $enable;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Publisher $PublisherName;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Offer $Offer;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Sku $SKU;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Version $version;


        # DefaultParameterSet with VMConfig scenario
        $domainNameLabel = "d2" + $rgname;
        $vmsize = 'Standard_D4s_v3';
        $vmname = 'v2' + $rgname;
        $vnetname = "vn" + $rgname;
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb2" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $OSDiskName = $vmname + "d2";
        $NICName = $vmname+ "n2";
        $NSGName = $vmname + "nsg";
        $OSDiskSizeinGB = 128;


        # Creating a VM using Default parameterset
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;

        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;

        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $rgname -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $rgname -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        $vmConfig = Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname -Credential $cred;
        $vmConfig = Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        # Validate VMConfig scenario
        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityType_TL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $enable;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $enable;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Publisher $PublisherName;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Offer $Offer;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Sku $SKU;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Version $version;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines default to SecurityType = TrustedLaunch.
From ManagedDisk that has TL enabled.
Trying to create a VM with a managedDisk of TL support.
Feature request 1243
Seems like this test works, and has the same behavior as creating a vm from a managed disk without TL.
#>
function Test-VMDefaultsToTrustedLaunchWithManagedDisk
{
    # TODO: complete this test. currently vm creation times out.
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # VM Profile & Hardware
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;

        $vnetname = "vn" + $rgname;
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $diskName = $vmname + "-osdisk";
        $NICName = $vmname+ "-nic";
        $NSGName = $vmname + "-NSG";
        $OSDiskSizeinGB = 128;
        $VMSize = "Standard_D4s_v4";
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2022-datacenter-azure-edition-smalldisk";
        $version = "latest";
        $securityTypeTL = "TrustedLaunch";
        $secureboot = $true;
        $vtpm = $true;
        $vmGADefaultIDentity = "SystemAssigned";

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $user = Get-ComputeTestResourceName;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Network Setup
        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;
        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;
        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $RGName -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $RGName -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # Create managed disk to use later
        $image = Get-AzVMImage -Skus $SKU -Offer $Offer -PublisherName $PublisherName -Location $loc -Version latest;
        $diskconfig = New-AzDiskConfig -DiskSizeGB 30 -AccountType Premium_LRS -OsType Windows -CreateOption FromImage -Location $loc -HyperVGeneration "V2";
        $diskconfig = Set-AzDiskImageReference -Disk $diskconfig -Id $image.Id;
        $disk = New-AzDisk -ResourceGroupName $rgname -DiskName $diskname -Disk $diskconfig;


        # VM
        $vmConfig = New-AzVMConfig -VMName $vmName -VMSize $VMSize;
        $vmConfig = Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;
        $vmConfig = Set-AzVMOSDisk -Windows -ManagedDiskId $disk.Id -CreateOption Attach -VM $vmConfig;

        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig;# -Verbose -Debug;

        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        # Validate VMConfig scenario
        # this.VM.StorageProfile.OsDisk.ManagedDisk
        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityTypeTL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $enable;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $enable;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines default to SecurityType = TrustedLaunch.
Other necessary defaults also occur for TL support.
For when securitytype is null but ImageReference is provided that is Gen2.
Only works with VMConfig DefaultParameterSet.
TEST WORKS
Feature request 1241
#>
function Test-VMDefaultsToTrustedLaunchWithGen2Image
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # VM Profile & Hardware
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;

        $vnetname = "vn" + $rgname;
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $OSDiskName = $vmname + "-osdisk";
        $NICName = $vmname+ "-nic";
        $NSGName = $vmname + "-NSG";
        $OSDiskSizeinGB = 128;
        $VMSize = "Standard_DS2_v2";
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2022-datacenter-azure-edition";
        $version = "latest";
        $securityTypeTL = "TrustedLaunch";
        $secureboot = $true;
        $vtpm = $true;

        # Creating a VM using Simple parameterset
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;

        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;

        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $RGName -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $RGName -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM
        $vmConfig = New-AzVMConfig -VMName $vmName -VMSize $VMSize;
        Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmName -Credential $cred;
        Set-AzVMSourceImage -VM $vmConfig -PublisherName $PublisherName -Offer $Offer -Skus $SKU -Version $version ;
        Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig;# -Verbose;# -Debug;

        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;

        # Validate VMConfig scenario
        # this.VM.StorageProfile.OsDisk.ManagedDisk
        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityTypeTL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $secureboot;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $vtpm;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines default to SecurityType = TrustedLaunch.
Other necessary defaults also occur for TL support.
EncryptionAtHost (a feature requiring a feature flag) must be null.
#>
function Test-VMDefaultsToTrustedLaunchWithNullEncryptionAtHost
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "westus2"

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # SimpleParameterSet, no config, scenario.
        # create credential
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $securityType_TL = "TrustedLaunch";
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2022-datacenter-azure-edition";
        $version = "latest";
        $disable = $false;
        $enable = $true;

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -DomainNameLabel $domainNameLabel;

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;

        # Validate
        Assert-AreEqual $vm.SecurityProfile.SecurityType $securityType_TL;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.SecureBootEnabled $enable;
        Assert-AreEqual $vm.SecurityProfile.UefiSettings.VTpmEnabled $enable;
        Assert-AreEqual $vm.StorageProfile.ImageReference.Sku $SKU;
        Assert-Null $vm.SecurityProfile.EncryptionAtHost;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Tests that a VM that is created from a Gallery Image source
does not error out due to TL defaulting code that looks for the image  version
assuming it has a different format.
#>
function Test-VMTLWithGallerySourceImage
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        $location = $loc;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # create credential
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $securityType_TL = "TrustedLaunch";
        $PublisherName = "MicrosoftWindowsServer";
        $Offer = "WindowsServer";
        $SKU = "2022-datacenter-azure-edition";
        $version = "latest";
        $disable = $false;
        $enable = $true;
        $galleryName = "g" + $rgname;
        $vnetname = "vn" + $rgname;
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $pubipname = "p" + $rgname;
        $OSDiskName = $vmname + "-osdisk";
        $NICName = $vmname+ "-nic";
        $NSGName = $vmname + "-NSG";
        $nsgrulename = "nsr" + $rgname;
        $OSDiskSizeinGB = 128;
        $VMSize = "Standard_DS2_v2";
        $vmname2 = "2" + $vmname;

        # Gallery
        $resourceGroup = $rgname
        $galleryName = 'gl' + $rgname
        $definitionName = 'def' + $rgname
        $skuDetails = @{
            Publisher = 'test'
            Offer = 'test'
            Sku = 'test'
        }
        $osType = 'Windows'
        $osState = 'Specialized'
        [bool]$trustedLaunch = $false
        $storageAccountSku = 'Standard_LRS'
        $hyperVGeneration = 'v1'

        # create new VM
        $paramNewAzVm = @{
            ResourceGroupName = $resourceGroup
            Name = $vmName
            Credential = $cred
            Location = $location
            ErrorAction = 'Stop'
        }
        if ($trustedLaunch -eq $false) {
            $paramNewAzVm.Add('SecurityType', 'Standard')
        }
        $vm = New-AzVM @paramNewAzVm

        # Setup Image Gallery
        New-AzGallery -ResourceGroupName $resourceGroup -Name $galleryName -location $location -ErrorAction 'Stop' | Out-Null

        # Setup Image Definition
        $paramNewAzImageDef = @{
            ResourceGroupName = $resourceGroup
            GalleryName       = $galleryName
            Name              = $definitionName
            Publisher         = $skuDetails.Publisher
            Offer             = $skuDetails.Offer
            Sku               = $skuDetails.Sku
            Location          = $location
            OSState           = $osState
            OsType            = $osType
            HyperVGeneration  = $hyperVGeneration
            ErrorAction       = 'Stop'
        }

        New-AzGalleryImageDefinition @paramNewAzImageDef;

        # Setup Image Version
        $imageVersionName = "1.0.0";
        $paramNewAzImageVer = @{
            ResourceGroupName   = $resourceGroup
            GalleryName         = $galleryName
            GalleryImageDefinitionName  = $definitionName
            Name                = $imageVersionName
            Location            = $location
            SourceImageId       = $vm.Id
            ErrorAction         = 'Stop'
            StorageAccountType  = $storageAccountSku
            AsJob               = $true
        }
        New-AzGalleryImageVersion @paramNewAzImageVer | Out-Null;

        $imageDefinition = Get-AzGalleryImageDefinition -ResourceGroupName $rgname -GalleryName $galleryName -Name $definitionName;

        # Check image version status
        # Looping to wait for the provisioningState to go to Succeeded never ends despite
        # the status changing in portal. Image Definition is never seen by this PS script
        # despite it being there, so making this a manual test.
        Start-TestSleep -Seconds 1000;

        # Vm
        $vmSize = "Standard_D2s_v5";
        # Network pieces
        $subnetConfig = New-AzVirtualNetworkSubnetConfig `
            -Name $subnetname `
            -AddressPrefix $subnetAddress;
        $vnet = New-AzVirtualNetwork `
            -ResourceGroupName $rgName -Location $location -Name $vnetname -AddressPrefix $vnetAddress `
            -Subnet $subnetConfig;
        $pip = New-AzPublicIpAddress `
            -ResourceGroupName $rgName `
            -Location $location `
            -Name $pubipname `
            -AllocationMethod Static `
            -IdleTimeoutInMinutes 4;
        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig `
            -Name $nsgrulename  `
            -Protocol Tcp `
            -Direction Inbound `
            -Priority 1000 `
            -SourceAddressPrefix * `
            -SourcePortRange * `
            -DestinationAddressPrefix * `
            -DestinationPortRange 3389 `
            -Access Deny;
        $nsg = New-AzNetworkSecurityGroup `
            -ResourceGroupName $rgName `
            -Location $location `
            -Name $NSGName `
            -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface `
            -Name $NICName `
            -ResourceGroupName $rgName `
            -Location $location `
            -SubnetId $vnet.Subnets[0].Id `
            -PublicIpAddressId $pip.Id `
            -NetworkSecurityGroupId $nsg.Id;
        $vm = New-AzVMConfig -vmName $vmname2  -vmSize $vmSize | `
        Set-AzVMSourceImage -Id $imageDefinition.Id | `
        Add-AzVMNetworkInterface -Id $nic.Id;

        New-AzVM `
            -ResourceGroupName $rgName `
            -Location $location `
            -VM $vm;

        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname2;

        # Validate
        Assert-Null $vm.SecurityProfile;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Testing Capacity Reservation Sharing profile parameter
Setting Sharing profile with multiple subs
Then unsharing using empty string as value
#>
function Test-CapacityReservationGroupResourceIdsOnly
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = 'WestEurope';

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Tag @{ Owner = 'ComputeTest' } -Force;

        # create a CRG
        $CRGName = 'CRG' + $rgname
        New-AzCapacityReservationGroup -ResourceGroupName $rgname -Name $CRGName -Location $loc


        # try Get-CRG with ResourceIdsOnly All
        $CRG = Get-AzCapacityReservationGroup -ResourceIdsOnly All
        Assert-AreEqual "/subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/resourceGroups/$rgname/providers/Microsoft.Compute/capacityReservationGroups/$CRGName" $CRG.Id

        # try Get-CRG with ResourceIdsOnly CreatedInSubscription
        $CRG = Get-AzCapacityReservationGroup -ResourceIdsOnly CreatedInSubscription
        Assert-AreEqual "/subscriptions/e37510d7-33b6-4676-886f-ee75bcc01871/resourceGroups/$rgname/providers/Microsoft.Compute/capacityReservationGroups/$CRGName" $CRG.Id

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Open Capacity Reservation Group parameter mapping and record the service validation
response while the preview feature is unavailable in the test subscription.
#>
function Test-OpenCapacityReservationGroup
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = 'eastus2euap';

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # Record the service validation response for the requested preview configuration.
        $openCRGName = 'openCRG' + $rgname;
        Assert-ThrowsContains {
            New-AzCapacityReservationGroup -ResourceGroupName $rgname -Name $openCRGName -Location $loc -Zone "1" -ReservationType "Open";
        } "OpenCapacityReservation";
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test the -DisableCapacityReservationAssignment parameter on New-AzVMConfig, New-AzVM and Update-AzVM.
Verifies local parameter mapping and validation, and records the service validation response while
the preview feature is unavailable in the test subscription.
#>
function Test-VMDisableCapacityReservationAssignment
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = 'eastus2euap';

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        $vmsize = "Standard_DS1_v2";
        $stnd = "Standard";
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Step 1: the switch sets the property on the virtual machine configuration object
        $vmConfig = New-AzVMConfig -VMName ('cfg' + $rgname) -VMSize $vmsize -DisableCapacityReservationAssignment;
        Assert-NotNull $vmConfig.CapacityReservation;
        Assert-AreEqual $true $vmConfig.CapacityReservation.DisableCapacityReservationAssignment;
        Assert-Null $vmConfig.CapacityReservation.CapacityReservationGroup;

        # Opting out and explicitly associating a capacity reservation group are opposing intents.
        $crgId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/$rgname/providers/Microsoft.Compute/capacityReservationGroups/crg";
        Assert-ThrowsContains {
            New-AzVMConfig -VMName ('cfg2' + $rgname) -VMSize $vmsize -CapacityReservationGroupId $crgId -DisableCapacityReservationAssignment;
        } "cannot be used together";

        # Record the service validation response when creating an opted-out virtual machine.
        $vmname1 = '1' + $rgname;
        $domainNameLabel1 = "d1" + $rgname;
        Assert-ThrowsContains {
            New-AzVM -ResourceGroupName $rgname -Name $vmname1 -Credential $cred -DomainNameLabel $domainNameLabel1 -Size $vmsize -Location $loc -SecurityType $stnd -DisableCapacityReservationAssignment;
        } "OpenCapacityReservation";

        # Create a regular VM, then record the same service validation response for Update-AzVM.
        $vmname2 = '2' + $rgname;
        $domainNameLabel2 = "d2" + $rgname;
        $vm2 = New-AzVM -ResourceGroupName $rgname -Name $vmname2 -Credential $cred -DomainNameLabel $domainNameLabel2 -Size $vmsize -Location $loc -SecurityType $stnd;

        $vm2 = Get-AzVM -ResourceGroupName $rgname -Name $vmname2;
        Assert-Null $vm2.CapacityReservation;

        Assert-ThrowsContains {
            Update-AzVM -ResourceGroupName $rgname -VM $vm2 -DisableCapacityReservationAssignment;
        } "OpenCapacityReservation";

        Assert-ThrowsContains {
            Update-AzVM -ResourceGroupName $rgname -VM $vm2 -CapacityReservationGroupId $crgId -DisableCapacityReservationAssignment;
        } "cannot be used together";

        Remove-AzVm -ResourceGroupName $rgname -Name $vmname2 -Force;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Virtual Machines with explicit Standard securityType.
Ensures the SecurityProfile is null, and with no other img info,
defaults to Win2022AE image.
#>
function Test-VMDefaultsToTrustedLaunchImgWhenStnd
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # SimpleParameterSet, no config, scenario.
        # create credential 
        $password = Get-PasswordForVM;
        $user = Get-ComputeTestResourceName;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;  
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation 
        $vmname = 'vm' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $securityTypeST = "Standard";
        $SKU = "2022-datacenter-azure-edition";
        $disable = $false;
        $enable = $true;

        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -SecurityType $securityTypeST -DomainNameLabel $domainNameLabel; 

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname;

        # Validate
        Assert-AreEqual $vm.StorageProfile.ImageReference.Sku $SKU;
        Assert-Null $vm.SecurityProfile;
    }
    finally 
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Add-AzVMDataDisk and Remove-AzVMDataDisk
#>
function Test-AddRemoveVMDataDisk
{
    # To have a test recording 
    Get-AzVm 

    $name = Get-ComputeTestResourceName;
    $vmname = 'vm' + $name;
    $vmConfig = New-AzVmConfig -VMName $vmname -VMSize 'testVMSize'

    $vmConfig = Add-AzVMDataDisk -VM $vmConfig -Name 'datadisk0' -VhdUri "testVhdUri" -SourceResourceId "testSourceResourceId" -CreateOption Copy -Lun 1
    $vmConfig = Add-AzVMDataDisk -VM $vmConfig -Name 'datadisk1' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -CreateOption Empty;
    $vmConfig = Add-AzVMDataDisk -VM $vmConfig -Name 'datadisk2' -Caching 'ReadOnly' -DiskSizeInGB 12 -Lun 3 -CreateOption Empty;

    $vmConfigOriginal = $vmConfig

    # Validate Add-AzVMDataDisk
    Assert-AreEqual $vmConfig.StorageProfile.DataDisks[0].SourceResource.id "testSourceResourceId"

    # test Remove-AzVMDataDisk
    $vmConfig = Remove-AzVMDataDisk -VM $vmConfig -DataDiskNames @('datadisk1') -ForceDetach

    # Validate
    $dataDisks = $vmConfig.StorageProfile.DataDisks
    Assert-NotNullOrEmpty $dataDisks
    Assert-AreEqual $dataDisks.Count 3
    Assert-AreEqual $dataDisks[1].ToBeDetached $true
    Assert-AreEqual $dataDisks[1].DetachOption "ForceDetach"
    Assert-AreNotEqual $dataDisks[2].ToBeDetached $true
    Assert-AreNotEqual $dataDisks[2].DetachOption "ForceDetach"



    # test Remove-azVMDataDisk without -DataDiskNames but with -ForceDetach
    $vmConfig = $vmConfigOriginal
    $vmConfig = Remove-AzVMDataDisk -VM $vmConfig -ForceDetach

    # Validate
    $dataDisks = $vmConfig.StorageProfile.DataDisks
    Assert-AreEqual $dataDisks.Count 3
    Assert-AreEqual $dataDisks[0].ToBeDetached $true
    Assert-AreEqual $dataDisks[0].DetachOption "ForceDetach"
    Assert-AreEqual $dataDisks[1].ToBeDetached $true
    Assert-AreEqual $dataDisks[1].DetachOption "ForceDetach"
    Assert-AreEqual $dataDisks[2].ToBeDetached $true
    Assert-AreEqual $dataDisks[2].DetachOption "ForceDetach"


    # test Remove-AzVMDataDisk without -DataDiskNames and -ForceDetach
    $vmConfig = $vmConfigOriginal
    $vmConfig = Remove-AzVMDataDisk -VM $vmConfig 

    # Validate 
    $dataDisks = $vmConfig.StorageProfile.DataDisks
    Assert-Null $dataDisks

}

<#
.SYNOPSIS
Test Set-AzVMOperatingSystem does not have a null ref exception.
The ComputerName is an expected required parameter. 
#>
function Test-VMSetAzOSCredentialNullRef
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "westus2";#Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # SimpleParameterSet, no config, scenario.
        # create credential
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # DefaultParameterSet with VMConfig scenario
        $domainNameLabel = "d2" + $rgname;
        $vmsize = 'Standard_D4s_v3';
        $vmname = 'v' + $rgname;
        $vnetname = "vn" + $rgname;
        $vnetAddress = "10.0.0.0/16";
        $subnetname = "slb" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $OSDiskName = $vmname + "d";
        $NICName = $vmname+ "n";
        $NSGName = $vmname + "nsg";

        # Creating a VM using Default parameterset
        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;

        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;

        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP  -Protocol Tcp  -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $rgname -Location $loc -Name $NSGName  -SecurityRules $nsgRuleRDP;
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $rgname -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        $vmConfig = Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname;
        $vmConfig = Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        # Verify a VM needs the ComputerName. 
        Assert-ThrowsContains {New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig; } "Required parameter"
        
        # Verify the VM is created successfully. 
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize;
        $vmConfig = Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname -Credential $cred;
        $vmConfig = Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmconfig;

        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Assert-NotNull $vm;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

function Test-VMwithSSHKeyEd25519
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = Get-ComputeVMLocation;

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;


        # create credential
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # Add one VM from creation
        $vmname = '1' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $sshKeyName = "s" + $rgname
        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -Image CentOS85Gen2 -DomainNameLabel $domainNameLabel -SshKeyname $sshKeyName -generateSshkey -SshKeyType 'Ed25519'

        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname
        $sshKey = Get-AzSshKey -ResourceGroupName $rgname -Name $sshKeyName

        #assert compare
        Assert-AreEqual $vm.OSProfile.LinuxConfiguration.Ssh.PublicKeys[0].KeyData $sshKey.publickey

    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test Test-AddEncryptionIdentityInAzureVmConfig add encryptionIdentity for Azure disk encryption using managed Identity.
#>
function Test-AddEncryptionIdentityInAzureVmConfig{
    $rgName = Get-ComputeTestResourceName;
    try {
        # create virtual machine
        $loc = "eastus2euap";
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # VM Profile & Hardware
        $vmsize = 'Standard_D2S_V3';
        $vmname = 'vm' + $rgname;
        $imagePublisher = "RedHat";
        $imageOffer = "RHEL";
        $imageSku = "92-gen2";
        $encIdentity = "/subscriptions/759532d8-9991-4d04-878f-49f0f4804906/resourceGroups/linuxRhel-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/testingazmsi";
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -EncryptionIdentity $encIdentity -IdentityType UserAssigned -IdentityId $encIdentity;
        
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;
        Write-Verbose "Completed one instances";
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        $osDiskName = 'linuxOsDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/linuxos.vhd";
        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -Caching $osDiskCaching -CreateOption FromImage -Linux;
        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force; <#[SuppressMessage("Microsoft.Security", "CS001:SecretInline", Justification="Credentials are used only for the duration of test. Resources are deleted at the end of the test.")]#>
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = Set-AzVMOperatingSystem -VM $p -Linux -ComputerName $computerName -Credential $cred -DisablePasswordAuthentication;
        Write-Verbose "Adding SSH public key for VM"
        $sshPublicKey = "ssh-rsa AAAAB3NzaC1yc2EAAAADAQABAAABAQC9tGj7bjzqid3QP5YpH2+YGK8Or2KRZLdNuRGiFqgefGEF4uZrsKXeRXAXS7ia5CdCSIu020PDR69nPZq3dEQGp8GNMKXvfIBIpI++BISbT1jPuMVwEnI4JESGI4ay1glh1JtbRzQsktNjUGUYDxoOAYbtj3GU5lvw2CJ5WmobtcQbXLHWYqdDmTZQ7ry7l6GCjJSzye4IkwlQoGUql/T2iU2bLQyOCsFzcDEzFv6hVR8iFcV+eOJNHIkjCQz3Bw+tOTZbHMz1G95tSswdkrdwfMvR8fkWmby39lnFC+I7xcySQI6FMzaQZ7bA0tFGpp1JoThy5J5hBak5yOTqGBYL dummy@cc-1b92760a-6bb78476c6-h5cwh";
        $sshPath = "/home/" + $user + "/.ssh/authorized_keys"
        Add-AzVMSshPublicKey -VM $p -KeyData $sshPublicKey -Path $sshPath
        Write-Verbose "Added SSH public key successfully."
        $p = Set-AzVMSourceImage -VM $p -PublisherName $imagePublisher -Offer $imageOffer -Skus $imageSku -Version "latest"
        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;
        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imageOffer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imagePublisher;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imageSku;
        $p = Set-AzVMBootDiagnostic -VM $p -Disable

        # Virtual Machine
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p;
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $vmname;
        Write-Verbose "The value of the variable is: $vm"
        Assert-AreEqual $vmname $vm.Name;
        Assert-AreEqual "UserAssigned" $vm.Identity.Type
        Assert-NotNull $vm.Identity.UserAssignedIdentities
        Assert-AreEqual 1 $vm.Identity.UserAssignedIdentities.Count
        Assert-True { $vm.Identity.UserAssignedIdentities.ContainsKey($encIdentity) }
        Assert-NotNull  $vm.Identity.UserAssignedIdentities[$encIdentity].PrincipalId
        Assert-NotNull  $vm.Identity.UserAssignedIdentities[$encIdentity].ClientId
        Write-Verbose $vm.SecurityProfile;
        Assert-NotNull $vm.SecurityProfile.EncryptionIdentity
        Assert-AreEqual $encIdentity $vm.SecurityProfile.EncryptionIdentity.UserAssignedIdentityResourceId

    }
    finally {
        clean-ResourceGroup $rgName;
    }
}

<#
.SYNOPSIS
Test Test-EncryptionIdentityNotPartOfAssignedIdentitiesInAzureVm Throw Exceptions if the EncryptionIdentity
is not a part of assignedIdentities in a VM.
#>
function Test-EncryptionIdentityNotPartOfAssignedIdentitiesInAzureVm{
    $rgName = Get-ComputeTestResourceName;
    try {
        # create virtual machine
        $loc = "eastus2euap";
        New-AzResourceGroup -Name $rgname -Location $loc -Force;
        # VM Profile & Hardware
        $vmsize = 'Standard_D2S_V3';
        $vmname = 'vm' + $rgname;
        $imagePublisher = "RedHat";
        $imageOffer = "RHEL";
        $imageSku = "92-gen2";
        $assignedIdentity = "/subscriptions/759532d8-9991-4d04-878f-49f0f4804906/resourceGroups/linuxRhel-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/testingazmsi";
        $encIdentity = "/subscriptions/759532d8-9991-4d04-878f-49f0f4804906/resourceGroups/linuxRhel-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/testcliIdentity"
        $p = New-AzVMConfig -VMName $vmname -VMSize $vmsize -EncryptionIdentity $encIdentity -IdentityType UserAssigned -IdentityId $assignedIdentity;
        
        Assert-AreEqual $p.HardwareProfile.VmSize $vmsize;
        $subnet = New-AzVirtualNetworkSubnetConfig -Name ('subnet' + $rgname) -AddressPrefix "10.0.0.0/24";
        $vnet = New-AzVirtualNetwork -Force -Name ('vnet' + $rgname) -ResourceGroupName $rgname -Location $loc -AddressPrefix "10.0.0.0/16" -Subnet $subnet;
        $vnet = Get-AzVirtualNetwork -Name ('vnet' + $rgname) -ResourceGroupName $rgname;
        $subnetId = $vnet.Subnets[0].Id;
        $pubip = New-AzPublicIpAddress -Force -Name ('pubip' + $rgname) -ResourceGroupName $rgname -Location $loc -AllocationMethod Static -DomainNameLabel ('pubip' + $rgname);
        $pubip = Get-AzPublicIpAddress -Name ('pubip' + $rgname) -ResourceGroupName $rgname;
        $pubipId = $pubip.Id;
        $nic = New-AzNetworkInterface -Force -Name ('nic' + $rgname) -ResourceGroupName $rgname -Location $loc -SubnetId $subnetId -PublicIpAddressId $pubip.Id;
        $nic = Get-AzNetworkInterface -Name ('nic' + $rgname) -ResourceGroupName $rgname;
        $nicId = $nic.Id;
        Write-Verbose "Completed one instances";
        $p = Add-AzVMNetworkInterface -VM $p -Id $nicId;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces.Count 1;
        Assert-AreEqual $p.NetworkProfile.NetworkInterfaces[0].Id $nicId;

        $osDiskName = 'linuxOsDisk';
        $osDiskCaching = 'ReadWrite';
        $osDiskVhdUri = "https://$stoname.blob.core.windows.net/test/linuxos.vhd";
        $p = Set-AzVMOSDisk -VM $p -Name $osDiskName -Caching $osDiskCaching -CreateOption FromImage -Linux;
        Assert-AreEqual $p.StorageProfile.OSDisk.Caching $osDiskCaching;
        Assert-AreEqual $p.StorageProfile.OSDisk.Name $osDiskName;
        # OS & Image
        $user = "Foo12";
        $password = $PLACEHOLDER;
        $securePassword = ConvertTo-SecureString $password -AsPlainText -Force; <#[SuppressMessage("Microsoft.Security", "CS001:SecretInline", Justification="Credentials are used only for the duration of test. Resources are deleted at the end of the test.")]#>
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);
        $computerName = 'test';
        $vhdContainer = "https://$stoname.blob.core.windows.net/test";

        $p = Set-AzVMOperatingSystem -VM $p -Linux -ComputerName $computerName -Credential $cred -DisablePasswordAuthentication;
        Write-Verbose "Adding SSH public key for VM"
        $sshPublicKey = "ssh-rsa AAAAB3NzaC1yc2EAAAADAQABAAABAQC9tGj7bjzqid3QP5YpH2+YGK8Or2KRZLdNuRGiFqgefGEF4uZrsKXeRXAXS7ia5CdCSIu020PDR69nPZq3dEQGp8GNMKXvfIBIpI++BISbT1jPuMVwEnI4JESGI4ay1glh1JtbRzQsktNjUGUYDxoOAYbtj3GU5lvw2CJ5WmobtcQbXLHWYqdDmTZQ7ry7l6GCjJSzye4IkwlQoGUql/T2iU2bLQyOCsFzcDEzFv6hVR8iFcV+eOJNHIkjCQz3Bw+tOTZbHMz1G95tSswdkrdwfMvR8fkWmby39lnFC+I7xcySQI6FMzaQZ7bA0tFGpp1JoThy5J5hBak5yOTqGBYL dummy@cc-1b92760a-6bb78476c6-h5cwh";
        $sshPath = "/home/" + $user + "/.ssh/authorized_keys"
        Add-AzVMSshPublicKey -VM $p -KeyData $sshPublicKey -Path $sshPath
        Write-Verbose "Added SSH public key successfully."
        $p = Set-AzVMSourceImage -VM $p -PublisherName $imagePublisher -Offer $imageOffer -Skus $imageSku -Version "latest"
        Assert-AreEqual $p.OSProfile.AdminUsername $user;
        Assert-AreEqual $p.OSProfile.ComputerName $computerName;
        Assert-AreEqual $p.OSProfile.AdminPassword $password;
        Assert-AreEqual $p.StorageProfile.ImageReference.Offer $imageOffer;
        Assert-AreEqual $p.StorageProfile.ImageReference.Publisher $imagePublisher;
        Assert-AreEqual $p.StorageProfile.ImageReference.Sku $imageSku;
        $p = Set-AzVMBootDiagnostic -VM $p -Disable

        # Virtual Machine
        Assert-ThrowsContains {New-AzVM -ResourceGroupName $rgname -Location $loc -VM $p} `
        "Encryption Identity should be an ARM Resource ID of one of the user assigned identities associated to the resource";

    }
    finally {
        clean-ResourceGroup $rgName;
    }
}

<#
.SYNOPSIS
Test-VirtualMachinePlacement creates a VM with zone placement feature. 
#>
function Test-VirtualMachinePlacement
{
    # Setup
    $rgname = Get-ComputeTestResourceName;
    $loc = "eastus2euap";

    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Force;


        # create credential
        $securePassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
        $user = Get-ComputeTestResourceName;
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # create VM with placement feature
        $vmname = '1' + $rgname;
        $domainNameLabel = "d1" + $rgname;
        $vm = New-AzVM -ResourceGroupName $rgname -Name $vmname -Credential $cred -Image CentOS85Gen2 -DomainNameLabel $domainNameLabel -ZonePlacementPolicy "Any" -IncludeZone "1","2" -AlignRegionalDisksToVMZone

        # validate 
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname
        Assert-AreEqual $vm.placement.zonePlacementPolicy "Any"
        Assert-AreEqual $vm.placement.includeZones.count 2 
        Assert-AreEqual $vm.StorageProfile.AlignRegionalDisksToVMZone $true

        # update VM to turn off align 
        Update-AzVM -ResourceGroupName $rgname -VM $vm -AlignRegionalDisksToVMZone $false

        #Validate
        $vm = Get-AzVm -ResourceGroupName $rgname -Name $vmname
        Assert-AreEqual $vm.StorageProfile.AlignRegionalDisksToVMZone $false
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname;
    }
}

<#
.SYNOPSIS
Test-VirtualMachineAddProxyAgentExtension creates a VM with Enabled ProxyAgent and added ProxyAgentExtension
#>
function Test-VirtualMachineAddProxyAgentExtension
{
    # Setup
    $resourceGroupName = Get-ComputeTestResourceName;
    $adminUsername = Get-ComputeTestResourceName;
    $adminPassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
    $cred = New-Object System.Management.Automation.PSCredential ($adminUsername, $adminPassword);
    $vmName = 'VM1';
    $imageName = "Canonical:0001-com-ubuntu-server-jammy:22_04-lts:latest";
    $domainNameLabel = "d1" + $resourceGroupName;


    try
    {
        New-AzVM -ResourceGroupName $resourceGroupName -Name $VMName -Credential $cred -image $imageName -DomainNameLabel $domainNameLabel -Location 'eastus2' -EnableProxyAgent -AddProxyAgentExtension

        # Update vm to add proxy agent extension 
        $VM = Get-AzVM -ResourceGroupName $resourceGroupName -VMName $vmName
        $VM = Set-AzVMProxyAgentSetting -VM $VM -EnableProxyAgent $true -AddProxyAgentExtension $false
        Update-AzVM -ResourceGroupName $resourceGroupName -VM $VM

        # Validate 
        Assert-AreEqual $VM.SecurityProfile.ProxyAgentSettings.Enabled $true
        Assert-AreEqual $VM.SecurityProfile.ProxyAgentSettings.AddProxyAgentExtension $false
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $resourceGroupName;
    }
}

<#
.SYNOPSIS
Test-VirtualMachineProxyAgentUseLocalFileRules validates WireServer and IMDS local file rules settings on a VM.
#>
function Test-VirtualMachineProxyAgentUseLocalFileRules
{
    $resourceGroupName = Get-ComputeTestResourceName
    $adminUsername = Get-ComputeTestResourceName
    $adminPassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
    $credential = New-Object System.Management.Automation.PSCredential ($adminUsername, $adminPassword)
    $vmName = Get-ComputeTestResourceName
    $location = "eastus2"
    $virtualNetworkName = $vmName + "vnet"
    $subnetName = $vmName + "subnet"
    $networkInterfaceName = $vmName + "nic"

    try
    {
        # Validate the parameter matrix on an in-memory VM configuration.
        $vm = New-AzVMConfig -VMName $vmName -VMSize "Standard_D2s_v3"
        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true
        Assert-Null $vm.SecurityProfile.ProxyAgentSettings.WireServer
        Assert-Null $vm.SecurityProfile.ProxyAgentSettings.Imds

        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true -WireServerUseLocalFileRules $true
        Assert-NotNull $vm.SecurityProfile.ProxyAgentSettings.WireServer
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.WireServer.UseLocalFileRules $true
        Assert-Null $vm.SecurityProfile.ProxyAgentSettings.Imds

        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true -ImdsUseLocalFileRules $false
        Assert-NotNull $vm.SecurityProfile.ProxyAgentSettings.Imds
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Imds.UseLocalFileRules $false

        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true -WireServerUseLocalFileRules $null -ImdsUseLocalFileRules $null
        Assert-NotNull $vm.SecurityProfile.ProxyAgentSettings.WireServer
        Assert-Null $vm.SecurityProfile.ProxyAgentSettings.WireServer.UseLocalFileRules
        Assert-NotNull $vm.SecurityProfile.ProxyAgentSettings.Imds
        Assert-Null $vm.SecurityProfile.ProxyAgentSettings.Imds.UseLocalFileRules

        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true -WireServerMode "Audit" -WireServerUseLocalFileRules $false -ImdsMode "Enforce" -ImdsUseLocalFileRules $true
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Enabled $true
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.WireServer.Mode "Audit"
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.WireServer.UseLocalFileRules $false
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Imds.Mode "Enforce"
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Imds.UseLocalFileRules $true

        # Persist both settings and verify create and update behavior through the Compute resource provider.
        New-AzResourceGroup -Name $resourceGroupName -Location $location -Force
        $subnet = New-AzVirtualNetworkSubnetConfig -Name $subnetName -AddressPrefix "10.0.0.0/24"
        $virtualNetwork = New-AzVirtualNetwork -Name $virtualNetworkName -ResourceGroupName $resourceGroupName -Location $location -AddressPrefix "10.0.0.0/16" -Subnet $subnet
        $networkInterface = New-AzNetworkInterface -Name $networkInterfaceName -ResourceGroupName $resourceGroupName -Location $location -SubnetId $virtualNetwork.Subnets[0].Id

        $vm = New-AzVMConfig -VMName $vmName -VMSize "Standard_D2s_v3"
        $vm = Set-AzVMOperatingSystem -VM $vm -Linux -ComputerName $vmName -Credential $credential
        $vm = Set-AzVMSourceImage -VM $vm -PublisherName "Canonical" -Offer "0001-com-ubuntu-server-jammy" -Skus "22_04-lts" -Version "22.04.202510230"
        $vm = Set-AzVMBootDiagnostic -VM $vm -Disable
        $vm = Add-AzVMNetworkInterface -VM $vm -Id $networkInterface.Id
        $vm = Set-AzVMSecurityProfile -VM $vm -SecurityType "Standard"
        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true -AddProxyAgentExtension $true -WireServerMode "Audit" -WireServerUseLocalFileRules $true -ImdsMode "Enforce" -ImdsUseLocalFileRules $false
        New-AzVM -ResourceGroupName $resourceGroupName -Location $location -VM $vm

        $vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Enabled $true
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.AddProxyAgentExtension $true
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.WireServer.UseLocalFileRules $true
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Imds.UseLocalFileRules $false

        $vm = Set-AzVMProxyAgentSetting -VM $vm -EnableProxyAgent $true -WireServerMode "Audit" -WireServerUseLocalFileRules $false -ImdsMode "Enforce" -ImdsUseLocalFileRules $true
        Update-AzVM -ResourceGroupName $resourceGroupName -VM $vm

        $vm = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
    Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Enabled $true
    Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.AddProxyAgentExtension $true
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.WireServer.Mode "Audit"
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.WireServer.UseLocalFileRules $false
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Imds.Mode "Enforce"
        Assert-AreEqual $vm.SecurityProfile.ProxyAgentSettings.Imds.UseLocalFileRules $true
    }
    finally
    {
        Clean-ResourceGroup $resourceGroupName
    }
}

<#
.SYNOPSIS
Test-VirtualMachineGalleryApplicationFlags tests GalleryApplication Creation and Addition of TreatFailureAsDeploymentFailure and EnableAutomaticUpgrade flags
#>
function Test-VirtualMachineGalleryApplicationFlags
{
    if ((Get-ComputeTestMode) -eq 'Playback') {
        Write-Verbose "Skipping Test-VirtualMachineGalleryApplicationFlags in Playback (uses storage & gallery live operations)";
        Assert-True { $true }
        return
    }

    # Setup
    $resourceGroupName = Get-ComputeTestResourceName;
    $adminUsername = Get-ComputeTestResourceName;
    $adminPassword = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force;
    $cred = New-Object System.Management.Automation.PSCredential ($adminUsername, $adminPassword);
    $vmName = 'VM1';
    $imageName = "Canonical:0001-com-ubuntu-server-jammy:22_04-lts:latest";
    $domainNameLabel = "d1" + $resourceGroupName;
    $loc = 'eastus2';

    try {
        # Create VM
        New-AzVM -ResourceGroupName $resourceGroupName -Name $vmName -Credential $cred -Image $imageName -DomainNameLabel $domainNameLabel -Location $loc -EnableProxyAgent -AddProxyAgentExtension | Out-Null
        $VM = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName

        # Names
        $galleryName        = "gal" + $resourceGroupName
        $galleryAppName1    = "app"  + $resourceGroupName
        $galleryAppName2    = "app2" + $resourceGroupName
        $galleryAppVersion1 = "1.0.0"
        $galleryAppVersion2 = "1.0.0"   # version string can be same; application name must differ

        # Storage account + package blob (page blob with valid minimal ZIP)
        $storageName   = ("pkg" + ($resourceGroupName.ToLower()))[0..([Math]::Min(23,("pkg" + ($resourceGroupName.ToLower())).Length-1))] -join ''
        $containerName = "packages"
        $blobName      = "apppkg.zip"

        New-AzStorageAccount -ResourceGroupName $resourceGroupName -Name $storageName -Location $loc -Type Standard_LRS | Out-Null
        $acctKeys = Get-AzStorageAccountKey -ResourceGroupName $resourceGroupName -Name $storageName
        $ctx = New-AzStorageContext -StorageAccountName $storageName -StorageAccountKey $acctKeys[0].Value
        New-AzStorageContainer -Name $containerName -Context $ctx -Permission Blob | Out-Null

        $localPackage = Join-Path $TestOutputRoot $blobName
        if (Test-Path $localPackage) { Remove-Item $localPackage -Force }

        # Create a minimal valid ZIP (empty directory) then pad to 512-byte multiple for page blob
        $tmpDir = Join-Path $TestOutputRoot "pkgtmp"
        if (Test-Path $tmpDir) { Remove-Item $tmpDir -Recurse -Force }
        New-Item -ItemType Directory -Path $tmpDir | Out-Null
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [System.IO.Compression.ZipFile]::CreateFromDirectory($tmpDir, $localPackage)
        Remove-Item $tmpDir -Force
        $bytes = [IO.File]::ReadAllBytes($localPackage)
        $pad = 512 - ($bytes.Length % 512)
        if ($pad -ne 512) {
            $bytes += (0..($pad-1) | ForEach-Object { 0 })
            [IO.File]::WriteAllBytes($localPackage, $bytes)
        }

        Set-AzStorageBlobContent -File $localPackage -Container $containerName -Blob $blobName -Context $ctx -BlobType Page | Out-Null
        $packageUri = (Get-AzStorageBlob -Container $containerName -Blob $blobName -Context $ctx).ICloudBlob.Uri.AbsoluteUri

        # Gallery + application definitions
        New-AzGallery -ResourceGroupName $resourceGroupName -Name $galleryName -Location $loc | Out-Null
        New-AzGalleryApplication -ResourceGroupName $resourceGroupName -GalleryName $galleryName -Name $galleryAppName1 -Location $loc -SupportedOSType Linux -Description "Test gallery app flags - app1" | Out-Null
        New-AzGalleryApplication -ResourceGroupName $resourceGroupName -GalleryName $galleryName -Name $galleryAppName2 -Location $loc -SupportedOSType Linux -Description "Test gallery app flags - app2" | Out-Null

        $installCmd = "echo install"
        $removeCmd  = "echo remove"

        function Wait-GalleryAppVersionSucceeded {
            param(
                [string] $RG,
                [string] $Gal,
                [string] $App,
                [string] $Ver,
                [int] $TimeoutSeconds = 300
            )
            $start = Get-Date
            do {
                try {
                    $v = Get-AzGalleryApplicationVersion -ResourceGroupName $RG -GalleryName $Gal -GalleryApplicationName $App -Name $Ver -ErrorAction Stop
                    if ($v.ProvisioningState -eq 'Succeeded') { return $v }
                }
                catch {
                    # transient – ignore during creation
                }
                Start-Sleep -Seconds 5
            } while ((Get-Date) - $start -lt [TimeSpan]::FromSeconds($TimeoutSeconds))
            throw "Gallery Application Version $App/$Ver did not reach Succeeded within timeout."
        }

        # Version for app1
        New-AzGalleryApplicationVersion -ResourceGroupName $resourceGroupName -GalleryName $galleryName -GalleryApplicationName $galleryAppName1 -Name $galleryAppVersion1 -Location $loc -PackageFileLink $packageUri -Install $installCmd -Remove $removeCmd -TargetRegion @(@{ Name = $loc; ReplicaCount = 1 }) | Out-Null
        $galVerApp1 = Wait-GalleryAppVersionSucceeded -RG $resourceGroupName -Gal $galleryName -App $galleryAppName1 -Ver $galleryAppVersion1
        $pkgId1 = $galVerApp1.Id

        # Version for app2
        New-AzGalleryApplicationVersion -ResourceGroupName $resourceGroupName -GalleryName $galleryName -GalleryApplicationName $galleryAppName2 -Name $galleryAppVersion2 -Location $loc -PackageFileLink $packageUri -Install $installCmd -Remove $removeCmd -TargetRegion @(@{ Name = $loc; ReplicaCount = 1 }) | Out-Null
        $galVerApp2 = Wait-GalleryAppVersionSucceeded -RG $resourceGroupName -Gal $galleryName -App $galleryAppName2 -Ver $galleryAppVersion2
        $pkgId2 = $galVerApp2.Id

        # Case 0: Add first gallery application with both flags false
        $vmGalleryApplication0 = New-AzVmGalleryApplication -PackageReferenceId $pkgId1 -EnableAutomaticUpgrade:$false -TreatFailureAsDeploymentFailure:$false
        $VM = Add-AzVmGalleryApplication -VM $VM -GalleryApplication $vmGalleryApplication0
        $VM | Update-AzVM
        $vmAfter0 = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
        $gal0 = $vmAfter0.ApplicationProfile.GalleryApplications[0]
        Assert-AreEqual $pkgId1 $gal0.PackageReferenceId
        Assert-AreEqual $false $gal0.EnableAutomaticUpgrade
        Assert-AreEqual $false $gal0.TreatFailureAsDeploymentFailure

        # Case 1: Update existing application flags to true
        $VM = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
        $VM.ApplicationProfile.GalleryApplications[0].EnableAutomaticUpgrade = $true
        $VM.ApplicationProfile.GalleryApplications[0].TreatFailureAsDeploymentFailure = $true
        Update-AzVM -ResourceGroupName $resourceGroupName -VM $VM
        $vmAfter1 = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
        $gal1 = $vmAfter1.ApplicationProfile.GalleryApplications[0]
        Assert-AreEqual $pkgId1 $gal1.PackageReferenceId
        Assert-AreEqual $true $gal1.EnableAutomaticUpgrade
        Assert-AreEqual $true $gal1.TreatFailureAsDeploymentFailure

        # Case 2: Add second (distinct) application with preset true flags
        $vmGalleryApplication2 = New-AzVmGalleryApplication -PackageReferenceId $pkgId2 -EnableAutomaticUpgrade:$true -TreatFailureAsDeploymentFailure:$true
        $VM = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
        $VM = Add-AzVmGalleryApplication -VM $VM -GalleryApplication $vmGalleryApplication2
        $VM | Update-AzVM
        $vmAfter2 = Get-AzVM -ResourceGroupName $resourceGroupName -Name $vmName
        $gal2 = $vmAfter2.ApplicationProfile.GalleryApplications | Where-Object { $_.PackageReferenceId -eq $pkgId2 }
        Assert-AreEqual $pkgId2 $gal2.PackageReferenceId
        Assert-AreEqual $true $gal2.EnableAutomaticUpgrade
        Assert-AreEqual $true $gal2.TreatFailureAsDeploymentFailure
    }
    finally {
        Clean-ResourceGroup $resourceGroupName
    }
}
<#
.SYNOPSIS
Test Virtual Machine Data Disk with IOPS and MBPS parameters
#>
function Test-VMDataDiskIOPSMBPS
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = Get-ComputeVMLocation;
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_D4s_v3';
        $vmname = 'vm' + $rgname;
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize;

        # Test adding data disk with DiskIOPSReadWrite and DiskMBpsReadWrite parameters
        $diskName = 'testdisk1';
        $diskLun = 0;
        $diskSize = 10;
        $diskIOPS = 100;
        $diskMBPS = 1;
        
        # Add data disk with IOPS and MBPS for managed disk (implicit creation scenario)
        $vmConfig = Add-AzVMDataDisk -VM $vmConfig -Name $diskName -Lun $diskLun -CreateOption 'Empty' -DiskSizeInGB $diskSize -StorageAccountType 'UltraSSD_LRS' -Caching 'None' -DiskIOPSReadWrite $diskIOPS -DiskMBpsReadWrite $diskMBPS;

        # Verify the disk was added with correct properties
        Assert-AreEqual $vmConfig.StorageProfile.DataDisks.Count 1;
        Assert-AreEqual $vmConfig.StorageProfile.DataDisks[0].DiskIOPSReadWrite $diskIOPS;
        Assert-AreEqual $vmConfig.StorageProfile.DataDisks[0].DiskMBpsReadWrite $diskMBPS;

        # Test adding another data disk without IOPS/MBPS parameters
        $diskName2 = 'testdisk2';
        $diskLun2 = 1;
        $diskSize2 = 20;
        
        $vmConfig = Add-AzVMDataDisk -VM $vmConfig -Name $diskName2 -Lun $diskLun2 -CreateOption 'Empty' `
            -DiskSizeInGB $diskSize2 -StorageAccountType 'Premium_LRS' -Caching 'ReadOnly';

        # Verify the second disk was added without IOPS/MBPS
        Assert-AreEqual $vmConfig.StorageProfile.DataDisks.Count 2;
        Assert-Null $vmConfig.StorageProfile.DataDisks[1].DiskIOPSReadWrite;
        Assert-Null $vmConfig.StorageProfile.DataDisks[1].DiskMBpsReadWrite;
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}

<#
.SYNOPSIS
Test Set-AzVMOSDisk and Add-AzVMDataDisk with StorageFaultDomainAlignment parameter
#>
function Test-VMStorageFaultDomainAlignment
{
    # Setup
    $rgname = Get-ComputeTestResourceName

    try
    {
        # Common
        $loc = "eastus2euap";
        New-AzResourceGroup -Name $rgname -Location $loc -Force;

        # VM Profile & Hardware
        $vmsize = 'Standard_D4s_v3';
        $vmname = 'vm' + $rgname;
        $stnd = "Standard";

        # Create VMSS Flex (required for StorageFaultDomainAlignment - CRP rejects it on standalone VMs)
        $vmssName = "vmss" + $rgname;

        # NRP (needed for both VMSS and VM)
        $vnetname = "vnet" + $rgname;
        $subnetname = "subnet" + $rgname;
        $NICName = "nic" + $rgname;
        $NSGName = "nsg" + $rgname;
        $subnetAddress = "10.0.2.0/24";
        $vnetAddress = "10.0.0.0/16";

        $frontendSubnet = New-AzVirtualNetworkSubnetConfig -Name $subnetname -AddressPrefix $subnetAddress;
        $vnet = New-AzVirtualNetwork -Name $vnetname -ResourceGroupName $rgname -Location $loc -AddressPrefix $vnetAddress -Subnet $frontendSubnet;
        $nsgRuleRDP = New-AzNetworkSecurityRuleConfig -Name RDP -Protocol Tcp -Direction Inbound -Priority 1001 -SourceAddressPrefix * -SourcePortRange * -DestinationAddressPrefix * -DestinationPortRange 3389 -Access Allow;
        $nsg = New-AzNetworkSecurityGroup -ResourceGroupName $rgname -Location $loc -Name $NSGName -SecurityRules $nsgRuleRDP;

        # Credentials
        $password = Get-PasswordForVM;
        $securePassword = $password | ConvertTo-SecureString -AsPlainText -Force;
        $user = "admin01";
        $cred = New-Object System.Management.Automation.PSCredential ($user, $securePassword);

        # VMSS Flex config with full VM profile (storage + OS + network required for Flex)
        $subnetId = $vnet.Subnets[0].Id;
        $ipConfig = New-AzVmssIpConfig -Name 'ipconfig1' -SubnetId $subnetId;
        $vmssConfig = New-AzVmssConfig -Location $loc -SkuCapacity 0 -SkuName $vmsize -OrchestrationMode 'Flexible' -SecurityType $stnd -Zone "1","2","3" -PlatformFaultDomainCount 2 -ZonalPlatformFaultDomainAlignMode "BestEffortAligned";
        Set-AzVmssStorageProfile $vmssConfig -OsDiskCreateOption "FromImage" -ManagedDisk "Premium_LRS" -ImageReferencePublisher "MicrosoftWindowsServer" -ImageReferenceOffer "WindowsServer" -ImageReferenceSku "2022-Datacenter" -ImageReferenceVersion "latest";
        Set-AzVmssOsProfile $vmssConfig -AdminUsername $cred.UserName -AdminPassword $cred.Password -ComputerNamePrefix "vm";
        Add-AzVmssNetworkInterfaceConfiguration -VirtualMachineScaleSet $vmssConfig -Name 'nicconfig1' -Primary $true -IPConfiguration $ipConfig -NetworkApiVersion "2020-11-01";

        $VMSS = New-AzVmss -ResourceGroupName $rgname -Name $vmssName -VirtualMachineScaleSet $vmssConfig;

        # Create a separate NIC for the individual VM
        $nic = New-AzNetworkInterface -Name $NICName -ResourceGroupName $rgname -Location $loc -SubnetId $vnet.Subnets[0].Id -NetworkSecurityGroupId $nsg.Id -EnableAcceleratedNetworking;

        # VM Config within VMSS Flex
        $OSDiskName = $vmname + "-osdisk";
        $vmConfig = New-AzVMConfig -VMName $vmname -VMSize $vmsize -VmssId $VMSS.Id -SecurityType $stnd;
        Set-AzVMOperatingSystem -VM $vmConfig -Windows -ComputerName $vmname -Credential $cred;
        Set-AzVMSourceImage -VM $vmConfig -PublisherName "MicrosoftWindowsServer" -Offer "WindowsServer" -Skus "2022-Datacenter" -Version latest;
        Add-AzVMNetworkInterface -VM $vmConfig -Id $nic.Id;

        # Set OS disk with StorageFaultDomainAlignment
        Set-AzVMOSDisk -VM $vmConfig -Name $OSDiskName -StorageAccountType "Premium_LRS" -Caching ReadWrite -CreateOption FromImage -StorageFaultDomainAlignment 'BestEffortAligned';
        Assert-AreEqual $vmConfig.StorageProfile.OsDisk.StorageFaultDomainAlignment 'BestEffortAligned';

        # Add data disk with BestEffortAligned StorageFaultDomainAlignment
        Add-AzVMDataDisk -VM $vmConfig -Name 'datadisk0' -Lun 0 -CreateOption 'Empty' -DiskSizeInGB 128 -StorageAccountType 'Premium_LRS' -Caching 'ReadOnly' -StorageFaultDomainAlignment 'BestEffortAligned';
        Assert-AreEqual $vmConfig.StorageProfile.DataDisks[0].StorageFaultDomainAlignment 'BestEffortAligned';

        # Add data disk with BestEffortAligned StorageFaultDomainAlignment
        Add-AzVMDataDisk -VM $vmConfig -Name 'datadisk1' -Lun 1 -CreateOption 'Empty' -DiskSizeInGB 64 -StorageAccountType 'Premium_LRS' -Caching 'None' -StorageFaultDomainAlignment 'BestEffortAligned';
        Assert-AreEqual $vmConfig.StorageProfile.DataDisks[1].StorageFaultDomainAlignment 'BestEffortAligned';

        # Add data disk without StorageFaultDomainAlignment
        Add-AzVMDataDisk -VM $vmConfig -Name 'datadisk2' -Lun 2 -CreateOption 'Empty' -DiskSizeInGB 32 -StorageAccountType 'Premium_LRS' -Caching 'None';
        Assert-Null $vmConfig.StorageProfile.DataDisks[2].StorageFaultDomainAlignment;

        # Create the VM within the VMSS Flex
        New-AzVM -ResourceGroupName $rgname -Location $loc -VM $vmConfig;

        # Get the VM instance view and verify StorageAlignmentStatus on disk instance views
        $vmStatus = Get-AzVM -ResourceGroupName $rgname -Name $vmname -Status;

        $validAlignmentStatuses = @('Aligned', 'Unaligned');

        # OS disk alignment status from instance view
        Assert-NotNull $vmStatus.Disks;
        $osDisk = $vmStatus.Disks | Where-Object { $_.Name -eq $OSDiskName };
        Assert-NotNull $osDisk;
        Assert-NotNull $osDisk.StorageAlignmentStatus;
        Assert-True { $validAlignmentStatuses -contains $osDisk.StorageAlignmentStatus };

        # Data disk alignment statuses from instance view
        $dataDisk0 = $vmStatus.Disks | Where-Object { $_.Name -eq 'datadisk0' };
        Assert-NotNull $dataDisk0;
        Assert-NotNull $dataDisk0.StorageAlignmentStatus;
        Assert-True { $validAlignmentStatuses -contains $dataDisk0.StorageAlignmentStatus };

        $dataDisk1 = $vmStatus.Disks | Where-Object { $_.Name -eq 'datadisk1' };
        Assert-NotNull $dataDisk1;
        Assert-NotNull $dataDisk1.StorageAlignmentStatus;
        Assert-True { $validAlignmentStatuses -contains $dataDisk1.StorageAlignmentStatus };

        $dataDisk2 = $vmStatus.Disks | Where-Object { $_.Name -eq 'datadisk2' };
        Assert-NotNull $dataDisk2;
        Assert-NotNull $dataDisk2.StorageAlignmentStatus;
        Assert-True { $validAlignmentStatuses -contains $dataDisk2.StorageAlignmentStatus };
    }
    finally
    {
        # Cleanup
        Clean-ResourceGroup $rgname
    }
}


<#
.SYNOPSIS
Creates the network prerequisites shared by FlexProfile config-based scenarios.
#>
function New-FlexProfileTestNetwork
{
    param([string] $ResourceGroupName, [string] $Location)

    $subnet = New-AzVirtualNetworkSubnetConfig -Name 'default' -AddressPrefix '10.0.0.0/24' -DefaultOutboundAccess $false
    $vnet = New-AzVirtualNetwork -Name 'flex-vnet' -ResourceGroupName $ResourceGroupName `
        -Location $Location -AddressPrefix '10.0.0.0/16' -Subnet $subnet
    New-AzNetworkInterface -Name 'flex-nic' -ResourceGroupName $ResourceGroupName `
        -Location $Location -SubnetId $vnet.Subnets[0].Id
}

<#
.SYNOPSIS
Builds a complete Windows VM config using a real NIC and explicit image reference.
#>
function New-FlexProfileTestConfig
{
    param([hashtable] $Parameters, [string] $NicId, [System.Management.Automation.PSCredential] $Credential)

    $vm = New-AzVMConfig @Parameters -SecurityType Standard
    $vm = Set-AzVMOperatingSystem -VM $vm -Windows -ComputerName 'flexvm' -Credential $Credential
    $vm = Set-AzVMSourceImage -VM $vm -PublisherName 'MicrosoftWindowsServer' `
        -Offer 'WindowsServer' -Skus '2022-datacenter-azure-edition' -Version 'latest'
    $vm = Add-AzVMNetworkInterface -VM $vm -Id $NicId
    Set-AzVMOSDisk -VM $vm -CreateOption FromImage -StorageAccountType Standard_LRS
}

<#
.SYNOPSIS
Checks preferred size and actual deployed size without assuming they are identical.
#>
function Assert-FlexProfileRoundTrip
{
    param([object] $VM, [string] $PreferredSize)

    Assert-AreEqual $PreferredSize $VM.FlexProfile.PreferredVMSize
    # Capacity can select a compatible alternative: never assert actual == preferred.
    Assert-NotNull $VM.HardwareProfile.VmSize
}

<#
.SYNOPSIS
Tests FlexProfile (PreferredVMSize) end to end in a single resource group to avoid repeated setup:
New-AzVMConfig binding and validation, New-AzVM/Get-AzVM/Update-AzVM lifecycle (create, roundtrip,
tag preservation, preferred resize, invalid updates, opt-out and fixed-to-Flow conversion).
.DESCRIPTION
Requires FlexProfile support and Dsv5 quota in the selected Compute test region.
Shared feature registration must not be changed; SubscriptionNotRegisteredForFeature
propagation is covered by mocked SDK request tests instead.
#>
function Test-FlexProfile
{
    $rgname = Get-ComputeTestResourceName
    $loc = 'eastasia'
    $size = 'Standard_D2s_v5'
    $nextSize = 'Standard_D4s_v5'
    $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
    $cred = New-Object System.Management.Automation.PSCredential ('admin01', $password)
    try
    {
        # Step 1: Preserve positional fixed-size configuration.
        $fixed = New-AzVMConfig 'fixed-vm' $size
        Assert-AreEqual $size $fixed.HardwareProfile.VmSize
        Assert-Null $fixed.FlexProfile

        # Step 2: Bind preferred size by name and pipeline in both identity parameter sets.
        $preferred = New-AzVMConfig -VMName 'preferred-vm' -PreferredVMSize $size
        Assert-AreEqual $size $preferred.FlexProfile.PreferredVMSize
        Assert-Null $preferred.HardwareProfile.VmSize

        $pipeline = [PSCustomObject]@{ VMName = 'pipeline-vm'; PreferredVMSize = $size } | New-AzVMConfig
        Assert-AreEqual 'pipeline-vm' $pipeline.Name
        Assert-AreEqual $size $pipeline.FlexProfile.PreferredVMSize
        Assert-Null $pipeline.HardwareProfile.VmSize

        $aliasPipeline = [PSCustomObject]@{ Name = 'pipeline-alias'; PreferredVMSize = $size } | New-AzVMConfig
        Assert-AreEqual 'pipeline-alias' $aliasPipeline.Name
        Assert-AreEqual $size $aliasPipeline.FlexProfile.PreferredVMSize

        $fixedPipeline = [PSCustomObject]@{ VMName = 'pipeline-fixed'; VMSize = $size } | New-AzVMConfig
        Assert-AreEqual $size $fixedPipeline.HardwareProfile.VmSize
        Assert-Null $fixedPipeline.FlexProfile

        $identity = New-AzVMConfig -VMName 'identity-vm' -PreferredVMSize $size -IdentityType SystemAssigned
        Assert-AreEqual $size $identity.FlexProfile.PreferredVMSize
        Assert-AreEqual 'SystemAssigned' $identity.Identity.Type
        $identityPipeline = [PSCustomObject]@{ VMName = 'identity-pipeline'; PreferredVMSize = $size } |
            New-AzVMConfig -IdentityType SystemAssigned
        Assert-AreEqual $size $identityPipeline.FlexProfile.PreferredVMSize
        Assert-AreEqual 'SystemAssigned' $identityPipeline.Identity.Type

        # Step 3: Preserve CPU customizations without setting a fixed size.
        foreach ($mode in @('Deterministic', 'Opportunistic'))
        {
            $cpu = New-AzVMConfig -VMName 'cpu-vm' -PreferredVMSize $size `
                -vCPUCountAvailable 2 -vCPUCountPerCore 1 -ProcessorMode $mode
            Assert-AreEqual $size $cpu.FlexProfile.PreferredVMSize
            Assert-Null $cpu.HardwareProfile.VmSize
            Assert-AreEqual 2 $cpu.HardwareProfile.VmSizeProperties.VCPUsAvailable
            Assert-AreEqual 1 $cpu.HardwareProfile.VmSizeProperties.VCPUsPerCore
            Assert-AreEqual $mode $cpu.HardwareProfile.ProcessorMode
        }

        # Step 4: Reject conflicting or missing sizes before allocating resources.
        Assert-ThrowsContains { New-AzVMConfig -VMName 'both' -VMSize $size -PreferredVMSize $size } 'PreferredVMSize'
        Assert-ThrowsContains { New-AzVMConfig -VMName 'both-empty' -VMSize $size -PreferredVMSize '' } 'PreferredVMSize'
        Assert-ThrowsContains { New-AzVMConfig -VMName 'neither' } 'PreferredVMSize'
        Assert-ThrowsContains { New-AzVMConfig -VMName 'identity-neither' -IdentityType SystemAssigned } 'PreferredVMSize'
        Assert-ThrowsContains {
            [PSCustomObject]@{ VMName = 'pipeline-both'; VMSize = $size; PreferredVMSize = $size } | New-AzVMConfig
        } 'PreferredVMSize'
        Assert-ThrowsContains {
            New-AzVMConfig -VMName 'identity-both' -IdentityType SystemAssigned -VMSize $size -PreferredVMSize $size
        } 'PreferredVMSize'
        Assert-ThrowsContains {
            New-AzVM -Name 'both' -Size $size -PreferredVMSize $size -Credential $cred -ErrorAction Stop
        } 'PreferredVMSize'

        # Step 5: Empty is bound and reaches service required-parameter validation.
        $empty = New-AzVMConfig -VMName 'empty' -PreferredVMSize ''
        Assert-NotNull $empty.FlexProfile
        Assert-AreEqual '' $empty.FlexProfile.PreferredVMSize
        Assert-Null $empty.HardwareProfile.VmSize
        $nullPreferred = New-AzVMConfig -VMName 'null-preferred' -PreferredVMSize $null
        Assert-NotNull $nullPreferred.FlexProfile
        Assert-Null $nullPreferred.FlexProfile.PreferredVMSize
        Assert-Null $nullPreferred.HardwareProfile.VmSize
        $nullPipeline = [PSCustomObject]@{ VMName = 'null-pipeline'; PreferredVMSize = $null } | New-AzVMConfig
        Assert-NotNull $nullPipeline.FlexProfile
        Assert-Null $nullPipeline.FlexProfile.PreferredVMSize
        Assert-Null $nullPipeline.HardwareProfile.VmSize

        # Step 6: Create the shared resource group.
        New-AzResourceGroup -Name $rgname -Location $loc -Force

        # Step 7: Create preferred-size VMs using the simple and config paths.
        $simpleName = 'flexsimple'
        $simple = New-AzVM -ResourceGroupName $rgname -Location $loc -Name $simpleName `
            -PreferredVMSize $size -Credential $cred -Image Win2022AzureEditionCore -SecurityType Standard `
            -DomainNameLabel ($simpleName + '-' + $rgname) `
            -InformationVariable creationInformation
        $defaultSizeMessages = @($creationInformation | Where-Object { $_.MessageData -like 'No Size value has been provided*' })
        Assert-AreEqual 0 $defaultSizeMessages.Count
        Assert-FlexProfileRoundTrip -VM $simple -PreferredSize $size
        Assert-FlexProfileRoundTrip -VM (Get-AzVM -ResourceGroupName $rgname -Name $simpleName) -PreferredSize $size
        $listed = Get-AzVM -ResourceGroupName $rgname | Where-Object { $_.Name -eq $simpleName }
        Assert-FlexProfileRoundTrip -VM $listed -PreferredSize $size

        $nic = New-FlexProfileTestNetwork -ResourceGroupName $rgname -Location $loc
        $name = 'config' + $rgname
        $config = New-FlexProfileTestConfig -Parameters @{ VMName = $name; PreferredVMSize = $size } `
            -NicId $nic.Id -Credential $cred
        $config | New-AzVM -ResourceGroupName $rgname -Location $loc
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-FlexProfileRoundTrip -VM $vm -PreferredSize $size

        # Step 8: Re-submit an existing Flow VM through New-AzVM without losing either profile.
        $roundTripActualSize = $vm.HardwareProfile.VmSize
        New-AzVM -VM $vm -ResourceGroupName $rgname -Location $loc
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-FlexProfileRoundTrip -VM $vm -PreferredSize $size
        Assert-AreEqual $roundTripActualSize $vm.HardwareProfile.VmSize

        # Step 9: Preserve FlexProfile on tag-only updates; mocked requests cover NoWait parity.
        $vm | Update-AzVM -ResourceGroupName $rgname -Tag @{ purpose = 'flex-profile' }
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-FlexProfileRoundTrip -VM $vm -PreferredSize $size
        Assert-AreEqual 'flex-profile' $vm.Tags['purpose']

        # Step 10: Resize through PreferredVMSize without mutating the supplied VM.
        Stop-AzVM -ResourceGroupName $rgname -Name $name -Force
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        $actualSize = $vm.HardwareProfile.VmSize
        Update-AzVM -ResourceGroupName $rgname -VM $vm -PreferredVMSize $nextSize
        Assert-AreEqual $actualSize $vm.HardwareProfile.VmSize
        Assert-AreEqual $size $vm.FlexProfile.PreferredVMSize
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-FlexProfileRoundTrip -VM $vm -PreferredSize $nextSize
        Start-AzVM -ResourceGroupName $rgname -Name $name
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-FlexProfileRoundTrip -VM $vm -PreferredSize $nextSize
        Assert-NotNull $vm.HardwareProfile.VmSize

        # Step 11: Reject invalid changes and verify that each rejection leaves service state unchanged.
        $stableActualSize = $vm.HardwareProfile.VmSize
        $invalid = Get-AzVM -ResourceGroupName $rgname -Name $name
        $invalid.HardwareProfile.VmSize = if ($stableActualSize -eq 'Standard_D8s_v5') { $size } else { 'Standard_D8s_v5' }
        Assert-False { $invalid.HardwareProfile.VmSize -eq $stableActualSize }
        $invalidRequests = @(
            @{
                Action = { Update-AzVM -ResourceGroupName $rgname -VM $vm -PreferredVMSize 'Not_A_Real_VM_Size' }
                ErrorCode = 'InvalidParameter'
            },
            @{
                Action = { Update-AzVM -ResourceGroupName $rgname -VM $vm -PreferredVMSize '' }
                ErrorCode = 'InvalidParameter'
            },
            @{
                Action = { Update-AzVM -ResourceGroupName $rgname -VM $invalid }
                ErrorCode = 'InvalidParameter'
            }
        )
        foreach ($request in $invalidRequests)
        {
            Assert-ThrowsContains $request.Action $request.ErrorCode
            $unchanged = Get-AzVM -ResourceGroupName $rgname -Name $name
            Assert-AreEqual $nextSize $unchanged.FlexProfile.PreferredVMSize
            Assert-AreEqual $stableActualSize $unchanged.HardwareProfile.VmSize
        }

        # Step 12: Opt out by explicitly removing FlexProfile and selecting a fixed size.
        $vm = Get-AzVM -ResourceGroupName $rgname -Name $name
        $vm.FlexProfile = $null
        $vm.HardwareProfile.VmSize = $size
        Update-AzVM -ResourceGroupName $rgname -VM $vm
        $fixed = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-Null $fixed.FlexProfile
        Assert-AreEqual $size $fixed.HardwareProfile.VmSize

        # Step 13: A direct fixed-to-Flow switch must not retain hardwareProfile.vmSize.
        $direct = Get-AzVM -ResourceGroupName $rgname -Name $name
        $direct.FlexProfile = New-Object -TypeName Microsoft.Azure.Management.Compute.Models.FlexProfile -ArgumentList $nextSize
        Assert-AreEqual $size $direct.HardwareProfile.VmSize
        Assert-ThrowsContains { Update-AzVM -ResourceGroupName $rgname -VM $direct } 'InvalidParameter'
        $unchanged = Get-AzVM -ResourceGroupName $rgname -Name $name
        Assert-Null $unchanged.FlexProfile
        Assert-AreEqual $size $unchanged.HardwareProfile.VmSize

        # Step 14: The PreferredVMSize parameter performs the valid fixed-to-Flow conversion.
        Update-AzVM -ResourceGroupName $rgname -VM $fixed -PreferredVMSize $size
        Assert-Null $fixed.FlexProfile
        Assert-AreEqual $size $fixed.HardwareProfile.VmSize
        Assert-FlexProfileRoundTrip -VM (Get-AzVM -ResourceGroupName $rgname -Name $name) -PreferredSize $size
    }
    finally
    {
        Remove-AzResourceGroup -Name $rgname -Force -ErrorAction SilentlyContinue
    }
}

<#
.SYNOPSIS
Tests each FlexProfile validation independently so placement capacity cannot block other cases.
#>
function Test-FlexProfileValidation
{
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet('AvailabilitySet', 'ProximityPlacementGroup', 'CapacityReservation', 'Vmss',
            'Host', 'HostGroup', 'EmptyPreferredSize', 'InvalidPreferredSize', 'NullPreferredSize')]
        [string] $ValidationCase
    )

    $rgname = Get-ComputeTestResourceName
    $loc = 'eastasia'
    $size = 'Standard_D2s_v5'
    $password = Get-PasswordForVM | ConvertTo-SecureString -AsPlainText -Force
    $cred = New-Object System.Management.Automation.PSCredential ('admin01', $password)
    try
    {
        New-AzResourceGroup -Name $rgname -Location $loc -Tag @{ Owner = 'ComputeTest' } -Force
        $parameters = @{ VMName = 'validation-vm'; PreferredVMSize = $size }
        $nic = $null
        $expectedError = 'InvalidParameter'
        switch ($ValidationCase)
        {
            'AvailabilitySet'
            {
                $availability = New-AzAvailabilitySet -ResourceGroupName $rgname -Name 'flex-as' `
                    -Location $loc -Sku Aligned -PlatformFaultDomainCount 2 -PlatformUpdateDomainCount 5
                $parameters.AvailabilitySetId = $availability.Id
            }
            'ProximityPlacementGroup'
            {
                $ppg = New-AzProximityPlacementGroup -ResourceGroupName $rgname -Name 'flex-ppg' `
                    -Location $loc -ProximityPlacementGroupType Standard
                $parameters.ProximityPlacementGroupId = $ppg.Id
            }
            'CapacityReservation'
            {
                # Keep this rejection test independent of reservable capacity.
                $reservation = New-AzCapacityReservationGroup -ResourceGroupName $rgname -Name 'flex-crg' -Location $loc
                $parameters.CapacityReservationGroupId = $reservation.Id
                $expectedError = "FlexProfile is not supported with 'capacityReservation"
            }
            'Vmss'
            {
                $nic = New-FlexProfileTestNetwork -ResourceGroupName $rgname -Location $loc
                $ipConfig = New-AzVmssIpConfig -Name 'ipconfig1' -SubnetId $nic.IpConfigurations[0].Subnet.Id
                $vmssConfig = New-AzVmssConfig -Location $loc -SkuCapacity 0 -SkuName $size `
                    -OrchestrationMode Flexible -PlatformFaultDomainCount 1 -SecurityType Standard
                $vmssConfig = Add-AzVmssNetworkInterfaceConfiguration -VirtualMachineScaleSet $vmssConfig `
                    -Name 'nicconfig1' -Primary $true -IPConfiguration $ipConfig -NetworkApiVersion '2020-11-01'
                $vmssConfig = Set-AzVmssOSProfile -VirtualMachineScaleSet $vmssConfig `
                    -ComputerNamePrefix 'flexvm' -AdminUsername $cred.UserName -AdminPassword $cred.Password
                $vmssConfig = Set-AzVmssStorageProfile -VirtualMachineScaleSet $vmssConfig `
                    -OsDiskCreateOption FromImage -ManagedDisk Standard_LRS -ImageReferencePublisher 'MicrosoftWindowsServer' `
                    -ImageReferenceOffer 'WindowsServer' -ImageReferenceSku '2022-datacenter-azure-edition' -ImageReferenceVersion 'latest'
                $vmss = New-AzVmss -ResourceGroupName $rgname -VMScaleSetName 'flex-vmss' -VirtualMachineScaleSet $vmssConfig
                $parameters.VmssId = $vmss.Id
            }
            { $_ -in @('Host', 'HostGroup') }
            {
                $hostGroup = New-AzHostGroup -ResourceGroupName $rgname -Name 'flex-hg' -Location $loc `
                    -PlatformFaultDomain 1 -SupportAutomaticPlacement $true
                $hostResource = New-AzHost -ResourceGroupName $rgname -HostGroupName $hostGroup.Name `
                    -Name 'flex-host' -Location $loc -Sku DSv5-Type1
                $parameters.HostId = $hostResource.Id
            }
            'EmptyPreferredSize'
            {
                $parameters.PreferredVMSize = ''
            }
            'InvalidPreferredSize'
            {
                $parameters.PreferredVMSize = 'Not_A_Real_VM_Size'
            }
        }

        if ($ValidationCase -eq 'NullPreferredSize')
        {
            Assert-ThrowsContains {
                New-AzVM -ResourceGroupName $rgname -Location $loc -Name 'nullpreferred' `
                    -PreferredVMSize $null -Credential $cred -Image Win2022AzureEditionCore -SecurityType Standard `
                    -DomainNameLabel ('nullpreferred-' + $rgname)
            } "'PreferredVMSize' cannot be null."
        }
        elseif ($ValidationCase -eq 'HostGroup')
        {
            Assert-ThrowsContains {
                New-AzVM -ResourceGroupName $rgname -Location $loc -Name 'hostgroup-vm' `
                    -PreferredVMSize $size -HostGroupId $hostGroup.Id -Credential $cred `
                    -Image Win2022AzureEditionCore -SecurityType Standard -DomainNameLabel ('hostgroup-' + $rgname)
            } "FlexProfile is not supported with 'hostGroup'"
        }
        else
        {
            if ($null -eq $nic)
            {
                $nic = New-FlexProfileTestNetwork -ResourceGroupName $rgname -Location $loc
            }
            $config = New-FlexProfileTestConfig -Parameters $parameters -NicId $nic.Id -Credential $cred
            Assert-ThrowsContains { New-AzVM -ResourceGroupName $rgname -Location $loc -VM $config } $expectedError
        }
    }
    finally
    {
        Remove-AzResourceGroup -Name $rgname -Force -ErrorAction SilentlyContinue
    }
}
