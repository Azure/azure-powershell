// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Text;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Output;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;

namespace Microsoft.Azure.PowerShell.Tools.Validator
{
    /// <summary>
    /// Checks Azure PowerShell scripts without running them: parse errors, unknown cmdlets and parameters, parameter
    /// sets, mandatory parameters and literal values, against metadata for the Az modules. One result per call.
    /// </summary>
    [Cmdlet(VerbsDiagnostic.Test, "AzScript", DefaultParameterSetName = ScriptSet)]
    [OutputType(typeof(ValidationResult), typeof(string))]
    public sealed class TestAzScriptCommand : PSCmdlet
    {
        private const string ScriptSet = "Script";
        private const string PathSet = "Path";
        private const string LiteralPathSet = "LiteralPath";
        private readonly List<ScriptInput> _inputs = new List<ScriptInput>();

        /// <summary>Script text. Each string is one input.</summary>
        [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true, ParameterSetName = ScriptSet)]
        [AllowEmptyString]
        public string[] Script { get; set; }

        /// <summary>Script files; wildcards are allowed. Each file is one input.</summary>
        [Parameter(Mandatory = true, ParameterSetName = PathSet)]
        [SupportsWildcards]
        [ValidateNotNullOrEmpty]
        public string[] Path { get; set; }

        /// <summary>Script files, used exactly as given. Each file is one input.</summary>
        [Parameter(Mandatory = true, ValueFromPipelineByPropertyName = true, ParameterSetName = LiteralPathSet)]
        [Alias("PSPath")]
        [ValidateNotNullOrEmpty]
        public string[] LiteralPath { get; set; }

        /// <summary>Returns the result as a JSON string.</summary>
        [Parameter]
        public SwitchParameter AsJson { get; set; }

        /// <summary>Writes the JSON result to this file (UTF-8 without BOM) and returns nothing unless -PassThru.</summary>
        [Parameter]
        [ValidateNotNullOrEmpty]
        public string OutFile { get; set; }

        /// <summary>With -OutFile, also returns the result.</summary>
        [Parameter]
        public SwitchParameter PassThru { get; set; }

        /// <summary>
        /// What to check against: Installed (the default; the installed Az modules, else the newest metadata), Latest
        /// (the newest Az release in the metadata), or an Az release such as 17.0.0.
        /// </summary>
        [Parameter]
        [ArgumentCompletions("Installed", "Latest")]
        [ValidatePattern(@"^(?:Installed|Latest|[0-9]{1,9}\.[0-9]{1,9}\.[0-9]{1,9})\z", ErrorMessage = "'{0}' isn't Installed, Latest or an Az release such as 17.0.0.")]
        public string AzVersion { get; set; } = "Installed";

        /// <inheritdoc/>
        protected override void ProcessRecord()
        {
            switch (ParameterSetName)
            {
                case ScriptSet:
                    foreach (string s in Script ?? Array.Empty<string>())
                    {
                        _inputs.Add(new ScriptInput { Text = s ?? string.Empty });
                    }

                    break;
                case PathSet:
                    foreach (string p in Path)
                    {
                        Collection<string> resolved;
                        ProviderInfo provider;
                        try
                        {
                            resolved = GetResolvedProviderPathFromPSPath(p, out provider);
                        }
                        catch (ItemNotFoundException e)
                        {
                            ThrowTerminatingError(new ErrorRecord(e, "PathNotFound", ErrorCategory.ObjectNotFound, p));
                            return;
                        }

                        RequireFileSystem(provider, p);
                        foreach (string file in resolved.OrderBy(x => x, StringComparer.Ordinal))
                        {
                            AddFile(file);
                        }
                    }

                    break;
                case LiteralPathSet:
                    foreach (string p in LiteralPath)
                    {
                        string file = SessionState.Path.GetUnresolvedProviderPathFromPSPath(p, out ProviderInfo provider, out _);
                        RequireFileSystem(provider, p);
                        AddFile(file);
                    }

                    break;
            }
        }

        /// <inheritdoc/>
        protected override void EndProcessing()
        {
            ValidationResult result;
            try
            {
                result = Engine.Check(_inputs, Environment.GetEnvironmentVariable("PSModulePath"), PowerShellVersion(), azVersion: AzVersion);
            }
            catch (InvalidDataException e)
            {
                ThrowTerminatingError(new ErrorRecord(e, "ValidatorDataCorrupt", ErrorCategory.InvalidData, null));
                return;
            }

            byte[] json = AsJson.IsPresent || OutFile != null ? ResultWriter.ToUtf8(result) : null;
            if (OutFile != null)
            {
                string target = SessionState.Path.GetUnresolvedProviderPathFromPSPath(OutFile, out ProviderInfo provider, out _);
                RequireFileSystem(provider, OutFile);
                try
                {
                    FileGate.WriteAtomically(target, json);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException || e is ArgumentException || e is NotSupportedException)
                {
                    ThrowTerminatingError(new ErrorRecord(e, "OutFileWriteFailed", ErrorCategory.WriteError, OutFile));
                    return;
                }

                if (!PassThru.IsPresent)
                {
                    return;
                }
            }

            if (AsJson.IsPresent)
            {
                WriteObject(new UTF8Encoding(false).GetString(json));
            }
            else
            {
                WriteObject(result);
            }
        }

        private void AddFile(string file)
        {
            byte[] bytes;
            try
            {
                if (!FileGate.FileExists(file))
                {
                    throw new FileNotFoundException("The input file doesn't exist.", file);
                }

                bytes = FileGate.ReadAllBytes(file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                ThrowTerminatingError(new ErrorRecord(e, "InputNotReadable", ErrorCategory.ReadError, file));
                return;
            }

            string text = InputDecoder.Decode(bytes, out bool invalid);
            _inputs.Add(new ScriptInput { Text = text, InvalidUtf8 = invalid });
        }

        private void RequireFileSystem(ProviderInfo provider, string path)
        {
            if (provider == null || !provider.Name.Equals("FileSystem", StringComparison.OrdinalIgnoreCase))
            {
                ThrowTerminatingError(new ErrorRecord(
                    new ArgumentException("The path must be a file system path."),
                    "NotFileSystemPath",
                    ErrorCategory.InvalidArgument,
                    path));
            }
        }

        private string PowerShellVersion()
        {
            return SessionState.PSVariable.GetValue("PSVersionTable") is Hashtable table && table["PSVersion"] != null
                ? table["PSVersion"].ToString()
                : string.Empty;
        }
    }
}
