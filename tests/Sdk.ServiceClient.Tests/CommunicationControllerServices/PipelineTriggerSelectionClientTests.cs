using System.Text.Json;
using FakeItEasy;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Sdk.ServiceClient.CommunicationControllerServices;

namespace Sdk.ServiceClient.Tests.CommunicationControllerServices;

/// <summary>
///     AB#9387: the REST trigger deploy / undeploy with a selection sends it as the JSON body of the same route; the
///     parameterless members send no body, as before. A default implementation of the interface (a fake or another client
///     written before AB#9387) answers an empty selection with the parameterless member and refuses a real one.
/// </summary>
#pragma warning disable CS0618 // the obsolete REST members under test
public class PipelineTriggerSelectionClientTests : IClassFixture<AdapterPoolQueueLoopbackService>
{
    private readonly AdapterPoolQueueLoopbackService _service;

    public PipelineTriggerSelectionClientTests(AdapterPoolQueueLoopbackService service)
    {
        _service = service;
        _service.Reset();
        _service.Respond(System.Net.HttpStatusCode.NoContent);
    }

    private CommunicationServicesClient CreateClient() => new(new CommunicationServiceClientOptions
    {
        EndpointUri = _service.BaseUrl,
        TenantId = "acme"
    }, A.Fake<ICommunicationServiceClientAccessToken>());

    [Fact]
    public async Task DeployTriggers_WithASelection_PostsItAsTheBody()
    {
        await CreateClient().DeployTriggersAsync(new PipelineTriggerSelectionDto(TriggerRtIds:
            ["65a1f0c2e4b0a1b2c3d4e5f6", "65a1f0c2e4b0a1b2c3d4e5f7"]));

        Assert.Equal("POST /acme/v1/pipelinetrigger/deploy", _service.SingleRequest());
        using var body = JsonDocument.Parse(Assert.Single(_service.Bodies));
        Assert.Equal(["65a1f0c2e4b0a1b2c3d4e5f6", "65a1f0c2e4b0a1b2c3d4e5f7"],
            body.RootElement.GetProperty("triggerRtIds").EnumerateArray().Select(x => x.GetString()));
    }

    [Theory]
    [InlineData("pipelineRtId")]
    [InlineData("dataFlowRtId")]
    public async Task UndeployTriggers_WithASelection_PostsItAsTheBody(string member)
    {
        var selection = member == "pipelineRtId"
            ? new PipelineTriggerSelectionDto(PipelineRtId: "65a1f0c2e4b0a1b2c3d4e5f8")
            : new PipelineTriggerSelectionDto(DataFlowRtId: "65a1f0c2e4b0a1b2c3d4e5f8");

        await CreateClient().UndeployTriggersAsync(selection);

        Assert.Equal("POST /acme/v1/pipelinetrigger/undeploy", _service.SingleRequest());
        using var body = JsonDocument.Parse(Assert.Single(_service.Bodies));
        Assert.Equal("65a1f0c2e4b0a1b2c3d4e5f8", body.RootElement.GetProperty(member).GetString());
    }

    [Fact]
    public async Task TheParameterlessMembers_SendNoBody_AsBefore()
    {
        var client = CreateClient();

        await client.DeployTriggersAsync();
        await client.UndeployTriggersAsync();

        Assert.Equal(["POST /acme/v1/pipelinetrigger/deploy", "POST /acme/v1/pipelinetrigger/undeploy"], _service.Requests);
        Assert.All(_service.Bodies, b => Assert.Equal(string.Empty, b));
    }

    [Fact]
    public async Task ADefaultImplementation_TakesAnEmptySelection_AndRefusesARealOne()
    {
        ICommunicationServicesClient client = A.Fake<ICommunicationServicesClient>(o => o.CallsBaseMethods());

        await client.DeployTriggersAsync(new PipelineTriggerSelectionDto());
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            client.UndeployTriggersAsync(new PipelineTriggerSelectionDto(PipelineRtId: "65a1f0c2e4b0a1b2c3d4e5f8")));

        A.CallTo(() => client.DeployTriggersAsync()).MustHaveHappenedOnceExactly();
        A.CallTo(() => client.UndeployTriggersAsync()).MustNotHaveHappened();
    }
}
#pragma warning restore CS0618
