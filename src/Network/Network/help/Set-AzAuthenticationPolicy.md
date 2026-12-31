---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Network.dll-Help.xml
Module Name: Az.Network
online version: https://learn.microsoft.com/powershell/module/az.network/set-azauthenticationpolicy
schema: 2.0.0
---

# Set-AzAuthenticationPolicy

## SYNOPSIS
Updates an authentication policy.

## SYNTAX

```
Set-AzAuthenticationPolicy -InputObject <PSAuthenticationPolicy> [-UserAssignedIdentityId <String[]>]
 [-AsJob] [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Persists a modified policy returned by Get-AzAuthenticationPolicy. The operation replaces the full policy, so retain every provider property, tag, and identity that should remain configured.
UserAssignedIdentityId replaces the identity collection; omitting it preserves InputObject.Identity, and an empty array removes all identities.
Remove gateway bindings before deleting a referenced policy.

## EXAMPLES

### Example 1: Update a JWT validation policy
```powershell
$policy = Get-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "jwtPolicy"
$policy.AuthenticationProperties.Audience = "api://updated-application"
$policy.OnUnauthenticatedRequest = "deny"
$policy | Set-AzAuthenticationPolicy
```

Updates the audience and unauthenticated-request behavior while preserving the other properties.

### Example 2: Replace or remove user-assigned identities
```powershell
$policy = Get-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "jwtPolicy"
$policy = $policy | Set-AzAuthenticationPolicy -UserAssignedIdentityId $identity.Id
$policy | Set-AzAuthenticationPolicy -UserAssignedIdentityId @()
```

Assigns an identity, then removes all identities. User sign-in policies require an identity with access to the Key Vault client secret.

## PARAMETERS

### -InputObject
The policy to update. Modify the object returned by Get-AzAuthenticationPolicy.

```yaml
Type: Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -UserAssignedIdentityId
Replaces the user-assigned identity IDs. An empty array removes all identities.

```yaml
Type: System.String[]
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -AsJob
Runs the operation as a background job.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -DefaultProfile
The credentials, account, tenant, and subscription used for communication with Azure.

```yaml
Type: Microsoft.Azure.Commands.Common.Authentication.Abstractions.Core.IAzureContextContainer
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -AcquirePolicyToken
Acquire an Azure Policy token automatically for this resource operation.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -ChangeReference
The change reference for the operation.

```yaml
Type: System.String
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -WhatIf
Shows what would happen without updating the policy.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -Confirm
Prompts for confirmation before updating the policy.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters. For more information, see [about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy

## OUTPUTS

### Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy

## NOTES

## RELATED LINKS

[Get-AzAuthenticationPolicy](Get-AzAuthenticationPolicy.md)
[New-AzAuthenticationPolicy](New-AzAuthenticationPolicy.md)
