---
external help file: Microsoft.Azure.PowerShell.Cmdlets.Batch.dll-Help.xml
Module Name: Az.Batch
online version: https://learn.microsoft.com/powershell/module/az.batch/update-azrmbatchpool
schema: 2.0.0
---

# Update-AzRmBatchPool

## SYNOPSIS
Sets the user-assigned managed identities of a pool.

## SYNTAX

```
Update-AzRmBatchPool [-Id] <String> [-UserAssignedIdentity <String[]>]
 -BatchContext <BatchAccountContext> [-PassThru] [-DefaultProfile <IAzureContextContainer>]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

## DESCRIPTION
The **Update-AzRmBatchPool** cmdlet sets the user-assigned managed identities of an existing pool.
With an identity, tasks can use other Azure services, such as Azure Storage, without a stored password or key.
This cmdlet is in preview.

Change the identities while the pool has 0 nodes.
If the pool has nodes or is adding some, the cmdlet makes the change and writes a warning.
Only nodes that are created after the pool was at 0 nodes are then sure to get it.
To update all nodes, scale the pool to 0 dedicated and 0 low-priority nodes, and then up again.

The cmdlet uses the Batch management API, so it always uses Microsoft Entra authentication.
You need permission to read and change the pool, and to use each identity, for example with the Managed Identity Operator role on the identity.

To see the identities of a pool, use the Get-AzBatchPool cmdlet and look at the **Identity** property.

## EXAMPLES

### Example 1: Give an identity to a pool with 0 nodes, and then add nodes
```powershell
$Context = Get-AzBatchAccount -AccountName "contosobatch" -ResourceGroupName "ContosoGroup"
$IdentityId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/ContosoGroup/providers/Microsoft.ManagedIdentity/userAssignedIdentities/ContosoIdentity"
Update-AzRmBatchPool -Id "MyPool" -UserAssignedIdentity $IdentityId -BatchContext $Context
Start-AzBatchPoolResize -Id "MyPool" -TargetDedicatedComputeNodes 3 -BatchContext $Context
```

The first command gets the Batch account.
The third command gives the identity to the pool. If the pool had other identities, they are removed.
The last command sets the pool to three dedicated nodes. They have the identity.

### Example 2: Remove all identities from a pool
```powershell
$Context = Get-AzBatchAccount -AccountName "contosobatch" -ResourceGroupName "ContosoGroup"
Update-AzRmBatchPool -Id "MyPool" -UserAssignedIdentity @() -BatchContext $Context
```

An empty array removes all identities from the pool.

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

### -BatchContext
Specifies the **BatchAccountContext** instance of the account that the pool is in.
Use the Get-AzBatchAccount cmdlet to get it.
The cmdlet uses the subscription of this account, even if another subscription is the current one.
It always uses Microsoft Entra authentication, even if the **BatchAccountContext** has access keys.

```yaml
Type: Microsoft.Azure.Commands.Batch.BatchAccountContext
Parameter Sets: (All)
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

### -DefaultProfile
The credentials, account, tenant, and subscription used for communication with Azure.

```yaml
Type: Microsoft.Azure.Commands.Common.Authentication.Abstractions.Core.IAzureContextContainer
Parameter Sets: (All)
Aliases: AzContext, AzureRmContext, AzureCredential

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Id
Specifies the ID of the pool to update.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases:

Required: True
Position: 0
Default value: None
Accept pipeline input: True (ByPropertyName)
Accept wildcard characters: False
```

### -PassThru
Returns `$true` if the update succeeds.
By default, this cmdlet returns nothing.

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

### -UserAssignedIdentity
Specifies the resource IDs of all the user-assigned managed identities that the pool should have.
The pool's other identities are removed. To keep them, include their IDs.
An empty array, `@()`, removes all of them.
The cmdlet stops with an error if you leave this parameter out, or if an ID is empty.

```yaml
Type: System.String[]
Parameter Sets: (All)
Aliases:

Required: False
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
Default value: False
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
Default value: False
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### System.String

### Microsoft.Azure.Commands.Batch.BatchAccountContext

## OUTPUTS

### System.Boolean

## NOTES

## RELATED LINKS

[Get-AzBatchAccount](./Get-AzBatchAccount.md)

[Get-AzBatchPool](./Get-AzBatchPool.md)

[New-AzBatchPool](./New-AzBatchPool.md)

[Set-AzBatchPool](./Set-AzBatchPool.md)

[Start-AzBatchPoolResize](./Start-AzBatchPoolResize.md)

[Azure Batch Cmdlets](/powershell/module/Az.Batch/)
