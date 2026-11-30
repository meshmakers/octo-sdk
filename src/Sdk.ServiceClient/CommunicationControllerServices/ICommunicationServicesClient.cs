using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

namespace Meshmakers.Octo.Sdk.ServiceClient.CommunicationControllerServices;

/// <summary>
///     Client proxy for communication controller services.
///     All entity ID parameters accept plain runtime object IDs (e.g. "69cfa838092b710403248acd").
///     The client internally constructs composite RtEntityId strings where the server requires them.
/// </summary>
public interface ICommunicationServicesClient : IServiceClient
{
    /// <summary>
    ///     Enables the communication controller for a tenant
    /// </summary>
    /// <param name="tenantId">The id of the tenant.</param>
    Task EnableAsync(string tenantId);

    /// <summary>
    ///     Disables the communication controller for a tenant
    /// </summary>
    /// <param name="tenantId">The id of the tenant.</param>
    Task DisableAsync(string tenantId);

    /// <summary>
    ///     Reconfigure the log level of the service.
    /// </summary>
    /// <param name="loggerName">Logger pattern name, e. g. Microsoft.*</param>
    /// <param name="minLogLevel">Minimal log level to be logged.</param>
    /// <param name="maxLogLevel">Maximum log level to be logged.</param>
    Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel);

    // ── Adapters ──────────────────────────────────────────────────────────

    /// <summary>
    ///     Returns a list of all adapters for the tenant.
    /// </summary>
    Task<IReadOnlyList<AdapterSummaryDto>> GetAdaptersAsync();

    /// <summary>
    ///     Returns the configuration for a specific adapter.
    /// </summary>
    /// <param name="adapterRtId">The adapter runtime object ID.</param>
    Task<AdapterConfigurationDto> GetAdapterConfigurationAsync(string adapterRtId);

    /// <summary>
    ///     Returns aggregated node descriptors from all connected adapters as JSON.
    /// </summary>
    Task<string> GetAdapterNodesAsync();

    /// <summary>
    ///     Returns the composite pipeline JSON Schema for a specific adapter.
    /// </summary>
    /// <param name="adapterRtId">The adapter runtime object ID.</param>
    Task<string> GetPipelineSchemaAsync(string adapterRtId);

    /// <summary>
    ///     Rotates the client secret of the adapter's pipeline service account (AB#5032). Backs
    ///     <c>POST {tenantId}/v1/adapter/{adapterRtId}/serviceAccount/rotateSecret</c>.
    ///     <para>
    ///         Rotation lives on the controller because it owns both halves of the credential — the
    ///         identity client and the tenant's <c>ServiceAccountConfiguration</c> entity. A caller
    ///         must not try to reproduce it: since the secret attribute is runtime state, a
    ///         blueprint can no longer change a live secret at all, and a hand-built identity call
    ///         would leave the two halves apart.
    ///     </para>
    ///     <para>
    ///         🔴 Destructive in the sense that the previous secret stops working immediately, and
    ///         the response deliberately carries no secret. When
    ///         <see cref="RotateServiceAccountSecretResultDto.RequiresPipelineRedeploy" /> is set,
    ///         the adapter's pipelines / data flows must be redeployed before the new secret takes
    ///         effect — surface that to the user rather than swallowing it.
    ///     </para>
    /// </summary>
    /// <param name="adapterRtId">The adapter runtime object ID (plain 24-character hex ObjectId).</param>
    [Obsolete(CommunicationMethodObsoleteMessages.RotateServiceAccountSecret)]
    Task<RotateServiceAccountSecretResultDto> RotateServiceAccountSecretAsync(string adapterRtId);

    /// <summary>
    ///     Switches the tenant's pipeline service accounts from stored client secrets to
    ///     impersonation (AB#5537, client surface AB#6642). Backs
    ///     <c>POST {tenantId}/v1/serviceAccount/switchToImpersonation?apply=..&amp;redeployDataFlows=..</c>.
    ///     <para>
    ///         🔴 With <paramref name="apply" /> the stored secrets are cleared and the old secrets
    ///         are invalidated identity-side — surface that to the user and ask before calling. The
    ///         server refuses with HTTP 409 (<see cref="ServiceClientResultException" />) unless the
    ///         installation allows secret clearing. The report carries no secret.
    ///     </para>
    /// </summary>
    /// <param name="apply"><c>false</c> = dry run (nothing is written), <c>true</c> = run the switch.</param>
    /// <param name="redeployDataFlows">Redeploy the affected data flows after the switch (only used with <paramref name="apply" />).</param>
    Task<ServiceAccountImpersonationSwitchReportDto> SwitchServiceAccountsToImpersonationAsync(bool apply,
        bool redeployDataFlows);

    // ── Pipelines ─────────────────────────────────────────────────────────

    /// <summary>
    ///     Gets the deployment state of a pipeline.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    Task<DeploymentResultDto> GetPipelineDeploymentStateAsync(string pipelineRtId);

    /// <summary>
    ///     Deploys a pipeline definition to the corresponding adapter.
    /// </summary>
    /// <param name="adapterRtId">The adapter runtime object ID.</param>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    /// <param name="pipelineDefinition">The pipeline definition (YAML/JSON).</param>
    [Obsolete(CommunicationMethodObsoleteMessages.DeployPipeline)]
    Task DeployPipelineAsync(string adapterRtId, string pipelineRtId, string pipelineDefinition);

    /// <summary>
    ///     Executes a pipeline and returns the execution ID.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    /// <param name="pipelineInput">Optional pipeline input data.</param>
    /// <param name="isDryRun">When true (M4-B.2), the adapter runs the pipeline with every
    /// dry-run-honouring Load node suppressing its real side effect; would-be payloads land on
    /// the debug stream instead. Default false preserves classic semantics.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.ExecutePipeline)]
    Task<string> ExecutePipelineAsync(string pipelineRtId, string? pipelineInput, bool isDryRun = false);

    /// <summary>
    ///     Enables or disables debug capture for a single pipeline. Persists the state and, when the
    ///     owning adapter is online, re-pushes its configuration so the change takes effect immediately.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    /// <param name="enabled">true to enable debug capture, false to disable.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.SetPipelineDebugging)]
    Task<SetPipelineDebugResultDto> SetPipelineDebuggingAsync(string pipelineRtId, bool enabled);

    /// <summary>
    ///     Gets the persisted debug state of a pipeline.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    Task<PipelineDebugStateDto> GetPipelineDebuggingAsync(string pipelineRtId);

    // ── Pipeline Debug ────────────────────────────────────────────────────

    /// <summary>
    ///     Returns pipeline execution history.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    Task<IEnumerable<PipelineExecutionDataDto>> GetPipelineExecutionsAsync(string pipelineRtId);

    /// <summary>
    ///     Returns the latest pipeline execution.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    Task<PipelineExecutionDataDto> GetLatestPipelineExecutionAsync(string pipelineRtId);

    /// <summary>
    ///     Returns debug point nodes for a specific execution as JSON.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    /// <param name="executionId">The execution id.</param>
    Task<string> GetPipelineExecutionDebugPointsAsync(string pipelineRtId, Guid executionId);

    /// <summary>
    ///     Returns a specific debug point.
    /// </summary>
    /// <param name="pipelineRtId">The pipeline runtime object ID.</param>
    /// <param name="executionId">The execution id.</param>
    /// <param name="nodeId">The node id.</param>
    Task<DebugPointDataDto> GetDebugPointAsync(string pipelineRtId, Guid executionId, string nodeId);

    // ── Triggers ──────────────────────────────────────────────────────────

    /// <summary>
    ///     Deploys triggers for the tenant.
    /// </summary>
    [Obsolete(CommunicationMethodObsoleteMessages.DeployTriggers)]
    Task DeployTriggersAsync();

    /// <summary>
    ///     Undeploys triggers for the tenant.
    /// </summary>
    [Obsolete(CommunicationMethodObsoleteMessages.UndeployTriggers)]
    Task UndeployTriggersAsync();

    /// <summary>
    ///     Deploys only the selected triggers of the tenant (AB#9387): the given triggers, the triggers of one pipeline or of one
    ///     data flow (at most one kind). Every other trigger keeps its schedule. A selection with none of its members set is
    ///     every trigger of the tenant, as <see cref="DeployTriggersAsync()" />.
    /// </summary>
    /// <param name="selection">The triggers to deploy.</param>
    /// <remarks>
    ///     A default member, so implementations written before AB#9387 (test fakes, other clients) keep compiling:
    ///     they answer an empty selection with <see cref="DeployTriggersAsync()" /> and refuse a real one with
    ///     <see cref="NotSupportedException" />. <see cref="CommunicationServicesClient" /> sends the selection.
    /// </remarks>
    [Obsolete(CommunicationMethodObsoleteMessages.DeployTriggers)]
    Task DeployTriggersAsync(PipelineTriggerSelectionDto selection) =>
        IsAll(selection)
            ? DeployTriggersAsync()
            : throw new NotSupportedException($"{GetType().Name} does not support a trigger selection.");

    /// <summary>
    ///     Undeploys only the selected triggers of the tenant (AB#9387), see
    ///     <see cref="DeployTriggersAsync(PipelineTriggerSelectionDto)" />.
    /// </summary>
    /// <param name="selection">The triggers to undeploy.</param>
    /// <remarks>A default member, as <see cref="DeployTriggersAsync(PipelineTriggerSelectionDto)" />.</remarks>
    [Obsolete(CommunicationMethodObsoleteMessages.UndeployTriggers)]
    Task UndeployTriggersAsync(PipelineTriggerSelectionDto selection) =>
        IsAll(selection)
            ? UndeployTriggersAsync()
            : throw new NotSupportedException($"{GetType().Name} does not support a trigger selection.");

    private static bool IsAll(PipelineTriggerSelectionDto selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return selection.TriggerRtIds is null && selection.PipelineRtId is null && selection.DataFlowRtId is null;
    }

    // ── Pools ─────────────────────────────────────────────────────────────

    /// <summary>
    ///     Returns a list of all deployment sites for the tenant.
    /// </summary>
    Task<IReadOnlyList<DeploymentSiteSummaryDto>> GetDeploymentSitesAsync();

    /// <summary>
    ///     Triggers a deploy of a deployment site. The central Communication Operator reacts by
    ///     creating the DeploymentSite custom resource and registering the deployment site.
    ///     Workloads are NOT deployed by this call — use <see cref="DeployWorkloadAsync"/>.
    /// </summary>
    /// <param name="deploymentSiteRtId">The deployment site's runtime object ID.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.DeployDeploymentSite)]
    Task DeployDeploymentSiteAsync(string deploymentSiteRtId);

    /// <summary>
    ///     Undeploys a deployment site. For Cloud deployment sites the central Communication Operator removes the
    ///     DeploymentSite custom resource and the broker secret; undeploy the deployment site's workloads
    ///     first (<see cref="UndeployWorkloadAsync"/>). Required before Communication can be
    ///     disabled for the tenant (AB#4255).
    /// </summary>
    /// <param name="deploymentSiteRtId">The deployment site's runtime object ID.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.UndeployDeploymentSite)]
    Task UndeployDeploymentSiteAsync(string deploymentSiteRtId);

    // ── Adapter pool queue (AB#4924 §10) ──────────────────────────────────

    /// <summary>
    ///     The queue of one adapter pool: everything waiting for a lease, plus everything the pool
    ///     currently has leased out. Backs <c>GET {tenantId}/v1/adapterPool/{adapterPoolRtId}/queue</c>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The route tenant is the <b>lending</b> tenant — the deployment site is its entity. Entries belong
    ///         to borrowing tenants and name them in
    ///         <see cref="AdapterPoolQueueEntryDto.BorrowerTenantId" />.
    ///     </para>
    ///     <para>
    ///         🔴 Position comes back as <b>position within the tenant plus tenants ahead in the
    ///         rotation</b>, never as one global rank: the deployment site serves tenants round-robin and a single
    ///         number would contradict the order work actually runs in. Surfaces must show the pair.
    ///     </para>
    ///     <para>
    ///         An empty answer means an idle deployment site, not a failure. A <b>manual</b> adapter has no queue
    ///         at all and no equivalent endpoint — that asymmetry is intended (concept §5).
    ///     </para>
    /// </remarks>
    /// <param name="adapterPoolRtId">The adapter pool's runtime object ID in the lending tenant.</param>
    Task<IReadOnlyList<AdapterPoolQueueEntryDto>> GetAdapterPoolQueueAsync(string adapterPoolRtId);

    /// <summary>
    ///     Cancels one entry that is still <b>waiting</b> for a lease. Backs
    ///     <c>DELETE {tenantId}/v1/adapterPool/{adapterPoolRtId}/queue/{executionId}</c>.
    /// </summary>
    /// <remarks>
    ///     🔴 <b>This cancels a QUEUE entry, not a running pipeline.</b> An execution that already
    ///     holds a lease answers <c>409</c>, which surfaces as
    ///     <see cref="AdapterPoolQueueCancellationOutcome.AlreadyLeased" /> rather than as an
    ///     exception: interrupting a running pipeline is a different operation and the difference has
    ///     to stay visible (concept §5, "Cancellation"). <c>404</c> likewise surfaces as
    ///     <see cref="AdapterPoolQueueCancellationOutcome.NotFound" />; every other failure throws.
    /// </remarks>
    /// <param name="adapterPoolRtId">The adapter pool's runtime object ID in the lending tenant.</param>
    /// <param name="executionId">The queued execution to cancel.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.CancelQueuedExecution)]
    Task<AdapterPoolQueueCancellationResultDto> CancelQueuedExecutionAsync(string adapterPoolRtId,
        string executionId);

    // ── Data Flows ────────────────────────────────────────────────────────

    /// <summary>
    ///     Deploys a data flow.
    /// </summary>
    /// <param name="dataFlowRtId">The data flow runtime object ID.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.DeployDataFlow)]
    Task DeployDataFlowAsync(string dataFlowRtId);

    /// <summary>
    ///     Undeploys a data flow.
    /// </summary>
    /// <param name="dataFlowRtId">The data flow runtime object ID.</param>
    [Obsolete(CommunicationMethodObsoleteMessages.UndeployDataFlow)]
    Task UndeployDataFlowAsync(string dataFlowRtId);

    /// <summary>
    ///     Gets the aggregated execution status of a data flow.
    /// </summary>
    /// <param name="dataFlowRtId">The data flow runtime object ID.</param>
    Task<DataFlowStatusDto> GetDataFlowStatusAsync(string dataFlowRtId);

    // ── Workload chart management (Epic 3054, Phase 2 — #4052) ──────────────

    /// <summary>
    ///     Lists workloads in the tenant whose <c>ChartName</c> matches.
    ///     Empty when the chart is not used in this tenant — CI scripts treat
    ///     that as a silent-skip signal.
    /// </summary>
    Task<IReadOnlyList<WorkloadSummaryDto>> GetWorkloadsByChartAsync(string chartName);

    /// <summary>
    ///     Sets <c>ChartVersion</c> on a single workload. Server validates the
    ///     value matches a SemVer regex. Does NOT trigger a deploy — call
    ///     <see cref="DeployWorkloadAsync"/> afterwards if needed.
    /// </summary>
    [Obsolete(CommunicationMethodObsoleteMessages.UpdateWorkloadChartVersion)]
    Task UpdateWorkloadChartVersionAsync(string workloadRtId, string chartVersion);

    /// <summary>
    ///     Triggers a deploy of one workload through its parent deployment site. Wraps
    ///     <c>POST {tenantId}/v1/deploymentsite/workloads/deploy?workloadRtId=…</c>
    ///     (the long-standing endpoint exposed by <c>PoolController</c>).
    /// </summary>
    [Obsolete(CommunicationMethodObsoleteMessages.DeployWorkload)]
    Task DeployWorkloadAsync(string workloadRtId);

    /// <summary>
    ///     Triggers an undeploy of one workload. Mirror of
    ///     <see cref="DeployWorkloadAsync"/>.
    /// </summary>
    [Obsolete(CommunicationMethodObsoleteMessages.UndeployWorkload)]
    Task UndeployWorkloadAsync(string workloadRtId);

    // ── Pipeline reassignment ───────────────────────────────────────────────

    /// <summary>
    ///     Reassigns one or more pipelines from their current adapter to a
    ///     new target adapter (bulk). Each pipeline is moved atomically;
    ///     per-pipeline failures are reported in the returned result list
    ///     without aborting the rest of the batch. When
    ///     <c>Redeploy</c> is set, the server re-fires <c>DeployPipeline</c>
    ///     on the target adapter for every successfully moved pipeline.
    ///     Backs <c>PATCH {tenantId}/v1/pipeline/move-to-adapter</c>.
    /// </summary>
    [Obsolete(CommunicationMethodObsoleteMessages.MovePipelinesToAdapter)]
    Task<MovePipelinesToAdapterResponseDto> MovePipelinesToAdapterAsync(
        MovePipelinesToAdapterRequestDto request);

    // ── On-demand lifecycle (AB#4914) ───────────────────────────────────────

    /// <summary>
    ///     Reads the tenant's on-demand lifecycle configuration. Backs
    ///     <c>GET {tenantId}/v1/communication/lifecycle</c>. A tenant without a stored record
    ///     answers with the defaults (scale-to-zero off).
    /// </summary>
    Task<CommunicationLifecycleDto> GetLifecycleAsync();

    /// <summary>
    ///     Sets the tenant's on-demand lifecycle configuration (runtime configuration — no
    ///     controller redeploy). Backs <c>PUT {tenantId}/v1/communication/lifecycle</c>.
    ///     Setting <c>ScaleToZeroEnabled=false</c> is the per-tenant emergency stop.
    /// </summary>
    Task<CommunicationLifecycleDto> SetLifecycleAsync(CommunicationLifecycleDto lifecycle);
}
