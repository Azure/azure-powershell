---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Network.dll-Help.xml
Module Name: Az.Network
online version: https://learn.microsoft.com/powershell/module/az.network/new-azapplicationgatewayauthconfig
schema: 2.0.0
---

# New-AzApplicationGatewayAuthConfig

## SYNOPSIS
Creates an Application Gateway authentication policy binding.

## SYNTAX

### ByResourceId (Default)
```
New-AzApplicationGatewayAuthConfig -Name <String> -AuthenticationPolicyId <String>
 [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [<CommonParameters>]
```

### ByResource
```
New-AzApplicationGatewayAuthConfig -Name <String> -AuthenticationPolicy <PSAuthenticationPolicy>
 [-DefaultProfile <IAzureContextContainer>] [-AcquirePolicyToken]
 [-ChangeReference <String>] [<CommonParameters>]
```

## DESCRIPTION
Creates an in-memory named authentication policy binding.
Use AuthConfig on request routing rule or advanced routing rule builders, or DefaultAuthConfig on advanced routing map builders.
Only one binding is supported per collection. Authentication policies must be reachable through a request routing rule with an HTTPS listener.
Persist gateway changes with Set-AzApplicationGateway. To unbind, supply an empty array to the corresponding builder and persist the updated gateway before deleting the policy.

## EXAMPLES

### Example 1: Bind a policy to an HTTPS request routing rule
```powershell
$policy = Get-AzAuthenticationPolicy -ResourceGroupName "rg" -Name "jwtPolicy"
$auth = New-AzApplicationGatewayAuthConfig -Name "jwt" -AuthenticationPolicy $policy
$gateway = Get-AzApplicationGateway -ResourceGroupName "rg" -Name "gateway"
$rule = Get-AzApplicationGatewayRequestRoutingRule -ApplicationGateway $gateway -Name "httpsRule"
$rule.AuthConfigs = @($auth)
$gateway = Set-AzApplicationGateway -ApplicationGateway $gateway
```

Updates an existing HTTPS rule without replacing its listener or backend settings.

### Example 2: Bind an advanced routing map and rule
```powershell
$ruleAuth = New-AzApplicationGatewayAuthConfig -Name "apiJwt" -AuthenticationPolicyId $policy.Id
$defaultAuth = New-AzApplicationGatewayAuthConfig -Name "defaultJwt" -AuthenticationPolicyId $policy.Id
$rule = New-AzApplicationGatewayAdvancedRoutingRuleConfig -Name "api" -Priority 100 -BackendAddressPoolId $pool.Id -BackendHttpSettingsId $settings.Id -AuthConfig $ruleAuth
$map = New-AzApplicationGatewayAdvancedRoutingMap -Name "map" -AdvancedRoutingRule $rule -DefaultBackendAddressPoolId $pool.Id -DefaultBackendHttpSettingsId $settings.Id -DefaultAuthConfig $defaultAuth
```

Creates a rule and map with authentication bindings. Binding names must be unique across the gateway, so the rule and map default use distinct names even when they reference the same policy. Add the map to a gateway reachable through an HTTPS listener and persist the gateway.

## PARAMETERS

### -Name
The binding name.

```yaml
Type: System.String
Parameter Sets: (All)
Required: True
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -AuthenticationPolicyId
The authentication policy resource ID.

```yaml
Type: System.String
Parameter Sets: ByResourceId
Required: True
Position: Named
Accept pipeline input: False
Accept wildcard characters: False
```

### -AuthenticationPolicy
An existing authentication policy.

```yaml
Type: Microsoft.Azure.Commands.Network.Models.PSAuthenticationPolicy
Parameter Sets: ByResource
Required: True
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

### Microsoft.Azure.Commands.Network.Models.PSApplicationGatewayAuthConfig

## NOTES

## RELATED LINKS

[New-AzAuthenticationPolicy](New-AzAuthenticationPolicy.md)
[New-AzApplicationGatewayRequestRoutingRule](New-AzApplicationGatewayRequestRoutingRule.md)
[New-AzApplicationGatewayAdvancedRoutingRuleConfig](New-AzApplicationGatewayAdvancedRoutingRuleConfig.md)
[New-AzApplicationGatewayAdvancedRoutingMap](New-AzApplicationGatewayAdvancedRoutingMap.md)
