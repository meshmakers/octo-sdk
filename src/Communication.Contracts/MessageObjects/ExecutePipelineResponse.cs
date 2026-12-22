namespace Meshmakers.Octo.Communication.Contracts.MessageObjects;

/// <summary>
/// Response after executing a mesh pipeline
/// </summary>
/// <param name="IsSuccessStartingExecution">Indicates if the execution started successfully</param>
/// <param name="ErrorMessage">An error message if the execution start failed</param>
/// <param name="PipelineExecutionId">The id of the pipeline execution</param>
/// <param name="ExecutionStartTime">Start time of the execution</param>
public record ExecutePipelineResponse(
    bool IsSuccessStartingExecution,
    string? ErrorMessage,
    Guid? PipelineExecutionId,
    DateTime? ExecutionStartTime)
{
    /// <summary>
    /// Machine-readable reason of a refused start, for example <c>PIPELINE_RUN_ACTIVE</c>. Null when the execution
    /// started, when the refusal has no code, and from an adapter that does not send codes yet.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// The execution that was active when the start was refused, null when the refusal has another reason. It can be an
    /// execution of another pipeline that never overlaps with this one.
    /// </summary>
    public Guid? ActiveExecutionId { get; init; }
}
