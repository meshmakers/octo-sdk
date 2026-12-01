using System.Text.Json.Serialization;

namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
///     Output format of a generated report; serialized by name.
/// </summary>
/// <remarks>
///     A report generation request names the format in the query parameter <c>outputFormat</c>; without it the report
///     service renders <see cref="Pdf" />. The store response confirms the rendered format in
///     <see cref="ReportStoreResultDto.OutputFormat" />.
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter<ReportOutputFormatDto>))]
[Newtonsoft.Json.JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
public enum ReportOutputFormatDto
{
    /// <summary>
    ///     PDF without an archiving profile (default).
    /// </summary>
    Pdf = 0,

    /// <summary>
    ///     PDF for long-term archiving, profile PDF/A-2b.
    /// </summary>
    PdfA = 1,

    /// <summary>
    ///     Excel workbook (Office Open XML).
    /// </summary>
    Xlsx = 2,

    /// <summary>
    ///     Word document (Office Open XML).
    /// </summary>
    Docx = 3
}
