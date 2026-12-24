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
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Output
{
    /// <summary>
    /// Writes the result as the az validate document (schemaVersion 1.0): fixed field order, optional fields omitted
    /// when empty, errors and warnings always present, compact, deterministic, and '&lt;' and '&gt;' not escaped.
    /// </summary>
    internal static class ResultWriter
    {
        private static readonly JsonWriterOptions s_options = new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static byte[] ToUtf8(ValidationResult result)
        {
            using var ms = new MemoryStream();
            using (var w = new Utf8JsonWriter(ms, s_options))
            {
                w.WriteStartObject();
                w.WriteString("schemaVersion", result.SchemaVersion);
                w.WriteString("status", result.Status);
                w.WriteBoolean("isValid", result.IsValid);
                w.WriteStartObject("summary");
                w.WriteNumber("commands", result.Summary.Commands);
                w.WriteNumber("valid", result.Summary.Valid);
                w.WriteNumber("invalid", result.Summary.Invalid);
                w.WriteNumber("unchecked", result.Summary.Unchecked);
                w.WriteEndObject();
                w.WriteStartArray("results");
                foreach (var r in result.Results)
                {
                    WriteResult(w, r);
                }

                w.WriteEndArray();
                if (result.Notes.Count > 0)
                {
                    w.WriteStartArray("notes");
                    foreach (var n in result.Notes)
                    {
                        WriteFinding(w, n);
                    }

                    w.WriteEndArray();
                }

                var v = result.Versions;
                w.WriteStartObject("versions");
                w.WriteString("powerShell", v.PowerShell);
                w.WriteString("validator", v.Validator);
                WriteStrings(w, "data", v.Data);
                w.WriteString("target", v.Target);
                if (v.Release != null)
                {
                    w.WriteString("release", v.Release);
                }

                if (v.Modules != null && v.Modules.Count > 0)
                {
                    w.WriteStartObject("modules");
                    foreach (var m in v.Modules)
                    {
                        w.WriteStartObject(m.Key);
                        if (m.Value.Installed != null)
                        {
                            w.WriteString("installed", m.Value.Installed);
                        }

                        w.WriteString("checked", m.Value.Checked);
                        w.WriteEndObject();
                    }

                    w.WriteEndObject();
                }

                w.WriteEndObject();
                w.WriteEndObject();
            }

            return ms.ToArray();
        }

        private static void WriteResult(Utf8JsonWriter w, CommandResult r)
        {
            w.WriteStartObject();
            w.WriteNumber("index", r.Index);
            w.WriteNumber("line", r.Line);
            w.WriteNumber("column", r.Column);
            w.WriteString("status", r.Status);
            if (r.CommandName != null)
            {
                w.WriteString("commandName", r.CommandName);
            }

            if (r.Source != null)
            {
                w.WriteString("source", r.Source);
            }

            if (r.RequiresModule != null)
            {
                w.WriteString("requiresModule", r.RequiresModule);
            }

            if (r.Parameters.Count > 0)
            {
                WriteStrings(w, "parameters", r.Parameters);
            }

            if (r.Reason != null)
            {
                w.WritePropertyName("reason");
                WriteFinding(w, r.Reason);
            }

            WriteFindings(w, "errors", r.Errors, always: true);
            WriteFindings(w, "warnings", r.Warnings, always: true);
            WriteFindings(w, "info", r.Info, always: false);
            if (r.Placeholders.Count > 0)
            {
                w.WriteStartArray("placeholders");
                foreach (var p in r.Placeholders)
                {
                    w.WriteStartObject();
                    w.WriteString("parameter", p.Parameter);
                    w.WriteString("placeholder", p.Value);
                    w.WriteEndObject();
                }

                w.WriteEndArray();
            }

            w.WriteEndObject();
        }

        private static void WriteFindings(Utf8JsonWriter w, string name, IReadOnlyList<Finding> findings, bool always)
        {
            if (!always && findings.Count == 0)
            {
                return;
            }

            w.WriteStartArray(name);
            foreach (var f in findings)
            {
                WriteFinding(w, f);
            }

            w.WriteEndArray();
        }

        private static void WriteFinding(Utf8JsonWriter w, Finding f)
        {
            w.WriteStartObject();
            w.WriteString("code", f.Code);
            w.WriteString("message", f.Message);
            if (f.ErrorId != null)
            {
                w.WriteString("errorId", f.ErrorId);
            }

            if (f.Parameter != null)
            {
                w.WriteString("parameter", f.Parameter);
            }

            if (f.Parameters != null && f.Parameters.Count > 0)
            {
                WriteStrings(w, "parameters", f.Parameters);
            }

            if (f.Suggestions != null && f.Suggestions.Count > 0)
            {
                WriteStrings(w, "suggestions", f.Suggestions);
            }

            if (f.AllowedValues != null && f.AllowedValues.Count > 0)
            {
                WriteStrings(w, "allowedValues", f.AllowedValues);
            }

            if (f.Minimum != null)
            {
                w.WriteString("minimum", f.Minimum);
            }

            if (f.Maximum != null)
            {
                w.WriteString("maximum", f.Maximum);
            }

            if (f.Line.HasValue)
            {
                w.WriteNumber("line", f.Line.Value);
            }

            if (f.Column.HasValue)
            {
                w.WriteNumber("column", f.Column.Value);
            }

            if (f.Construct != null)
            {
                w.WriteString("construct", f.Construct);
            }

            if (f.Count.HasValue)
            {
                w.WriteNumber("count", f.Count.Value);
            }

            if (f.Index.HasValue)
            {
                w.WriteNumber("index", f.Index.Value);
            }

            w.WriteEndObject();
        }

        private static void WriteStrings(Utf8JsonWriter w, string name, IReadOnlyList<string> values)
        {
            w.WriteStartArray(name);
            foreach (var s in values ?? new List<string>())
            {
                w.WriteStringValue(s);
            }

            w.WriteEndArray();
        }
    }
}
