function RandomString([bool]$allChars, [int32]$len) {
    if ($allChars) {
        return -join ((33..126) | Get-Random -Count $len | % {[char]$_})
    } else {
        return -join ((48..57) + (97..122) | Get-Random -Count $len | % {[char]$_})
    }
}
function Start-TestSleep {
    [CmdletBinding(DefaultParameterSetName = 'SleepBySeconds')]
    param(
        [parameter(Mandatory = $true, Position = 0, ParameterSetName = 'SleepBySeconds')]
        [ValidateRange(0.0, 2147483.0)]
        [double] $Seconds,

        [parameter(Mandatory = $true, ParameterSetName = 'SleepByMilliseconds')]
        [ValidateRange('NonNegative')]
        [Alias('ms')]
        [int] $Milliseconds
    )

    if ($TestMode -ne 'playback') {
        switch ($PSCmdlet.ParameterSetName) {
            'SleepBySeconds' {
                Start-Sleep -Seconds $Seconds
            }
            'SleepByMilliseconds' {
                Start-Sleep -Milliseconds $Milliseconds
            }
        }
    }
}

$env = @{}
function New-DnsTestPolicyTokenObserver {
    param([hashtable]$Observation)
    {
        param($request, $eventListener, $next)
        if ($request.Method.Method -in 'POST', 'PUT', 'PATCH', 'DELETE') {
            $header = 'x-ms-policy-external-evaluations'
            if (-not $request.Headers.Contains($header)) {
                throw 'The tested write has no Change Safety policy header.'
            }
            foreach ($value in $request.Headers.GetValues($header)) {
                if ([string]::IsNullOrWhiteSpace($value) -or $value -eq '[Filtered]') {
                    throw 'The tested write has an empty or filtered Change Safety policy header.'
                }
            }
            $Observation.Writes++
        }
        $next.SendAsync($request, $eventListener)
    }.GetNewClosure()
}

function Protect-DnsTestPollingUrl {
    param([string]$Url)
    $uri = $null
    if (-not [uri]::TryCreate($Url, [UriKind]::Absolute, [ref]$uri)) {
        throw 'A recording contains an invalid request or polling URL.'
    }
    if ($uri.AbsolutePath -notmatch '(?i)/providers/Microsoft\.Network/dnsOperation(?:Statuses|Results)/[^/]+$' -or -not $uri.Query) {
        return $Url
    }
    $queryStart = $Url.IndexOf('?')
    $fragmentStart = $Url.IndexOf('#', $queryStart)
    if ($fragmentStart -lt 0) { $fragmentStart = $Url.Length }
    $query = $Url.Substring($queryStart, $fragmentStart - $queryStart)
    $query = [regex]::Replace($query, '(?i)([?&][tcsh]=)[^&#]*', '${1}Sanitized')
    $Url.Substring(0, $queryStart) + $query + $Url.Substring($fragmentStart)
}

