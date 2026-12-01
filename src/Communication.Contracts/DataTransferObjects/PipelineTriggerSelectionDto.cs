namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
///     Optional body of <c>POST {tenantId}/v1/PipelineTrigger/deploy</c> and <c>/undeploy</c> (AB#9387): the triggers the call
///     acts on. Give exactly one of the three members. Only a request without a body acts on every trigger of the tenant, as
///     before; a body that sets none of the members (<c>{}</c>, all <c>null</c>), has a member this record does not have or is
///     no JSON object is refused with 400 and changes nothing (fail closed, AB#5701). The same selection as the parameters of
///     the CK methods
///     <c>System.Communication/PipelineTrigger.DeployAll-1</c> and <c>UndeployAll-1</c> (System.Communication 4.22.0).
/// </summary>
/// <param name="TriggerRtIds">Only these pipeline triggers of the tenant (RtIds, 24 hexadecimal characters each).</param>
/// <param name="PipelineRtId">Only the triggers that trigger this pipeline.</param>
/// <param name="DataFlowRtId">Only the triggers of this data flow.</param>
public record PipelineTriggerSelectionDto(
    IReadOnlyList<string>? TriggerRtIds = null,
    string? PipelineRtId = null,
    string? DataFlowRtId = null);
