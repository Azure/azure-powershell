# Copyright Microsoft Corporation. Licensed under the Apache License, Version 2.0.
if ($TestName -and $TestName -notcontains 'Dns recording sanitization') { return }

Describe 'Dns recording sanitization' {
    BeforeEach {
        . (Join-Path $PSScriptRoot 'utils.ps1')
        $url = 'https://example.invalid/subscriptions/test/providers/Microsoft.Network/dnsOperationStatuses/Op%20A?api-version=2023-07-01-preview&t=token&c=certificate&s=signature&h=hash'
        $keyUrl = ([uri]$url).ToString()
        $safeUrl = $url -replace '(?<=[?&][tcsh]=)[^&]*', 'Sanitized'
        $content = @'
{
  "GET KEYURL+1": {
    "Request": {"RequestUri": "URL"},
    "Response": {
      "Headers": {"Azure-AsyncOperation": ["URL"], "Location": "URL"},
      "Content": "escaped \"quote\" and https://example.invalid/resource?t=keep"
    }
  }
}
'@.Replace('KEYURL', $keyUrl).Replace('URL', $url)
        $recordingPath = Join-Path $TestDrive 'Remove-AzDnsDnssecConfig.Recording.json'
        [IO.File]::WriteAllText($recordingPath, $content)
    }

    It 'sanitizes lookup keys, request URIs and both polling headers' -TestCases @(
        @{ Encoded = $false; Escaped = $false }
        @{ Encoded = $true; Escaped = $false }
        @{ Encoded = $false; Escaped = $true }
    ) {
        param($Encoded, $Escaped)
        $candidate = if ($Encoded) { $content.Replace($keyUrl, $url) } else { $content }
        if ($Escaped) { $candidate = $candidate.Replace('&', '\u0026').Replace('?', '\u003f') }
        $result = Protect-DnsTestRecording $candidate | ConvertFrom-Json
        $entry = @($result.PSObject.Properties)[0]
        $expectedKeyUrl = if ($Encoded) { $safeUrl } else { ([uri]$safeUrl).ToString() }
        $entry.Name | Should -BeExactly "GET $expectedKeyUrl+1"
        $entry.Value.Request.RequestUri | Should -BeExactly $safeUrl
        $entry.Value.Response.Headers.'Azure-AsyncOperation'[0] | Should -BeExactly $safeUrl
        $entry.Value.Response.Headers.Location | Should -BeExactly $safeUrl
        $entry.Value.Response.Content | Should -BeExactly 'escaped "quote" and https://example.invalid/resource?t=keep'
    }

    It 'handles result paths, mixed-case fields and fragments without changing the API version' {
        $candidate = $url.Replace('dnsOperationStatuses', 'dnsOperationResults').Replace('&t=', '&T=') + '#fragment'
        $expected = $safeUrl.Replace('dnsOperationStatuses', 'dnsOperationResults').Replace('&t=', '&T=') + '#fragment'
        Protect-DnsTestPollingUrl $candidate | Should -BeExactly $expected
    }

    It 'preserves lookup keys that differ only by case' {
        $second = $content.Replace('Op%20A', 'Op%20a').Replace('Op A', 'Op a')
        $combined = $content.TrimEnd().TrimEnd('}') + ',' + $second.TrimStart().Substring(1)
        $result = Protect-DnsTestRecording $combined
        $keys = @([regex]::Matches($result, '"(?:\\.|[^"\\])*"(?=\s*:)') |
            ForEach-Object { ConvertFrom-Json -InputObject $_.Value } |
            Where-Object { $_.StartsWith('GET ') })
        $keys.Count | Should -Be 2
        $keys | Should -Contain ("GET " + ([uri]$safeUrl).ToString() + '+1')
        $keys | Should -Contain ("GET " + ([uri]$safeUrl).ToString().Replace('Op A', 'Op a') + '+1')
    }

    It 'rejects collisions without replacing the original recording' {
        $second = $content.Replace('t=token', 't=other')
        $collision = $content.TrimEnd().TrimEnd('}') + ',' + $second.TrimStart().Substring(1)
        [IO.File]::WriteAllText($recordingPath, $collision)
        $TestMode = 'record'
        { Complete-DnsTestRecording -Path $recordingPath } | Should -Throw 'duplicate recording lookup keys'
        [IO.File]::ReadAllText($recordingPath) | Should -BeExactly $collision
        Test-Path "$recordingPath.tmp" | Should -Be $false
    }

    It 'preserves unrelated paths and already sanitized recordings' {
        $other = $content.Replace('dnsOperationStatuses', 'dnsZones')
        Protect-DnsTestRecording $other | Should -BeExactly $other
        $safe = Protect-DnsTestRecording $content
        Protect-DnsTestRecording $safe | Should -BeExactly $safe
    }

    It 'rejects malformed or mismatched recordings without changing the file' -TestCases @(
        @{ Candidate = '{"entry":' }
        @{ Candidate = '[]' }
        @{ Candidate = '{"GET missing": {"Request": {"RequestUri": "URL"}}}' }
    ) {
        param($Candidate)
        $Candidate = $Candidate.Replace('URL', $url)
        [IO.File]::WriteAllText($recordingPath, $Candidate)
        $TestMode = 'record'
        { Complete-DnsTestRecording -Path $recordingPath } | Should -Throw
        [IO.File]::ReadAllText($recordingPath) | Should -BeExactly $Candidate
        Test-Path "$recordingPath.tmp" | Should -Be $false
    }

    It 'only rewrites a completed Record file' {
        foreach ($mode in 'playback', 'live') {
            $TestMode = $mode
            Complete-DnsTestRecording -Path $recordingPath
            [IO.File]::ReadAllText($recordingPath) | Should -BeExactly $content
        }
        $TestMode = 'record'
        Complete-DnsTestRecording -Path $recordingPath
        $result = [IO.File]::ReadAllText($recordingPath) | ConvertFrom-Json
        @($result.PSObject.Properties)[0].Value.Request.RequestUri | Should -BeExactly $safeUrl
        Test-Path "$recordingPath.tmp" | Should -Be $false
    }
}