function Protect-DnsTestRecording {
    param([string]$Content)
    # Preserve case-sensitive recorder lookup keys on both Core and Desktop.
    Add-Type -AssemblyName System.Runtime.Serialization
    $reader = [System.Runtime.Serialization.Json.JsonReaderWriterFactory]::CreateJsonReader(
        [System.Text.Encoding]::UTF8.GetBytes($Content), [System.Xml.XmlDictionaryReaderQuotas]::Max)
    $recording = New-Object System.Xml.XmlDocument
    try {
        $recording.Load($reader)
    } finally {
        $reader.Dispose()
    }
    if ($recording.DocumentElement.GetAttribute('type') -ne 'object') {
        throw 'A recording must contain a JSON object of request lookup keys; no files were changed.'
    }
    $keys = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $changed = $false
    foreach ($entry in $recording.DocumentElement.ChildNodes) {
        $key = if ($entry.HasAttribute('item')) { $entry.GetAttribute('item') } else { $entry.LocalName }
        $newKey = $key
        $requestUri = $entry.SelectSingleNode('Request/RequestUri')
        if (-not $requestUri -or -not $requestUri.InnerText) {
            throw 'A recording entry has no request URL; no files were changed.'
        }
        $url = $requestUri.InnerText
        $newUrl = Protect-DnsTestPollingUrl $url
        if ($newUrl -cne $url) {
            # Lookup URLs use Uri.ToString(), while RequestUri stores AbsoluteUri.
            $keyUrl = if ($key.Contains($url)) { $url } else { ([uri]$url).ToString() }
            if (-not $key.Contains($keyUrl) -or -not $entry.HasAttribute('item')) {
                throw 'A recording lookup key does not contain its request URL; no files were changed.'
            }
            $newKey = $key.Replace($keyUrl, (Protect-DnsTestPollingUrl $keyUrl))
            $entry.SetAttribute('item', $newKey)
            $requestUri.InnerText = $newUrl
            $changed = $true
        }
        foreach ($header in $entry.SelectNodes('Response/Headers/*')) {
            $name = if ($header.HasAttribute('item')) { $header.GetAttribute('item') } else { $header.LocalName }
            if ($name -notin 'Azure-AsyncOperation', 'Location') { continue }
            $values = if ($header.GetAttribute('type') -eq 'array') { $header.ChildNodes } else { $header }
            foreach ($value in $values) {
                $newUrl = Protect-DnsTestPollingUrl $value.InnerText
                if ($newUrl -cne $value.InnerText) {
                    $value.InnerText = $newUrl
                    $changed = $true
                }
            }
        }
        if (-not $keys.Add($newKey)) {
            throw 'Polling URL sanitization would create duplicate recording lookup keys; no files were changed.'
        }
    }
    if (-not $changed) { return $Content }
    $stream = [System.IO.MemoryStream]::new()
    try {
        $writer = [System.Runtime.Serialization.Json.JsonReaderWriterFactory]::CreateJsonWriter(
            $stream, [System.Text.Encoding]::UTF8, $false, $true, '  ')
        try {
            $recording.WriteTo($writer)
            $writer.Flush()
            [System.Text.Encoding]::UTF8.GetString($stream.ToArray())
        } finally {
            $writer.Dispose()
        }
    } finally {
        $stream.Dispose()
    }
}

function Complete-DnsTestRecording {
    param([string]$Path)
    if ($TestMode -ne 'record') { return }
    $content = [System.IO.File]::ReadAllText($Path)
    $protected = Protect-DnsTestRecording $content
    $temporaryPath = "$Path.tmp"
    [System.IO.File]::WriteAllText($temporaryPath, $protected, [System.Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $temporaryPath -Destination $Path -Force -ErrorAction Stop
}

if ($UsePreviousConfigForRecord) {
    $previousEnv = Get-Content (Join-Path $PSScriptRoot 'env.json') | ConvertFrom-Json
    $previousEnv.psobject.properties | Foreach-Object { $env[$_.Name] = $_.Value }
}
# Add script method called AddWithCache to $env, when useCache is set true, it will try to get the value from the $env first.
# example: $val = $env.AddWithCache('key', $val, $true)
$env | Add-Member -Type ScriptMethod -Value { param( [string]$key, [object]$val, [bool]$useCache) if ($this.Contains($key) -and $useCache) { return $this[$key] } else { $this[$key] = $val; return $val } } -Name 'AddWithCache'
function setupEnv() {
    # Preload subscriptionId and tenant from context, which will be used in test
    # as default. You could change them if needed.
    $env.SubscriptionId = (Get-AzContext).Subscription.Id
    $env.Tenant = (Get-AzContext).Tenant.Id

    # Setup zone, location, resource group
    $env.ResourceGroup = 'dnssecrg'
    $env.Location = 'global'
    $env.ZoneName1 = 'dnstestpowershellsdk1.com'
    $env.ZoneName2 = 'dnstestpowershellsdk2.com'
    $env.ZoneName3 = 'dnstestpowershellsdk3.com'

    Import-Module Az.Dns
    New-AzDnsZone -ResourceGroupName $env.ResourceGroup -Name $env.ZoneName1
    New-AzDnsZone -ResourceGroupName $env.ResourceGroup -Name $env.ZoneName2
    New-AzDnsZone -ResourceGroupName $env.ResourceGroup -Name $env.ZoneName3

    # For any resources you created for test, you should add it to $env here.
    $envFile = 'env.json'
    if ($TestMode -eq 'live') {
        $envFile = 'localEnv.json'
    }
    set-content -Path (Join-Path $PSScriptRoot $envFile) -Value (ConvertTo-Json $env)
}
function cleanupEnv() {
    # Clean resources you create for testing
    Import-Module Az.Dns
    Remove-AzDnsZone -ResourceGroupName $env.ResourceGroup -Name $env.ZoneName1 -Confirm:$false
    Remove-AzDnsZone -ResourceGroupName $env.ResourceGroup -Name $env.ZoneName2 -Confirm:$false
    Remove-AzDnsZone -ResourceGroupName $env.ResourceGroup -Name $env.ZoneName3 -Confirm:$false
}
