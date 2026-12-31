---
external help file: Az.VMware-help.xml
Module Name: Az.VMware
online version: https://learn.microsoft.com/powershell/module/Az.VMware/new-azvmwarewindowsserverlicenseobject
schema: 2.0.0
---

# New-AzVMwareWindowsServerLicenseObject

## SYNOPSIS
Create an in-memory object for WindowsServerLicense.

## SYNTAX

```
New-AzVMwareWindowsServerLicenseObject [<CommonParameters>]
```

## DESCRIPTION
Create an in-memory object for WindowsServerLicense.

## EXAMPLES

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

## PARAMETERS

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.VMware.Models.WindowsServerLicense

## NOTES

## RELATED LINKS
