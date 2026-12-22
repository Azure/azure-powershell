---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Network.dll-Help.xml
Module Name: Az.Network
online version: https://learn.microsoft.com/powershell/module/az.network/remove-azauthenticationpolicy
schema: 2.0.0
---

# Remove-AzAuthenticationPolicy

## SYNOPSIS
Removes an authentication policy.

## SYNTAX

### ByName (Default)
```
Remove-AzAuthenticationPolicy -Name <String> -ResourceGroupName <String> [-PassThru]
 [-AsJob] [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ByResourceId
```
Remove-AzAuthenticationPolicy -ResourceId <String> [-PassThru] [-AsJob]
 [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ByInputObject
```
Remove-AzAuthenticationPolicy -InputObject <PSAuthenticationPolicy> [-PassThru] [-AsJob]
 [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Deletes an authentication policy by name, resource ID, or pipeline object. Remove all gateway references before deletion. Use -Confirm:$false to suppress the confirmation prompt.

## EXAMPLES

### Example 1: Delete a policy
```powershell
Get-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "jwtPolicy" | Remove-AzAuthenticationPolicy -PassThru
```

Prompts before deleting the policy and returns True after successful deletion.

## PARAMETERS

### -Name
The policy name.

```yaml
Type: System.String
Parameter Sets: ByName
Required: True
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -ResourceGroupName
The resource group name.

```yaml
Type: System.String
Parameter Sets: ByName
Required: True
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -ResourceId
The policy resource ID.

```yaml
Type: System.String
Parameter Sets: ByResourceId
Required: True
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -InputObject
The policy to delete.

```yaml
Type: Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy
Parameter Sets: ByInputObject
Required: True
Position: Named
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -PassThru
Returns True after successful deletion.

```yaml
Type: System.Management.Automation.SwitchParameter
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
Shows what would happen without deleting the policy.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -Confirm
Prompts for confirmation before deleting the policy.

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

### System.String

## OUTPUTS

### System.Boolean

## NOTES

## RELATED LINKS

[Get-AzAuthenticationPolicy](Get-AzAuthenticationPolicy.md)
