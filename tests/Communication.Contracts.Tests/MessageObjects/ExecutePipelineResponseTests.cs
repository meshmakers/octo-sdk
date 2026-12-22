using System.Text.Json;
using Meshmakers.Octo.Communication.Contracts.MessageObjects;

namespace Communication.Contracts.Tests.MessageObjects;

/// <summary>
///     The code and the active execution of a refused start are additive wire members: an adapter and a controller of
///     different versions still understand each other.
/// </summary>
public class ExecutePipelineResponseTests
{
    private static readonly Guid ActiveExecution = Guid.Parse("3f2b8c1e-5a47-4d0e-9b36-7c1a2e4d8f90");

    /// <summary>The message as it was before the two members existed.</summary>
    private sealed record OlderResponse(
        bool IsSuccessStartingExecution,
        string? ErrorMessage,
        Guid? PipelineExecutionId,
        DateTime? ExecutionStartTime);

    public static TheoryData<string> OptionNames => new() { "default", "web" };

    private static JsonSerializerOptions Options(string name) =>
        name == "web" ? new JsonSerializerOptions(JsonSerializerDefaults.Web) : new JsonSerializerOptions();

    [Theory]
    [MemberData(nameof(OptionNames))]
    public void CodeAndActiveExecution_SurviveTheRoundTrip(string optionName)
    {
        var options = Options(optionName);
        var response = new ExecutePipelineResponse(false, "busy", null, null)
        {
            ErrorCode = "PIPELINE_RUN_ACTIVE", ActiveExecutionId = ActiveExecution
        };

        var read = JsonSerializer.Deserialize<ExecutePipelineResponse>(JsonSerializer.Serialize(response, options), options);

        Assert.Equal(response, read);
        Assert.Equal("PIPELINE_RUN_ACTIVE", read!.ErrorCode);
        Assert.Equal(ActiveExecution, read.ActiveExecutionId);
    }

    [Theory]
    [MemberData(nameof(OptionNames))]
    public void AnswerOfAnOlderAdapter_HasNeitherCodeNorActiveExecution(string optionName)
    {
        var options = Options(optionName);
        var json = JsonSerializer.Serialize(new OlderResponse(false, "failed", null, null), options);

        var read = JsonSerializer.Deserialize<ExecutePipelineResponse>(json, options);

        Assert.Equal(new ExecutePipelineResponse(false, "failed", null, null), read);
        Assert.Null(read!.ErrorCode);
        Assert.Null(read.ActiveExecutionId);
    }

    [Theory]
    [MemberData(nameof(OptionNames))]
    public void OlderController_ReadsAnAnswerWithTheNewMembers(string optionName)
    {
        var options = Options(optionName);
        var json = JsonSerializer.Serialize(new ExecutePipelineResponse(false, "busy", null, null)
        {
            ErrorCode = "PIPELINE_RUN_ACTIVE", ActiveExecutionId = ActiveExecution
        }, options);

        Assert.Equal(new OlderResponse(false, "busy", null, null),
            JsonSerializer.Deserialize<OlderResponse>(json, options));
    }
}
