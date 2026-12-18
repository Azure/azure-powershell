### Example 1: Register a virtual machine with its system-assigned identity
```powershell
$vm = Get-AzVM -ResourceGroupName 'myResourceGroup' -Name 'myVM'
# Set the identity at registration; changing it later requires deleting and recreating the protected resource.
$registration = @{
    ResourceGroupName         = 'myResourceGroup'
    NeuroShieldName           = 'myNeuroShield'
    ProtectedResourceName     = 'myProtectedResource'
    TargetResourceId          = $vm.Id
    TargetIdentityType        = 'SystemAssigned'
    TargetIdentityPrincipalId = $vm.Identity.PrincipalId
    TargetIdentityTenantId    = $vm.Identity.TenantId
}
New-AzNetworkSecurityNeuroShieldProtectedResource @registration
```

This example uses `Get-AzVM` from Az.Compute to read a VM that already has a system-assigned identity.
The target identity is optional at registration. If you specify `SystemAssigned`, supply both the VM identity's nonzero principal ID and tenant ID.
To add, remove, or change the identity later, delete and recreate the protected-resource registration, not the VM.

Inventory assessments and remediation also require the `Microsoft.Azure.Networking/Neuron` VM extension, installed separately using the service-provided settings.
Its managed identity must be attached to the VM and match the protected-resource registration.
This cmdlet does not install the VM extension, and installing the VM extension alone does not register the protected resource.
