---
external help file: Az.NetworkSecurity-help.xml
Module Name: Az.NetworkSecurity
online version: https://learn.microsoft.com/powershell/module/az.networksecurity/get-aznetworksecurityoperation
schema: 2.0.0
---

# Get-AzNetworkSecurityOperation

## SYNOPSIS
Lists operations supported by the Microsoft.NetworkSecurity provider.

## SYNTAX

```
Get-AzNetworkSecurityOperation [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

## DESCRIPTION
Returns the operation names and display information published by Microsoft.NetworkSecurity.
This is the provider's operation catalog, not the progress of an individual NeuroShield operation.

## EXAMPLES

### Example 1: List provider operations
```powershell
Get-AzNetworkSecurityOperation
```

Lists the operations supported by Microsoft.NetworkSecurity.

## PARAMETERS

### -DefaultProfile
The DefaultProfile parameter is not functional.

```yaml
Type: System.Management.Automation.PSObject
Parameter Sets: (All)
Aliases: AzureRMContext, AzureCredential

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.NetworkSecurity.Models.IOperation

## NOTES

## RELATED LINKS
