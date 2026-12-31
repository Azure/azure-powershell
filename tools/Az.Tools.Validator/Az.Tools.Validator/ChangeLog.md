<!--
    Please leave this section at the top of the change log.

    Changes for the upcoming release should go under the section titled "Upcoming Release", and should adhere to the following format:

    ## Upcoming Release
    * Overview of change #1
        - Additional information about change #1
    * Overview of change #2
        - Additional information about change #2
        - Additional information about change #2
    * Overview of change #3
    * Overview of change #4
        - Additional information about change #4

    ## YYYY.MM.DD - Version X.Y.Z (Previous Release)
    * Overview of change #1
        - Additional information about change #1
-->
## Upcoming Release
* Added 'Test-AzScript', which checks Azure PowerShell scripts for errors without running them
    - Reports parse errors, unknown cmdlets and parameters, parameters that don't fit a parameter set, missing mandatory parameters, and literal values a parameter doesn't allow
    - Reports commands from retired modules (AzureRM, AzureAD, MSOnline and Azure Service Management) and suggests replacements where it can
    - Checks against cmdlet metadata for the four newest Az releases, built into the module, using the version that's installed or that the script pins
    - Checks against the newest Az release in the metadata, or a given release, instead of the installed modules, with '-AzVersion'
    - Returns one result for all inputs, as an object or as JSON ('-AsJson', '-OutFile') that mirrors the output of the Azure CLI 'az validate' command
    - Never runs the script, imports Az modules or signs in to Azure, and works offline
* Fixed how 'using' and 'configuration' statements are recognized right after an operator
