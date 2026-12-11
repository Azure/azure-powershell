---
external help file: Az.HorizonDB-help.xml
Module Name: Az.HorizonDB
online version: https://learn.microsoft.com/powershell/module/az.horizondb/initialize-azhorizondbchangedatacapturedestinationidentity
schema: 2.0.0
---

# Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity

## SYNOPSIS
Atomically activates a validated identity assignment for this destination.
If-Match is evaluated against the destination entity tag.
Activating the already-active assignment succeeds idempotently.

## SYNTAX

### ActivateExpanded (Default)
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -ClusterName <String> -DestinationName <String>
 -ResourceGroupName <String> [-SubscriptionId <String>] -IfMatch <String>
 -IdentityAssignmentResourceId <String> [-DrainExistingSession] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

### ActivateViaJsonString
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -ClusterName <String> -DestinationName <String>
 -ResourceGroupName <String> [-SubscriptionId <String>] -IfMatch <String> -JsonString <String>
 [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-WhatIf] [-Confirm]
 [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

### ActivateViaJsonFilePath
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -ClusterName <String> -DestinationName <String>
 -ResourceGroupName <String> [-SubscriptionId <String>] -IfMatch <String> -JsonFilePath <String>
 [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-WhatIf] [-Confirm]
 [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

### Activate
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -ClusterName <String> -DestinationName <String>
 -ResourceGroupName <String> [-SubscriptionId <String>] -IfMatch <String>
 -Body <IActivateChangeDataCaptureIdentityRequest> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

### ActivateViaIdentityClusterExpanded
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -DestinationName <String>
 -ClusterInputObject <IHorizonDbIdentity> -IfMatch <String> -IdentityAssignmentResourceId <String>
 [-DrainExistingSession] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

### ActivateViaIdentityCluster
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -DestinationName <String>
 -ClusterInputObject <IHorizonDbIdentity> -IfMatch <String> -Body <IActivateChangeDataCaptureIdentityRequest>
 [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-WhatIf] [-Confirm]
 [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

### ActivateViaIdentityExpanded
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -InputObject <IHorizonDbIdentity> -IfMatch <String>
 -IdentityAssignmentResourceId <String> [-DrainExistingSession] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

### ActivateViaIdentity
```
Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -InputObject <IHorizonDbIdentity> -IfMatch <String>
 -Body <IActivateChangeDataCaptureIdentityRequest> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

## DESCRIPTION
Atomically activates a validated identity assignment for this destination.
If-Match is evaluated against the destination entity tag.
Activating the already-active assignment succeeds idempotently.

## EXAMPLES

### Example 1: Activate a destination identity and drain existing sessions
```powershell
$subscriptionId = (Get-AzContext).Subscription.Id
$assignmentId = "/subscriptions/$subscriptionId/resourceGroups/example-resource-group/providers/Microsoft.HorizonDb/clusters/example-cluster/changeDataCaptureDestinations/fabric-mirroring/identityAssignments/fabric-writer"

Initialize-AzHorizonDbChangeDataCaptureDestinationIdentity -ResourceGroupName 'example-resource-group' -ClusterName 'example-cluster' -DestinationName 'fabric-mirroring' -IdentityAssignmentResourceId $assignmentId -IfMatch '*' -DrainExistingSession | Format-List -Property Status, TargetIdentityAssignmentResourceId, PreviousIdentityAssignmentResourceId
```

```output
Status                               : Succeeded
TargetIdentityAssignmentResourceId   : /subscriptions/ffffffff-ffff-ffff-ffff-ffffffffffff/resourceGroups/example-resource-group/providers/Microsoft.HorizonDb/clusters/example-cluster/changeDataCaptureDestinations/fabric-mirroring/identityA
                                       ssignments/fabric-writer
PreviousIdentityAssignmentResourceId : /subscriptions/ffffffff-ffff-ffff-ffff-ffffffffffff/resourceGroups/example-resource-group/providers/Microsoft.HorizonDb/clusters/example-cluster/changeDataCaptureDestinations/fabric-mirroring/identityA
                                       ssignments/previous-writer
```

Sample output from the HTTP 200 response.
Values are illustrative REST response data, not a live execution result.

## PARAMETERS

### -AcquirePolicyToken
Acquire an Azure Policy token automatically for this resource operation.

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

### -AsJob
Run the command as a job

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

### -Body
The request to activate an identity assignment for a change data capture destination.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.IActivateChangeDataCaptureIdentityRequest
Parameter Sets: Activate, ActivateViaIdentityCluster, ActivateViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -ChangeReference
The change reference resource ID for this resource operation.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ClusterInputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.IHorizonDbIdentity
Parameter Sets: ActivateViaIdentityClusterExpanded, ActivateViaIdentityCluster
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -ClusterName
The name of the HorizonDB cluster.

```yaml
Type: System.String
Parameter Sets: ActivateExpanded, ActivateViaJsonString, ActivateViaJsonFilePath, Activate
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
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

### -DestinationName
The caller-selected name of the change data capture destination.

```yaml
Type: System.String
Parameter Sets: ActivateExpanded, ActivateViaJsonString, ActivateViaJsonFilePath, Activate, ActivateViaIdentityClusterExpanded, ActivateViaIdentityCluster
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DrainExistingSession
Whether existing destination sessions should drain before the identity cutover.
The default is false.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: ActivateExpanded, ActivateViaIdentityClusterExpanded, ActivateViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -IdentityAssignmentResourceId
The resource ID of an inactive, successfully validated identity assignment under the destination receiving the action.

```yaml
Type: System.String
Parameter Sets: ActivateExpanded, ActivateViaIdentityClusterExpanded, ActivateViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -IfMatch
The destination entity tag.
The action proceeds only when this value matches the destination's current entity tag.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.IHorizonDbIdentity
Parameter Sets: ActivateViaIdentityExpanded, ActivateViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Activate operation

```yaml
Type: System.String
Parameter Sets: ActivateViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Activate operation

```yaml
Type: System.String
Parameter Sets: ActivateViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NoWait
Run the command asynchronously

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
Parameter Sets: ActivateExpanded, ActivateViaJsonString, ActivateViaJsonFilePath, Activate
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
Parameter Sets: ActivateExpanded, ActivateViaJsonString, ActivateViaJsonFilePath, Activate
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

### Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.IActivateChangeDataCaptureIdentityRequest

### Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.IHorizonDbIdentity

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.HorizonDB.Models.IActivateChangeDataCaptureIdentityResult

## NOTES

## RELATED LINKS
