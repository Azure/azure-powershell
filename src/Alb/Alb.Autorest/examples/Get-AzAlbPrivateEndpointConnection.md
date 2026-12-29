### Example 1: List private endpoint connections for an Application Gateway for Containers resource
```powershell
Get-AzAlbPrivateEndpointConnection -AlbName test-alb -ResourceGroupName test-rg
```

This command lists all private endpoint connections of an Application Gateway for Containers resource.

### Example 2: Get a specific private endpoint connection
```powershell
Get-AzAlbPrivateEndpointConnection -Name test-pec -AlbName test-alb -ResourceGroupName test-rg
```

This command gets a specific private endpoint connection of an Application Gateway for Containers resource.
