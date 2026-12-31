---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Network.dll-Help.xml
Module Name: Az.Network
online version: https://learn.microsoft.com/powershell/module/az.network/get-azauthenticationpolicy
schema: 2.0.0
---

# Get-AzAuthenticationPolicy

## SYNOPSIS
Gets authentication policies.

## SYNTAX

### ByName (Default)
```
Get-AzAuthenticationPolicy [-Name <String>] [-ResourceGroupName <String>]
 [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [<CommonParameters>]
```

### ByResourceId
```
Get-AzAuthenticationPolicy -ResourceId <String> [-DefaultProfile <IAzureContextContainer>]
 [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

## DESCRIPTION
Gets a policy by name and resource group or resource ID. Omit Name to list policies in a resource group, or omit both Name and ResourceGroupName to list policies in the subscription. Name and ResourceGroupName support wildcards. All pages are retrieved.

## EXAMPLES

### Example 1: Get a policy
```powershell
$policy = Get-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "jwtPolicy"
```

Returns the named policy, including its provider configuration, identity, associated resources, and provisioning state.

### Example 2: List matching policies
```powershell
Get-AzAuthenticationPolicy -Name "jwt*"
```

Lists matching policies across the current subscription.

## PARAMETERS

### -Name
The policy name or wildcard pattern.

```yaml
Type: System.String
Parameter Sets: ByName
Required: False
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: True
```

### -ResourceGroupName
The resource group name or wildcard pattern.

```yaml
Type: System.String
Parameter Sets: ByName
Required: False
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: True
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

### CommonParameters
This cmdlet supports the common parameters. For more information, see [about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### System.String

## OUTPUTS

### Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy

## NOTES

## RELATED LINKS

[New-AzAuthenticationPolicy](New-AzAuthenticationPolicy.md)
[Set-AzAuthenticationPolicy](Set-AzAuthenticationPolicy.md)
