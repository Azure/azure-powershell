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

using System.Collections.Generic;

namespace Microsoft.Azure.PowerShell.Tools.Validator
{
    /// <summary>The result of one Test-AzScript call: the same document as its JSON output, with PascalCase names.</summary>
    public sealed class ValidationResult
    {
        /// <summary>The JSON schema version, "1.0".</summary>
        public string SchemaVersion { get; internal set; } = "1.0";

        /// <summary>invalid, unchecked or valid: invalid wins, then unchecked; unchecked when nothing was checked.</summary>
        public string Status { get; internal set; }

        /// <summary>True only when Status is valid.</summary>
        public bool IsValid { get; internal set; }

        /// <summary>Counts of results by status.</summary>
        public ValidationSummary Summary { get; internal set; }

        /// <summary>One result per Az command (and per parse error or unchecked construct), in source order.</summary>
        public IReadOnlyList<CommandResult> Results { get; internal set; }

        /// <summary>Input-level findings, such as ignored commands or syntax that Windows PowerShell 5.1 lacks.</summary>
        public IReadOnlyList<Finding> Notes { get; internal set; }

        /// <summary>The PowerShell, validator, data and module versions used.</summary>
        public ValidationVersions Versions { get; internal set; }
    }

    /// <summary>Counts of results by status.</summary>
    public sealed class ValidationSummary
    {
        /// <summary>The number of results.</summary>
        public int Commands { get; internal set; }

        /// <summary>Results that are valid.</summary>
        public int Valid { get; internal set; }

        /// <summary>Results that are invalid.</summary>
        public int Invalid { get; internal set; }

        /// <summary>Results that could not be checked.</summary>
        public int Unchecked { get; internal set; }
    }

    /// <summary>The verdict for one command, parse error or unchecked construct.</summary>
    public sealed class CommandResult
    {
        /// <summary>The input this result belongs to (0-based).</summary>
        public int Index { get; internal set; }

        /// <summary>1-based line in the input.</summary>
        public int Line { get; internal set; }

        /// <summary>1-based column in the input.</summary>
        public int Column { get; internal set; }

        /// <summary>valid, invalid or unchecked.</summary>
        public string Status { get; internal set; }

        /// <summary>The command name as written (none for parse errors).</summary>
        public string CommandName { get; internal set; }

        /// <summary>The module the command belongs to.</summary>
        public string Source { get; internal set; }

        /// <summary>A module outside the Az rollup that isn't installed and is needed for this command.</summary>
        public string RequiresModule { get; internal set; }

        /// <summary>The parameters used, by their canonical names, in the order written.</summary>
        public IReadOnlyList<string> Parameters { get; internal set; } = new List<string>();

        /// <summary>Why the command could not be checked (unchecked results only).</summary>
        public Finding Reason { get; internal set; }

        /// <summary>Errors: what makes the command invalid.</summary>
        public IReadOnlyList<Finding> Errors { get; internal set; } = new List<Finding>();

        /// <summary>Warnings: the command runs, but probably not as meant.</summary>
        public IReadOnlyList<Finding> Warnings { get; internal set; } = new List<Finding>();

        /// <summary>Information that doesn't affect the status.</summary>
        public IReadOnlyList<Finding> Info { get; internal set; } = new List<Finding>();

        /// <summary>Parameter values that are placeholders: valid, and not checked.</summary>
        public IReadOnlyList<Placeholder> Placeholders { get; internal set; } = new List<Placeholder>();
    }

    /// <summary>An error, warning, informational finding, reason or note. Never contains values from the script.</summary>
    public sealed class Finding
    {
        /// <summary>The code, for example NamedParameterNotFound.</summary>
        public string Code { get; internal set; }

        /// <summary>A short message built from names only.</summary>
        public string Message { get; internal set; }

        /// <summary>For ParseError: PowerShell's parser error ID.</summary>
        public string ErrorId { get; internal set; }

        /// <summary>The parameter a value error is about.</summary>
        public string Parameter { get; internal set; }

        /// <summary>The parameters a finding is about.</summary>
        public IReadOnlyList<string> Parameters { get; internal set; }

        /// <summary>Up to three suggested names.</summary>
        public IReadOnlyList<string> Suggestions { get; internal set; }

        /// <summary>The values a parameter accepts (at most 30, then "...").</summary>
        public IReadOnlyList<string> AllowedValues { get; internal set; }

        /// <summary>The smallest value a parameter accepts.</summary>
        public string Minimum { get; internal set; }

        /// <summary>The largest value a parameter accepts.</summary>
        public string Maximum { get; internal set; }

        /// <summary>1-based line, when the finding has its own position.</summary>
        public int? Line { get; internal set; }

        /// <summary>1-based column, when the finding has its own position.</summary>
        public int? Column { get; internal set; }

        /// <summary>For PowerShell7Syntax: the construct, for example ??.</summary>
        public string Construct { get; internal set; }

        /// <summary>A count: commands ignored (IgnoredCommands), types not checked (TypeNotChecked), or parse errors on the line when there are several (ParseError).</summary>
        public int? Count { get; internal set; }

        /// <summary>For notes: the input the note belongs to.</summary>
        public int? Index { get; internal set; }
    }

    /// <summary>A parameter whose value is a placeholder.</summary>
    public sealed class Placeholder
    {
        /// <summary>The parameter, with a leading '-'.</summary>
        public string Parameter { get; internal set; }

        /// <summary>The placeholder: a quoted &lt;...&gt; or a variable as written, or a fixed form such as $(...).</summary>
        public string Value { get; internal set; }
    }

    /// <summary>Versions used for the check.</summary>
    public sealed class ValidationVersions
    {
        /// <summary>The PowerShell version running the check.</summary>
        public string PowerShell { get; internal set; }

        /// <summary>The Az.Tools.Validator version.</summary>
        public string Validator { get; internal set; }

        /// <summary>The Az releases the embedded metadata covers.</summary>
        public IReadOnlyList<string> Data { get; internal set; }

        /// <summary>What was checked against (-AzVersion): installed, latest, or the Az release asked for.</summary>
        public string Target { get; internal set; }

        /// <summary>The Az release checked against, for latest or a release; null for installed.</summary>
        public string Release { get; internal set; }

        /// <summary>Per module used: the installed version (when installed modules were looked at) and the metadata version checked against.</summary>
        public IReadOnlyDictionary<string, ModuleVersions> Modules { get; internal set; }
    }

    /// <summary>Installed and checked versions of one module.</summary>
    public sealed class ModuleVersions
    {
        /// <summary>The highest version installed on PSModulePath, or null if it isn't installed or a release was the target.</summary>
        public string Installed { get; internal set; }

        /// <summary>The metadata version the commands were checked against.</summary>
        public string Checked { get; internal set; }
    }
}
