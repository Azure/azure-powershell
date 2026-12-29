// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Management.Automation;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models;
using Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime;
using Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PowerShell;
using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;
using CmdletEvents = Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Events;

namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Cmdlets
{
    // Managed-identity GET+PUT generation omits JSON variants. Keep their original PATCH semantics.
    public abstract class UpdateAzFileShareJson : PSCmdlet, IEventListener, IContext
    {
        private string correlationId = Guid.NewGuid().ToString();
        private string processRecordId;
        private InvocationInfo invocationInformation;
        private CancellationTokenSource operationCancellation;

        [Parameter(Mandatory = true, HelpMessage = "The name of the resource group.")]
        [Category(ParameterCategory.Path)]
        public string ResourceGroupName { get; set; }

        [Parameter(Mandatory = true, HelpMessage = "The resource name of the file share.")]
        [Category(ParameterCategory.Path)]
        public string ResourceName { get; set; }

        [Parameter(Mandatory = true, HelpMessage = "The ID of the target subscription.")]
        [DefaultInfo(Script = "(Get-AzContext).Subscription.Id")]
        [Category(ParameterCategory.Path)]
        public string SubscriptionId { get; set; }

        [Parameter(HelpMessage = "Run the command as a job.")]
        [Category(ParameterCategory.Runtime)]
        public SwitchParameter AsJob { get; set; }

        [Parameter(HelpMessage = "Run the command asynchronously.")]
        [Category(ParameterCategory.Runtime)]
        public SwitchParameter NoWait { get; set; }

        [Parameter(DontShow = true, HelpMessage = "Wait for the .NET debugger to attach.")]
        [Category(ParameterCategory.Runtime)]
        public SwitchParameter Break { get; set; }

        [Parameter(HelpMessage = "The DefaultProfile parameter is not functional. Use SubscriptionId to select a subscription.")]
        [ValidateNotNull]
        [Alias("AzureRMContext", "AzureCredential")]
        [Category(ParameterCategory.Azure)]
        public PSObject DefaultProfile { get; set; }

        [Parameter(DontShow = true, HelpMessage = "SendAsync pipeline steps to append.")]
        [ValidateNotNull]
        [Category(ParameterCategory.Runtime)]
        public SendAsyncStep[] HttpPipelineAppend { get; set; }

        [Parameter(DontShow = true, HelpMessage = "SendAsync pipeline steps to prepend.")]
        [ValidateNotNull]
        [Category(ParameterCategory.Runtime)]
        public SendAsyncStep[] HttpPipelinePrepend { get; set; }

        [Parameter(DontShow = true, HelpMessage = "The URI of the proxy server.")]
        [Category(ParameterCategory.Runtime)]
        public Uri Proxy { get; set; }

        [Parameter(DontShow = true, HelpMessage = "Credentials for the proxy server.")]
        [ValidateNotNull]
        [Category(ParameterCategory.Runtime)]
        public PSCredential ProxyCredential { get; set; }

        [Parameter(DontShow = true, HelpMessage = "Use default credentials for the proxy server.")]
        [Category(ParameterCategory.Runtime)]
        public SwitchParameter ProxyUseDefaultCredentials { get; set; }

        public InvocationInfo InvocationInformation
        {
            get => invocationInformation ?? (invocationInformation = MyInvocation);
            set => invocationInformation = value;
        }

        public CancellationTokenSource CancellationTokenSource { get; set; } = new CancellationTokenSource();
        public IDictionary<string, object> ExtensibleParameters { get; } = new Dictionary<string, object>();
        public HttpPipeline Pipeline { get; set; }
        public MicrosoftFileShares Client => Module.Instance.ClientAPI;
        CancellationToken IEventListener.Token => (operationCancellation ?? CancellationTokenSource).Token;
        Action IEventListener.Cancel => (operationCancellation ?? CancellationTokenSource).Cancel;
        protected abstract string ReadJson();

        new protected void WriteObject(object value)
        {
            Module.Instance.SanitizeOutput?.Invoke(value, correlationId);
            base.WriteObject(value);
        }

        new protected void WriteObject(object value, bool enumerateCollection)
        {
            Module.Instance.SanitizeOutput?.Invoke(value, correlationId);
            base.WriteObject(value, enumerateCollection);
        }

        protected override void BeginProcessing()
        {
            var telemetryId = Module.Instance.GetTelemetryId.Invoke();
            if (!string.IsNullOrEmpty(telemetryId) && telemetryId != "internal")
            {
                correlationId = telemetryId;
            }
            Module.Instance.SetProxyConfiguration(Proxy, ProxyCredential, ProxyUseDefaultCredentials);
            if (Break)
            {
                AttachDebugger.Break();
            }
            ((IEventListener)this).Signal(CmdletEvents.CmdletBeginProcessing).GetAwaiter().GetResult();
        }

        protected override void ProcessRecord()
        {
            var listener = (IEventListener)this;
            listener.Signal(CmdletEvents.CmdletProcessRecordStart).GetAwaiter().GetResult();
            processRecordId = Guid.NewGuid().ToString();
            try
            {
                if (!ShouldProcess(ResourceName, "Update file share"))
                {
                    return;
                }
                var json = ReadJson();
                if (AsJob)
                {
                    var clone = (UpdateAzFileShareJson)MemberwiseClone();
                    var job = new AsyncJob(clone, MyInvocation.Line, MyInvocation.MyCommand.Name,
                        CancellationTokenSource.Token, CancellationTokenSource.Cancel);
                    JobRepository.Add(job);
                    job.Monitor(clone.ProcessRecordAsync(json));
                    WriteObject(job);
                }
                else
                {
                    using (var runtime = new AsyncCommandRuntime(this, CancellationTokenSource.Token))
                    {
                        runtime.Wait(ProcessRecordAsync(json), CancellationTokenSource.Token);
                    }
                }
            }
            catch (Exception exception) when (!(exception is PipelineStoppedException))
            {
                listener.Signal(CmdletEvents.CmdletException, exception.Message).GetAwaiter().GetResult();
                WriteError(new ErrorRecord(exception, string.Empty, ErrorCategory.NotSpecified, ResourceName));
            }
            finally
            {
                listener.Signal(CmdletEvents.CmdletProcessRecordEnd).GetAwaiter().GetResult();
            }
        }

        private async Task ProcessRecordAsync(string json)
        {
            using (NoSynchronizationContext)
            {
                var listener = (IEventListener)this;
                // NoWait cancels polling, not the job's completion continuation. Stop-Job still cancels both.
                operationCancellation = CancellationTokenSource.CreateLinkedTokenSource(CancellationTokenSource.Token);
                try
                {
                    await listener.Signal(CmdletEvents.CmdletGetPipeline);
                    Pipeline = Module.Instance.CreatePipeline(InvocationInformation, correlationId, processRecordId,
                        ParameterSetName, ExtensibleParameters);
                    if (HttpPipelinePrepend != null)
                    {
                        Pipeline.Prepend((CommandRuntime as IAsyncCommandRuntimeExtensions)?.Wrap(HttpPipelinePrepend) ?? HttpPipelinePrepend);
                    }
                    if (HttpPipelineAppend != null)
                    {
                        Pipeline.Append((CommandRuntime as IAsyncCommandRuntimeExtensions)?.Wrap(HttpPipelineAppend) ?? HttpPipelineAppend);
                    }
                    await listener.Signal(CmdletEvents.CmdletBeforeAPICall);
                    await Client.FileSharesUpdateViaJsonString(SubscriptionId, ResourceGroupName, ResourceName, json,
                        async (response, body) =>
                        {
                            var result = await body;
                            WriteObject(result, false);
                        },
                        async (response, body) =>
                        {
                            var error = new RestException<IErrorResponse>(response, await body);
                            WriteError(new ErrorRecord(error, error.Code, ErrorCategory.InvalidOperation, ResourceName)
                            {
                                ErrorDetails = new ErrorDetails(error.Message) { RecommendedAction = error.Action }
                            });
                        }, this, Pipeline);
                    await listener.Signal(CmdletEvents.CmdletAfterAPICall, CancellationTokenSource.Token);
                }
                catch (UndeclaredResponseException exception)
                {
                    WriteError(new ErrorRecord(exception, exception.StatusCode.ToString(), ErrorCategory.InvalidOperation, ResourceName)
                    {
                        ErrorDetails = new ErrorDetails(exception.Message) { RecommendedAction = exception.Action }
                    });
                }
                finally
                {
                    await listener.Signal(CmdletEvents.CmdletProcessRecordAsyncEnd, CancellationTokenSource.Token);
                    operationCancellation.Dispose();
                    operationCancellation = null;
                }
            }
        }

        async Task IEventListener.Signal(string id, CancellationToken token, Func<EventData> messageData)
        {
            using (NoSynchronizationContext)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }
                switch (id)
                {
                    case CmdletEvents.Verbose:
                    case CmdletEvents.Information:
                        WriteVerbose(messageData().Message ?? string.Empty);
                        return;
                    case CmdletEvents.Warning:
                        WriteWarning(messageData().Message ?? string.Empty);
                        return;
                    case CmdletEvents.Debug:
                        WriteDebug(messageData().Message ?? string.Empty);
                        return;
                    case CmdletEvents.Error:
                        WriteError(new ErrorRecord(new Exception(messageData().Message), string.Empty, ErrorCategory.NotSpecified, ResourceName));
                        return;
                    case CmdletEvents.Progress:
                        var progress = (int)messageData().Value;
                        WriteProgress(new ProgressRecord(1, "Updating file share", progress < 100 ? "Checking operation status" : "Completed")
                        {
                            PercentComplete = progress,
                            RecordType = progress < 100 ? ProgressRecordType.Processing : ProgressRecordType.Completed
                        });
                        return;
                    case CmdletEvents.DelayBeforePolling:
                        var data = messageData();
                        var response = data.ResponseMessage as System.Net.Http.HttpResponseMessage;
                        if (NoWait && response != null)
                        {
                            var operation = response.GetFirstHeader("Azure-AsyncOperation");
                            var location = response.GetFirstHeader("Location");
                            WriteObject(new AsyncOperationResponse
                            {
                                Target = !string.IsNullOrEmpty(operation) ? operation :
                                    !string.IsNullOrEmpty(location) ? location : response.RequestMessage.RequestUri.AbsoluteUri
                            });
                            data.Cancel();
                            return;
                        }
                        var delay = (int)(response?.Headers.RetryAfter?.Delta?.TotalSeconds ?? 30);
                        await Task.Delay(TimeSpan.FromSeconds(delay), token);
                        break;
                }
                await Module.Instance.Signal(id, token, messageData,
                    (i, t, m) => ((IEventListener)this).Signal(i, t, () => EventDataConverter.ConvertFrom(m()) as EventData),
                    InvocationInformation, ParameterSetName, correlationId, processRecordId, null);
                WriteDebug($"{id}: {messageData().Message ?? string.Empty}");
            }
        }

        protected override void StopProcessing()
        {
            CancellationTokenSource.Cancel();
            base.StopProcessing();
        }

        protected override void EndProcessing()
        {
            var info = Module.Instance.GetTelemetryInfo?.Invoke(correlationId);
            if (info != null && info.TryGetValue("ShowSecretsWarning", out var showWarning) && showWarning == "true")
            {
                info.TryGetValue("SanitizedProperties", out var properties);
                info.TryGetValue("InvocationName", out var invocationName);
                WriteWarning(string.IsNullOrEmpty(properties)
                    ? $"The output of cmdlet {invocationName} may compromise security by showing secrets. Learn more at https://go.microsoft.com/fwlink/?linkid=2258844"
                    : $"The output of cmdlet {invocationName} may compromise security by showing the following secrets: {properties}. Learn more at https://go.microsoft.com/fwlink/?linkid=2258844");
            }
        }
    }

    [Cmdlet(VerbsData.Update, "AzFileShare_UpdateViaJsonString", SupportsShouldProcess = true)]
    [OutputType(typeof(IFileShare))]
    [Description("Update a file share using a JSON request body.")]
    public class UpdateAzFileShare_UpdateViaJsonString : UpdateAzFileShareJson
    {
        [Parameter(Mandatory = true, HelpMessage = "JSON string supplied to the Update operation.")]
        [Category(ParameterCategory.Body)]
        public string JsonString { get; set; }

        protected override string ReadJson() => JsonString;
    }

    [Cmdlet(VerbsData.Update, "AzFileShare_UpdateViaJsonFilePath", SupportsShouldProcess = true)]
    [OutputType(typeof(IFileShare))]
    [Description("Update a file share using a JSON request file.")]
    public class UpdateAzFileShare_UpdateViaJsonFilePath : UpdateAzFileShareJson
    {
        [Parameter(Mandatory = true, HelpMessage = "Path of the JSON file supplied to the Update operation.")]
        [Category(ParameterCategory.Body)]
        public string JsonFilePath { get; set; }

        protected override string ReadJson() => File.ReadAllText(GetUnresolvedProviderPathFromPSPath(JsonFilePath));
    }
}
