namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
///     Optional body of <c>POST {tenantId}/v1/PipelineTrigger/deploy</c> and <c>/undeploy</c> (AB#9387): the triggers the call
///     acts on. Give exactly one of the three members. Only a request without a body acts on every trigger of the tenant, as
///     before; a body that sets none of the members (<c>{}</c>, all <c>null</c>), has a member this record does not have or is
///     no JSON object is refused with 400 and changes nothing (fail closed, AB#5701). The same selection as the parameters of
///     the CK methods
///     <c>System.Communication/PipelineTrigger.DeployAll-1</c> and <c>UndeployAll-1</c> (System.Communication 4.24.0).
///     <para>
///         <b>Only a communication controller with System.Communication 4.24.0 or newer reads this body.</b> An older
///         controller ignores it and deploys, or undeploys, <b>every</b> trigger of the tenant (an undeployed trigger loses its
///         schedule). A caller that sends this DTO in its own HTTP request must therefore check the server's
///         System.Communication version first. The safe path is the method client generated from
///         <c>System.Communication-[4.24,5.0)</c> (<c>RtPipelineTriggerMethodClient.DeployAllAsync</c> /
///         <c>UndeployAllAsync</c>): an older server has no such parameter and refuses the call, so it fails closed.
///         The SDK's <c>ICommunicationServicesClient</c> sends no selection on purpose.
///     </para>
/// </summary>
/// <param name="TriggerRtIds">Only these pipeline triggers of the tenant (RtIds, 24 hexadecimal characters each).</param>
/// <param name="PipelineRtId">Only the triggers that trigger this pipeline.</param>
/// <param name="DataFlowRtId">Only the triggers of this data flow.</param>
public record PipelineTriggerSelectionDto(
    IReadOnlyList<string>? TriggerRtIds = null,
    string? PipelineRtId = null,
    string? DataFlowRtId = null);
