param()
if ($env:AzPSAutorestTestPlaybackMode) {
    $loadEnvPath = Join-Path (Join-Path $PSScriptRoot '..') (Join-Path 'test' 'loadEnv.ps1')
    . ($loadEnvPath)
    return $env.SubscriptionId
}
return (Get-AzContext).Subscription.Id