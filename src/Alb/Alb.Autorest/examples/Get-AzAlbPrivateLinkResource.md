### Example 1: List private link resources for an Application Gateway for Containers resource
```powershell
Get-AzAlbPrivateLinkResource -AlbName test-alb -ResourceGroupName test-rg
```

This command lists the private link resources (group IDs) that private endpoints can connect to on an Application Gateway for Containers resource.

### Example 2: Get a specific private link resource
```powershell
Get-AzAlbPrivateLinkResource -Name frontend -AlbName test-alb -ResourceGroupName test-rg
```

This command gets a specific private link resource of an Application Gateway for Containers resource.
