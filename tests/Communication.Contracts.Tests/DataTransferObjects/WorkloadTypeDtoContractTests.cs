using System.Text.Json;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Communication.Contracts.Serialization;

namespace Communication.Contracts.Tests.DataTransferObjects;

/// <summary>
///     The workload kind travels on the operator hub as an integer. A renumbered value would make an operator deploy a
///     workload as another kind (an agent host as an adapter, with the adapter's credentials), so the values are pinned.
/// </summary>
public class WorkloadTypeDtoContractTests
{
    [Theory]
    [InlineData(WorkloadTypeDto.Adapter, 0)]
    [InlineData(WorkloadTypeDto.Application, 1)]
    [InlineData(WorkloadTypeDto.AdapterPool, 2)]
    [InlineData(WorkloadTypeDto.AgentHost, 3)]
    public void WireValues_AreAppendOnly(WorkloadTypeDto type, int wireValue)
    {
        Assert.Equal(wireValue, (int)type);
    }

    [Fact]
    public void EveryValue_IsPinned()
    {
        Assert.Equal(4, Enum.GetValues<WorkloadTypeDto>().Length);
    }

    /// <summary>
    ///     The hub's JSON protocol writes with the web defaults (camelCase) plus the secret converters
    ///     (<c>SignalRClient</c>, controller hub options); the kind must stay a number there, not a name.
    /// </summary>
    [Fact]
    public void AgentHost_RoundTripsAsItsNumber_WithTheHubSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web).AddOctoSecretConverters();

        var json = JsonSerializer.Serialize(new WorkloadDeployedDto { WorkloadType = WorkloadTypeDto.AgentHost }, options);

        Assert.Contains("\"workloadType\":3", json);
        Assert.Equal(WorkloadTypeDto.AgentHost,
            JsonSerializer.Deserialize<WorkloadDeployedDto>(json, options)!.WorkloadType);
    }
}
