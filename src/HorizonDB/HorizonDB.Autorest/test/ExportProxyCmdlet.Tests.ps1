Describe 'HorizonDbProxyExport' {
    BeforeAll {
        $script:exportModuleRoot = Split-Path -Parent $PSScriptRoot
        $script:exportAssembly = Join-Path $script:exportModuleRoot 'bin\Az.HorizonDB.private.dll'
        $script:exportManifest = Import-PowerShellDataFile (Join-Path $script:exportModuleRoot 'Az.HorizonDB.psd1')
        Import-Module $script:exportAssembly -ErrorAction Stop

        Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Threading;

public sealed class HorizonDbProxyReader : IDisposable
{
    private readonly FileSystemWatcher watcher;
    private readonly ManualResetEventSlim ready = new ManualResetEventSlim();
    private readonly ManualResetEventSlim release = new ManualResetEventSlim();
    private readonly ManualResetEventSlim finished = new ManualResetEventSlim();
    public long Length { get; private set; }
    public Exception Error { get; private set; }

    public HorizonDbProxyReader(string directory)
    {
        watcher = new FileSystemWatcher(directory, "ProxyCmdletDefinitions.ps1");
        watcher.Created += ReadCreatedFile;
        watcher.EnableRaisingEvents = true;
    }

    private void ReadCreatedFile(object sender, FileSystemEventArgs args)
    {
        try
        {
            for (int attempt = 0; attempt < 5000 && !release.IsSet; attempt++)
            {
                try
                {
                    using (var reader = new FileStream(args.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        Length = reader.Length;
                        ready.Set();
                        release.Wait();
                    }
                    return;
                }
                catch (IOException error)
                {
                    int errorCode = error.HResult & 0xffff;
                    if (errorCode != 32 && errorCode != 33)
                    {
                        throw;
                    }
                    Thread.Sleep(1);
                }
            }
            Error = new TimeoutException("The generated proxy file could not be read.");
            ready.Set();
        }
        catch (Exception error)
        {
            Error = error;
            ready.Set();
        }
        finally
        {
            finished.Set();
        }
    }

    public bool WaitForRead()
    {
        return ready.Wait(10000);
    }

    public void Dispose()
    {
        release.Set();
        watcher.Dispose();
        if (ready.IsSet && !finished.Wait(10000))
        {
            throw new TimeoutException("The proxy reader did not release its file handle.");
        }
    }
}
'@
    }

    It 'Writes complete definitions when a Windows file watcher reads newly created exports' -Skip:([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
        $exports = Join-Path $TestDrive 'exports'
        $internal = Join-Path $TestDrive 'internal'
        $null = New-Item -ItemType Directory -Path $exports, $internal
        $reader = [HorizonDbProxyReader]::new($exports)

        try {
            Export-ProxyCmdlet -ModuleName 'Az.HorizonDB' -ModulePath $script:exportAssembly -ExportsFolder $exports -InternalFolder $internal -ExamplesFolder (Join-Path $script:exportModuleRoot 'examples') -ExcludeDocs -ErrorAction Stop

            $reader.WaitForRead() | Should -BeTrue
            $reader.Error | Should -BeNullOrEmpty
            $definitions = Join-Path $exports 'ProxyCmdletDefinitions.ps1'
            $reader.Length | Should -Be (Get-Item -LiteralPath $definitions).Length

            $tokens = $null
            $parseErrors = $null
            $ast = [System.Management.Automation.Language.Parser]::ParseFile($definitions, [ref]$tokens, [ref]$parseErrors)
            $parseErrors | Should -BeNullOrEmpty
            $names = @($ast.EndBlock.Statements | Where-Object { $_ -is [System.Management.Automation.Language.FunctionDefinitionAst] } | ForEach-Object Name)
            Compare-Object @($script:exportManifest.FunctionsToExport | Sort-Object) @($names | Sort-Object) | Should -BeNullOrEmpty
        }
        finally {
            $reader.Dispose()
        }
    }
}
