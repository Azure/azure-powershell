---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Network.dll-Help.xml
Module Name: Az.Network
online version: https://learn.microsoft.com/powershell/module/az.network/new-azauthenticationpolicyproviderconfig
schema: 2.0.0
---

# New-AzAuthenticationPolicyProviderConfig

## SYNOPSIS
Creates an authentication provider configuration.

## SYNTAX

```
New-AzAuthenticationPolicyProviderConfig -Issuer <String> -ClientId <String> [-JwksUri <String>]
 [-Audience <String>] [-ClientSecret <String>] [-Scope <String[]>] [-SessionTimeout <Int32>]
 [-SessionCookieName <String>] [-DefaultProfile <IAzureContextContainer>]
 [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

## DESCRIPTION
Creates an in-memory provider configuration for New-AzAuthenticationPolicy.
For JWT validation, supply JwksUri and Audience. For user sign-in, supply a Key Vault secret URL in ClientSecret and the desired scopes and session settings.
No Azure resource is created by this command.

## EXAMPLES

### Example 1: Configure user sign-in
```powershell
$provider = New-AzAuthenticationPolicyProviderConfig -Issuer "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/" -ClientId "11111111-1111-1111-1111-111111111111" -ClientSecret "https://myvault.vault.azure.net/secrets/client" -Scope "openid","profile" -SessionTimeout 3600 -SessionCookieName "AuthSession"
```

Creates provider settings for a one-hour sign-in session.

## PARAMETERS

### -Issuer
The absolute HTTPS issuer URL, including its trailing slash.

```yaml
Type: System.String
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -ClientId
The Microsoft Entra application client ID, formatted as a GUID.

```yaml
Type: System.String
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -JwksUri
The HTTPS JSON Web Key Set URL used for JWT validation.

```yaml
Type: System.String
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -Audience
The intended JWT audience. Only one audience is supported.

```yaml
Type: System.String
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -ClientSecret
The HTTPS Key Vault secret URL used for user sign-in. Supply the reference, never the secret value. The policy's user-assigned identity reads the secret at runtime.

```yaml
Type: System.String
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -Scope
Up to 10 requested scopes. Each scope supports up to 128 characters and all scopes together support up to 256 characters.

```yaml
Type: System.String[]
Parameter Sets: (All)
Required: False
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -SessionTimeout
Session timeout in seconds, from 1 to 604800. The value is serialized to the service as a decimal string. Omit to use the service default of 86400 seconds.

```yaml
Type: System.Int32
Parameter Sets: (All)
Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SessionCookieName
The session cookie name for user sign-in.

```yaml
Type: System.String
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

### CommonParameters
This cmdlet supports the common parameters. For more information, see [about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### None

## OUTPUTS

### Microsoft.Azure.Commands.Network.Models.PSAuthenticationProviderProperties

## NOTES

## RELATED LINKS

[New-AzAuthenticationPolicy](New-AzAuthenticationPolicy.md)
