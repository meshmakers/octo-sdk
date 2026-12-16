using System.Reflection;
using System.Text.Json;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Communication.Contracts.Hubs;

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

    [Fact]
    public void AgentHost_RoundTripsAsItsNumber()
    {
        var json = JsonSerializer.Serialize(new WorkloadDeployedDto { WorkloadType = WorkloadTypeDto.AgentHost });

        Assert.Contains("\"WorkloadType\":3", json);
        Assert.Equal(WorkloadTypeDto.AgentHost, JsonSerializer.Deserialize<WorkloadDeployedDto>(json)!.WorkloadType);
    }

    [Fact]
    public void OperatorHub_DeclaresSupportedWorkloadTypes()
    {
        var method = typeof(IOperatorHub).GetMethod(nameof(IOperatorHub.DeclareSupportedWorkloadTypesAsync),
            BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(method);
        Assert.Equal(typeof(IReadOnlyList<WorkloadTypeDto>), Assert.Single(method!.GetParameters()).ParameterType);
    }
}
