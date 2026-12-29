### Example 1: Approve a private endpoint connection
```powershell
Update-AzAlbPrivateEndpointConnection -Name test-pec -AlbName test-alb -ResourceGroupName test-rg -PrivateLinkServiceConnectionStateStatus Approved -PrivateLinkServiceConnectionStateDescription "Approved by admin"
```

This command approves a pending private endpoint connection to an Application Gateway for Containers resource.

### Example 2: Reject a private endpoint connection
```powershell
Update-AzAlbPrivateEndpointConnection -Name test-pec -AlbName test-alb -ResourceGroupName test-rg -PrivateLinkServiceConnectionStateStatus Rejected -PrivateLinkServiceConnectionStateDescription "Rejected by admin"
```

This command rejects a private endpoint connection to an Application Gateway for Containers resource.
