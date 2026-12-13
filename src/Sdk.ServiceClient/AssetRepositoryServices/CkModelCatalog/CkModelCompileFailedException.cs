using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants.Methods;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;

/// <summary>
///     The asset repository refused to import a CK model source draft (a zip of the <c>ConstructionKit/</c> folder) that
///     does not compile: REST <c>400</c> with the stable code <see cref="ErrorCode" />, or the same error of the bot's
///     import method <c>System.Bot/TenantRepository.ImportCk-1</c> (AB#10950). Nothing was imported.
///     <see cref="Errors" /> and <see cref="Warnings" /> are the findings as <c>Models/ValidateCk</c> reports them.
/// </summary>
[Serializable]
public class CkModelCompileFailedException : ServiceClientResultException
{
    /// <summary>The stable error code of the refusal.</summary>
    public const string ErrorCode = "CK_MODEL_COMPILE_FAILED";

    /// <summary>Error parameter of the import method with every compile error as JSON (AB#10950).</summary>
    public const string ErrorsParameter = "errors";

    /// <summary>Error parameter of the import method with every compile warning as JSON (AB#10950).</summary>
    public const string WarningsParameter = "warnings";

    /// <summary>Error parameter of the import method with the refused file name (AB#10950).</summary>
    public const string FileNameParameter = "fileName";

    /// <summary>Error parameter of the import method with the English detail of the refusal.</summary>
    public const string MessageParameter = "message";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    /// <summary>
    ///     Constructor
    /// </summary>
    /// <param name="detail">English explanation of the server (names the first errors)</param>
    /// <param name="fileName">The refused file, when the server named it</param>
    /// <param name="errors">Every compile error</param>
    /// <param name="warnings">Every compile warning</param>
    public CkModelCompileFailedException(string? detail, string? fileName,
        IReadOnlyList<CkModelValidationMessageDto> errors, IReadOnlyList<CkModelValidationMessageDto> warnings)
        : base(string.IsNullOrEmpty(detail) ? ErrorCode : $"{ErrorCode}: {detail}", HttpStatusCode.BadRequest)
    {
        Detail = detail;
        FileName = fileName;
        Errors = errors;
        Warnings = warnings;
    }

    /// <summary>English explanation of the server.</summary>
    public string? Detail { get; }

    /// <summary>The refused file, when the server named it.</summary>
    public string? FileName { get; }

    /// <summary>Every compile error (message number, level, file, element path, text, parameters).</summary>
    public IReadOnlyList<CkModelValidationMessageDto> Errors { get; }

    /// <summary>Every compiler warning; they do not make the draft invalid.</summary>
    public IReadOnlyList<CkModelValidationMessageDto> Warnings { get; }

    /// <summary>
    ///     Reads the problem details of a 400 answer of <c>Models/ImportCk</c>. Returns <c>null</c> when the body is not
    ///     the <see cref="ErrorCode" /> problem, so the caller falls back to the generic error. The body stays in
    ///     <see cref="ServiceClientResultException.ResponseContent" />.
    /// </summary>
    internal static CkModelCompileFailedException? TryParse(HttpStatusCode statusCode, string? content)
    {
        if (statusCode != HttpStatusCode.BadRequest || string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            var problem = JsonSerializer.Deserialize<Problem>(content, JsonOptions);
            if (problem == null || !string.Equals(problem.Code, ErrorCode, StringComparison.Ordinal))
            {
                return null;
            }

            return new CkModelCompileFailedException(problem.Detail, problem.FileName, problem.Errors ?? [],
                problem.Warnings ?? [])
            {
                ResponseContent = content
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    ///     AB#10950: the same exception from a <c>CK_MODEL_COMPILE_FAILED</c> error of <c>ImportCk-1</c>: the error
    ///     parameters <c>errors</c> and <c>warnings</c> carry the findings of the REST refusal as JSON, <c>fileName</c> the
    ///     file and <c>message</c> its English detail. Returns <c>null</c> for another code or when the error carries no
    ///     structured findings (an older bot service sends only the short texts of <c>details</c>).
    /// </summary>
    public static CkModelCompileFailedException? FromMethodError(CkMethodError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (!string.Equals(error.Code, ErrorCode, StringComparison.Ordinal) ||
            !error.Parameters.TryGetValue(ErrorsParameter, out var errorsJson) ||
            string.IsNullOrWhiteSpace(errorsJson))
        {
            return null;
        }

        try
        {
            var errors = JsonSerializer.Deserialize<List<CkModelValidationMessageDto>>(errorsJson, JsonOptions);
            if (errors == null || errors.Count == 0)
            {
                return null;
            }

            var warnings = error.Parameters.TryGetValue(WarningsParameter, out var warningsJson) &&
                           !string.IsNullOrWhiteSpace(warningsJson)
                ? JsonSerializer.Deserialize<List<CkModelValidationMessageDto>>(warningsJson, JsonOptions) ?? []
                : [];
            var detail = error.Parameters.TryGetValue(MessageParameter, out var message) ? message : error.Message;
            var fileName = error.Parameters.TryGetValue(FileNameParameter, out var name) ? name : null;
            return new CkModelCompileFailedException(detail, fileName, errors, warnings);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed class Problem
    {
        public string? Code { get; set; }
        public string? Detail { get; set; }
        public string? FileName { get; set; }
        public List<CkModelValidationMessageDto>? Errors { get; set; }
        public List<CkModelValidationMessageDto>? Warnings { get; set; }
    }
}
