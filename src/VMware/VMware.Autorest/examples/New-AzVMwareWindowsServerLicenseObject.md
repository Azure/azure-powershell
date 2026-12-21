### Example 1: Create an in-memory object for WindowsServerLicense.
```powershell
New-AzVMwareWindowsServerLicenseObject
```

```output
Kind
----
WindowsServer
```

Creates an in-memory Windows Server license object to pass to `Update-AzVMwareHost` via the `-License` parameter, enabling Azure Hybrid Benefit for Windows Server on the host.
