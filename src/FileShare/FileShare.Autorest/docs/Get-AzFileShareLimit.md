---
external help file:
Module Name: Az.FileShare
online version: https://learn.microsoft.com/powershell/module/az.fileshare/get-azfilesharelimit
schema: 2.0.0
---

# Get-AzFileShareLimit

## SYNOPSIS
Get file shares limits.

## SYNTAX

### GetExpanded (Default)
```
Get-AzFileShareLimit -Location <String> [-SubscriptionId <String[]>] [-MediaTier <String>]
 [-Protocol <String>] [-ScaleMode <String>] [-DefaultProfile <PSObject>] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### Get
```
Get-AzFileShareLimit -Location <String> -Body <IFileShareLimitsRequest> [-SubscriptionId <String[]>]
 [-DefaultProfile <PSObject>] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### GetViaIdentity
```
Get-AzFileShareLimit -InputObject <IFileShareIdentity> -Body <IFileShareLimitsRequest>
 [-DefaultProfile <PSObject>] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### GetViaIdentityExpanded
```
Get-AzFileShareLimit -InputObject <IFileShareIdentity> [-MediaTier <String>] [-Protocol <String>]
 [-ScaleMode <String>] [-DefaultProfile <PSObject>] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### GetViaJsonFilePath
```
Get-AzFileShareLimit -Location <String> -JsonFilePath <String> [-SubscriptionId <String[]>]
 [-DefaultProfile <PSObject>] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### GetViaJsonString
```
Get-AzFileShareLimit -Location <String> -JsonString <String> [-SubscriptionId <String[]>]
 [-DefaultProfile <PSObject>] [-Confirm] [-WhatIf] [<CommonParameters>]
```

## DESCRIPTION
Get file shares limits.

## EXAMPLES

### Example 1: Get file shares limitation
```powershell
Get-AzFileShareLimit -Location uaecentral
```

```output
LimitMaxFileShare                             : 1000
LimitMaxFileSharePrivateEndpointConnection    : 100
LimitMaxFileShareSnapshot                     : 200
LimitMaxFileShareSubnet                       : 400
LimitMaxProvisionedIoPerSec                   : 100000
LimitMaxProvisionedStorageGiB                 : 262144
LimitMaxProvisionedThroughputMiBPerSec        : 10240
LimitMinProvisionedIoPerSec                   : 3000
LimitMinProvisionedStorageGiB                 : 32
LimitMinProvisionedThroughputMiBPerSec        : 125
ProvisioningConstantBaseIoPerSec              : 3000
ProvisioningConstantBaseThroughputMiBPerSec   : 125
ProvisioningConstantGuardrailIoPerSecScalar   : 5
ProvisioningConstantGuardrailThroughputScalar : 5
ProvisioningConstantScalarIoPerSec            : 1
ProvisioningConstantScalarThroughputMiBPerSec : 0.1
```

This command gets file shares limitation of a specific location.

## PARAMETERS

### -Body
Request structure for the file share limits API.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareLimitsRequest
Parameter Sets: Get, GetViaIdentity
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
Parameter Sets: GetViaIdentity, GetViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Get operation

```yaml
Type: System.String
Parameter Sets: GetViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Get operation

```yaml
Type: System.String
Parameter Sets: GetViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Location
The name of the Azure region.

```yaml
Type: System.String
Parameter Sets: Get, GetExpanded, GetViaJsonFilePath, GetViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -MediaTier
The storage media tier.
Defaults to SSD.

```yaml
Type: System.String
Parameter Sets: GetExpanded, GetViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Protocol
The file sharing protocol.
Defaults to NFS.

```yaml
Type: System.String
Parameter Sets: GetExpanded, GetViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ScaleMode
The scale mode.
Defaults to Compatibility.

```yaml
Type: System.String
Parameter Sets: GetExpanded, GetViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SubscriptionId
The ID of the target subscription.
The value must be an UUID.

```yaml
Type: System.String[]
Parameter Sets: Get, GetExpanded, GetViaJsonFilePath, GetViaJsonString
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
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

### Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareLimitsRequest

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareLimitsResponse

## NOTES

## RELATED LINKS

