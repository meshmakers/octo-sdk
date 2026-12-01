using System.Text.Json.Serialization;
using Meshmakers.Octo.ConstructionKit.Contracts;
using Meshmakers.Octo.ConstructionKit.Contracts.Serialization;
using Meshmakers.Octo.Runtime.Contracts.Serialization;

namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
/// Represents the result of a report generation request.
/// </summary>
public class ReportStoreResultDto
{
    /// <summary>
    /// Returns the unique identifier of the generated report
    /// </summary>
    [JsonConverter(typeof(OctoObjectIdConverter))]
    [Newtonsoft.Json.JsonConverter(typeof(NewtonOctoObjectIdConverter))]
    public OctoObjectId FileSystemRtId { get; set; } = OctoObjectId.Empty;

    /// <summary>
    /// Returns the uri of the generated report
    /// </summary>
    public string ReportUri { get; set; } = string.Empty;

    /// <summary>
    /// Returns the output format the report was rendered in. Null when the report service does not confirm the format:
    /// such a service ignores a requested output format and renders a PDF.
    /// </summary>
    public ReportOutputFormatDto? OutputFormat { get; set; }
}
