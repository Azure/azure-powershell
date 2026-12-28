---
external help file:
Module Name: Az.FileShare
online version: https://learn.microsoft.com/powershell/module/az.fileshare/start-azfileshareredundancyconversion
schema: 2.0.0
---

# Start-AzFileShareRedundancyConversion

## SYNOPSIS
Starts a redundancy conversion for the file share.

## SYNTAX

### StartExpanded (Default)
```
Start-AzFileShareRedundancyConversion -ResourceGroupName <String> -ResourceName <String>
 -TargetRedundancy <String> [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-PassThru] [-Confirm]
 [-WhatIf] [<CommonParameters>]
```

### Start
```
Start-AzFileShareRedundancyConversion -ResourceGroupName <String> -ResourceName <String>
 -Body <IStartRedundancyConversionRequest> [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-PassThru]
 [-Confirm] [-WhatIf] [<CommonParameters>]
```

### StartViaIdentity
```
Start-AzFileShareRedundancyConversion -InputObject <IFileShareIdentity>
 -Body <IStartRedundancyConversionRequest> [-DefaultProfile <PSObject>] [-PassThru] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### StartViaIdentityExpanded
```
Start-AzFileShareRedundancyConversion -InputObject <IFileShareIdentity> -TargetRedundancy <String>
 [-DefaultProfile <PSObject>] [-PassThru] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### StartViaJsonFilePath
```
Start-AzFileShareRedundancyConversion -ResourceGroupName <String> -ResourceName <String>
 -JsonFilePath <String> [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-PassThru] [-Confirm]
 [-WhatIf] [<CommonParameters>]
```

### StartViaJsonString
```
Start-AzFileShareRedundancyConversion -ResourceGroupName <String> -ResourceName <String> -JsonString <String>
 [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-PassThru] [-Confirm] [-WhatIf] [<CommonParameters>]
```

## DESCRIPTION
Starts a redundancy conversion for the file share.

## EXAMPLES

### Example 1: Start a conversion to zone redundancy
```powershell
Start-AzFileShareRedundancyConversion -ResourceGroupName "myresourcegroup" -ResourceName "myfileshare" -TargetRedundancy Zone
```

This command starts an asynchronous conversion to zone redundancy.
The file share must support the requested conversion.
For NFS (Network File System) file shares, the service requires private-endpoint-only access.
Use `Get-AzFileShareRedundancyConversionStatus` to monitor progress.

### Example 2: Start a conversion using a file share identity
```powershell
$share = Get-AzFileShare -ResourceGroupName "myresourcegroup" -ResourceName "myfileshare"
Start-AzFileShareRedundancyConversion -InputObject $share -TargetRedundancy Local
```

This command starts a conversion to local redundancy using an existing file share object.
The conversion is asynchronous; use `Get-AzFileShareRedundancyConversionStatus` to check whether it completed.

## PARAMETERS

### -Body
Parameters for starting a redundancy conversion.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionRequest
Parameter Sets: Start, StartViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -DefaultProfile
The DefaultProfile parameter is not functional.
Use the SubscriptionId parameter when available if executing the cmdlet against a different subscription.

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

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareIdentity
Parameter Sets: StartViaIdentity, StartViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Start operation

```yaml
Type: System.String
Parameter Sets: StartViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Start operation

```yaml
Type: System.String
Parameter Sets: StartViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -PassThru
Returns true when the command succeeds

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ResourceGroupName
The name of the resource group.
The name is case insensitive.

```yaml
Type: System.String
Parameter Sets: Start, StartExpanded, StartViaJsonFilePath, StartViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ResourceName
The resource name of the file share, as seen by the administrator through Azure Resource Manager.

```yaml
Type: System.String
Parameter Sets: Start, StartExpanded, StartViaJsonFilePath, StartViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SubscriptionId
The ID of the target subscription.
The value must be an UUID.

```yaml
Type: System.String
Parameter Sets: Start, StartExpanded, StartViaJsonFilePath, StartViaJsonString
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
Accept pipeline input: False
Accept wildcard characters: False
```

### -TargetRedundancy
The requested target redundancy for the conversion.

```yaml
Type: System.String
Parameter Sets: StartExpanded, StartViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Confirm
Prompts you for confirmation before running the cmdlet.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases: cf

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -WhatIf
Shows what would happen if the cmdlet runs.
The cmdlet is not run.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases: wi

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareIdentity

### Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionRequest

## OUTPUTS

### System.Boolean

## NOTES

## RELATED LINKS
