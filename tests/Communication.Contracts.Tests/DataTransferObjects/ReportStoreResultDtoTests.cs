using System.Text.Json;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.ConstructionKit.Contracts;
using Newtonsoft.Json.Serialization;

namespace Communication.Contracts.Tests.DataTransferObjects;

/// <summary>
///     Wire shape of the store answer of the report service. The service writes it with Newtonsoft.Json (camelCase);
///     callers read it with either serializer, so both must agree on the enum names.
/// </summary>
public class ReportStoreResultDtoTests
{
    private const string FileSystemRtId = "0123456789abcdef01234567";

    private static readonly JsonSerializerOptions SystemTextJson = new(JsonSerializerDefaults.Web);

    private static readonly Newtonsoft.Json.JsonSerializerSettings NewtonsoftJson = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    [Theory]
    [InlineData(ReportOutputFormatDto.Pdf, "Pdf", 0)]
    [InlineData(ReportOutputFormatDto.PdfA, "PdfA", 1)]
    [InlineData(ReportOutputFormatDto.Xlsx, "Xlsx", 2)]
    [InlineData(ReportOutputFormatDto.Docx, "Docx", 3)]
    public void OutputFormat_IsANameOnTheWire_AndRoundTripsAcrossBothSerializers(ReportOutputFormatDto format,
        string name, int number)
    {
        var dto = new ReportStoreResultDto
        {
            FileSystemRtId = new OctoObjectId(FileSystemRtId), ReportUri = "folder/report", OutputFormat = format
        };

        var systemTextJson = JsonSerializer.Serialize(dto, SystemTextJson);
        var newtonsoftJson = Newtonsoft.Json.JsonConvert.SerializeObject(dto, NewtonsoftJson);

        Assert.Equal(number, (int)format);
        foreach (var json in new[] { systemTextJson, newtonsoftJson })
        {
            Assert.Contains($"\"outputFormat\":\"{name}\"", json, StringComparison.Ordinal);
            Assert.Contains($"\"fileSystemRtId\":\"{FileSystemRtId}\"", json, StringComparison.Ordinal);

            AssertSame(dto, JsonSerializer.Deserialize<ReportStoreResultDto>(json, SystemTextJson)!);
            AssertSame(dto, Newtonsoft.Json.JsonConvert.DeserializeObject<ReportStoreResultDto>(json, NewtonsoftJson)!);
        }
    }

    [Fact]
    public void AnswerWithoutOutputFormat_LeavesItNull()
    {
        const string json = $$"""{"fileSystemRtId":"{{FileSystemRtId}}","reportUri":"folder/report.pdf"}""";

        Assert.Null(JsonSerializer.Deserialize<ReportStoreResultDto>(json, SystemTextJson)!.OutputFormat);
        Assert.Null(Newtonsoft.Json.JsonConvert.DeserializeObject<ReportStoreResultDto>(json, NewtonsoftJson)!.OutputFormat);
    }

    /// <summary>The answer of a report service that neither fills the id nor knows the output format.</summary>
    [Fact]
    public void AnswerWithTheZeroId_IsReadAsEmpty()
    {
        const string json = """{"fileSystemRtId":"000000000000000000000000","reportUri":"folder/report.pdf"}""";
        foreach (var read in new[]
                 {
                     JsonSerializer.Deserialize<ReportStoreResultDto>(json, SystemTextJson)!,
                     Newtonsoft.Json.JsonConvert.DeserializeObject<ReportStoreResultDto>(json, NewtonsoftJson)!
                 })
        {
            Assert.Equal(OctoObjectId.Empty, read.FileSystemRtId);
            Assert.Null(read.OutputFormat);
            Assert.Equal("folder/report.pdf", read.ReportUri);
        }
    }

    [Fact]
    public void EmptyFileSystemRtId_IsAnEmptyString_AndRoundTripsAcrossBothSerializers()
    {
        var dto = new ReportStoreResultDto { ReportUri = "folder/report.pdf" };

        foreach (var json in new[]
                 {
                     JsonSerializer.Serialize(dto, SystemTextJson),
                     Newtonsoft.Json.JsonConvert.SerializeObject(dto, NewtonsoftJson)
                 })
        {
            Assert.Contains("\"fileSystemRtId\":\"\"", json, StringComparison.Ordinal);
            AssertSame(dto, JsonSerializer.Deserialize<ReportStoreResultDto>(json, SystemTextJson)!);
            AssertSame(dto, Newtonsoft.Json.JsonConvert.DeserializeObject<ReportStoreResultDto>(json, NewtonsoftJson)!);
        }
    }

    [Fact]
    public void PdfIsTheDefaultValue()
    {
        Assert.Equal(ReportOutputFormatDto.Pdf, default);
    }

    private static void AssertSame(ReportStoreResultDto expected, ReportStoreResultDto actual)
    {
        Assert.Equal(expected.FileSystemRtId, actual.FileSystemRtId);
        Assert.Equal(expected.ReportUri, actual.ReportUri);
        Assert.Equal(expected.OutputFormat, actual.OutputFormat);
    }
}
