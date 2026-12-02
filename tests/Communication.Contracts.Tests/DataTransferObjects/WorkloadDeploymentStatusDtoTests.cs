using System.Text.Json;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

namespace Communication.Contracts.Tests.DataTransferObjects;

/// <summary>
/// AB#10273: the operator's deployment report carries the chart version helm actually installed
/// (<see cref="WorkloadDeploymentStatusDto.InstalledChartVersion" />), so a confirmed agent deploy of a
/// workload with an empty ChartVersion ("the newest chart") can record what it installed. The field is
/// additive on the operator hub: a report of an older operator (without it) still reads, and a report with
/// it still reads in a reader that does not know it.
/// </summary>
public class WorkloadDeploymentStatusDtoTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public void InstalledChartVersion_RoundTripsWithTheWebNaming()
    {
        var dto = new WorkloadDeploymentStatusDto
        {
            TenantId = "tenant-a",
            WorkloadName = "Data App",
            WorkloadRtId = "68b200000000000000000001",
            Success = true,
            InstalledChartVersion = "0.1.261201005"
        };

        var json = JsonSerializer.Serialize(dto, Web);
        var round = JsonSerializer.Deserialize<WorkloadDeploymentStatusDto>(json, Web);

        Assert.Contains("\"installedChartVersion\":\"0.1.261201005\"", json);
        Assert.Equal(dto, round);
    }

    [Fact]
    public void ReportOfAnOlderOperator_WithoutTheField_ReadsAsNull()
    {
        const string olderOperator =
            """{"tenantId":"tenant-a","workloadName":"Data App","workloadRtId":"68b200000000000000000001","success":true,"statusMessage":null}""";

        var dto = JsonSerializer.Deserialize<WorkloadDeploymentStatusDto>(olderOperator, Web);

        Assert.NotNull(dto);
        Assert.True(dto!.Success);
        Assert.Null(dto.InstalledChartVersion);
    }
}
