---
Module Name: Az.Tools.Validator
Module Guid: e1763573-aeea-4c36-9f27-d81949f24fda
Help Version: 0.1.0.0
Locale: en-US
---

# Az.Tools.Validator Module

## Description

Checks Azure PowerShell scripts for errors without running them: parse errors, unknown cmdlets and parameters,
parameter sets, mandatory parameters and literal values, against metadata for the Az modules built into the module.
It never runs the scripts, imports Az or signs in to Azure.

## Az.Tools.Validator Cmdlets

### [Test-AzScript](Test-AzScript.md)

Checks Azure PowerShell scripts for errors without running them, and returns one result for all the inputs, as an
object or as JSON.
