---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Network.dll-Help.xml
Module Name: Az.Network
online version: https://learn.microsoft.com/powershell/module/az.network/new-azauthenticationpolicy
schema: 2.0.0
---

# New-AzAuthenticationPolicy

## SYNOPSIS
Creates a Microsoft Network authentication policy.

## SYNTAX

```
New-AzAuthenticationPolicy -Name <String> -ResourceGroupName <String> -Location <String>
 -AuthenticationProperties <PSAuthenticationProviderProperties> [-UserTrustProviderType <String>]
 [-OnUnauthenticatedRequest <String>] [-UserAssignedIdentityId <String[]>] [-Tag <Hashtable>]
 [-AsJob] [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Creates an authentication policy for Microsoft Entra JWT validation or user sign-in.
Create the provider configuration with New-AzAuthenticationPolicyProviderConfig.
For user sign-in, ClientSecret is a Key Vault secret URL, not a secret value, and the policy's user-assigned identity must be able to read that secret.
When OnUnauthenticatedRequest is omitted, the service defaults to deny for JWT validation and authenticate for user sign-in.
Existing policies are not overwritten; use Set-AzAuthenticationPolicy to update them.

## EXAMPLES

### Example 1: Create a JWT validation policy
```powershell
$provider = New-AzAuthenticationPolicyProviderConfig -Issuer "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/" -ClientId "11111111-1111-1111-1111-111111111111" -JwksUri "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/discovery/v2.0/keys" -Audience "api://application"
$policy = New-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "jwtPolicy" -Location "westus" -AuthenticationProperties $provider -OnUnauthenticatedRequest deny
```

Creates a JWT validation policy.

### Example 2: Create a user sign-in policy
```powershell
$provider = New-AzAuthenticationPolicyProviderConfig -Issuer "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/" -ClientId "11111111-1111-1111-1111-111111111111" -ClientSecret "https://myvault.vault.azure.net/secrets/client" -Scope "openid","profile" -SessionTimeout 3600 -SessionCookieName "AuthSession"
$policy = New-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "signinPolicy" -Location "westus" -AuthenticationProperties $provider -UserAssignedIdentityId $identity.Id
```

Creates a user sign-in policy using an existing user-assigned managed identity.

## PARAMETERS

### -Name
The authentication policy name.

```yaml
Type: System.String
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -ResourceGroupName
The resource group name.

```yaml
Type: System.String
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -Location
The policy location.

```yaml
Type: System.String
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -AuthenticationProperties
The provider configuration returned by New-AzAuthenticationPolicyProviderConfig.

```yaml
Type: Microsoft.Azure.Commands.Network.Models.PSAuthenticationProviderProperties
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -UserTrustProviderType
The trust provider. Only entra is supported.

```yaml
Type: System.String
Parameter Sets: (All)
Accepted values: entra
Required: False
Position: Named
Default value: entra
Accept pipeline input: False
Accept wildcard characters: False
```

### -OnUnauthenticatedRequest
The action for unauthenticated requests. Omit to use the service's policy-specific default.

```yaml
Type: System.String
Parameter Sets: (All)
Accepted values: allow, authenticate, deny
Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -UserAssignedIdentityId
Resource IDs of user-assigned identities used to access the Key Vault secret.

```yaml
Type: System.String[]
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -Tag
Resource tags.

```yaml
Type: System.Collections.Hashtable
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
Default value: False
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
Shows what would happen without creating the policy.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -Confirm
Prompts for confirmation before creating the policy.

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

### System.String

## OUTPUTS

### Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy

## NOTES

## RELATED LINKS

[Get-AzAuthenticationPolicy](Get-AzAuthenticationPolicy.md)
[Set-AzAuthenticationPolicy](Set-AzAuthenticationPolicy.md)
[New-AzApplicationGatewayAuthConfig](New-AzApplicationGatewayAuthConfig.md)
