function WaitForJobToComplete
{
    Param
    (
        [Parameter(Mandatory=$true)]
        [ValidateNotNullOrEmpty()]
        [int]
        $JobId,

        $WaitTimeInSeconds = 3,

        $MaxNumberOfTries = 100
    )

    # Background jobs still run asynchronously when playback skips test sleeps.
    $timeoutInSeconds = $WaitTimeInSeconds * $MaxNumberOfTries
    $result = Wait-Job -Id $JobId -Timeout $timeoutInSeconds -ErrorAction Stop
    if ($null -eq $result)
    {
        throw "Job $JobId did not complete within $timeoutInSeconds seconds."
    }

    return $result
}

function ValidateAppSetting
{
    Param
    (
        [Parameter(Mandatory=$true)]
        [ValidateNotNull()]
        [Hashtable]
        $ExpectedAppSetting,

        [Parameter(Mandatory=$true)]
        [ValidateNotNull()]
        [Hashtable]
        $ActualAppSetting
    )

    $ExpectedAppSetting.Count | Should Be $ActualAppSetting.Count

    foreach ($appSettingName in $ExpectedAppSetting.Keys)
    {
        # In this latest release, all app settings from Get-AzFunctionApp should be null
        $ExpectedAppSetting[$appSettingName] | Should Be $null

        # Validate that the keys is present
        $ActualAppSetting.ContainsKey($appSettingName) | Should Be $true
    }
}

function ValidateAvailableLocation
{
    Param
    (
        [Parameter(Mandatory=$true)]
        [String[]]
        $ActualRegions,

        [Parameter(Mandatory=$true)]
        [String[]]
        $ExpectedRegions
    )

    foreach ($region in $ExpectedRegions)
    {
        $ActualRegions | Should -Contain $region
    }
}

function GetStorageAccountEndpointSuffix
{
    $environmentName = (Get-AzContext).Environment.Name

    switch ($environmentName)
    {
        "AzureUSGovernment" { ';EndpointSuffix=core.usgovcloudapi.net' }
        "AzureChinaCloud"   { ';EndpointSuffix=core.chinacloudapi.cn' }
        "AzureGermanCloud"  { ';EndpointSuffix=core.cloudapi.de' }
        "AzureCloud"        { ';EndpointSuffix=core.windows.net' }
        default { '' }
    }
}

function GetRandomStringValue
{
    param
    (
        [Int]
        $Length = 8
    )

    # Create char array from 'a' to 'z'
    $letters = 97..122 | ForEach-Object { [char]$_ }
    $numbers = 0..9
    $alphanumericLowerCase = $letters + $numbers

    $suffix = [System.Text.StringBuilder]::new()

    for ($index = 0; $index -lt $Length; $index++)
    {
        $value = $alphanumericLowerCase | Get-Random
        $suffix.Append($value) | Out-Null
    }

    $suffix.ToString()
}
