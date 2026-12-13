using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.BotServices;

namespace Sdk.ServiceClient.Tests.BotServices;

public class BotServicesClientTests : IClassFixture<LoopbackHttpService>
{
    private readonly LoopbackHttpService _service;

    public BotServicesClientTests(LoopbackHttpService service)
    {
        _service = service;
        _service.Reset();
    }

    [Fact]
    public void ServiceUri_WithValidEndpointUri_ReturnsCorrectUri()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        var uri = client.ServiceUri;

        Assert.Equal("https://bot.example.com/system/v1", uri.ToString());
    }

    [Fact]
    public void ServiceUri_WithTrailingSlash_ReturnsCorrectUri()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com/"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        var uri = client.ServiceUri;

        Assert.Equal("https://bot.example.com/system/v1", uri.ToString());
    }

    [Fact]
    public void ServiceUri_NullEndpointUri_ThrowsServiceConfigurationMissingException()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = null
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        var exception = Assert.Throws<ServiceConfigurationMissingException>(() => client.ServiceUri);
        Assert.Contains("Bot services URI", exception.Message);
    }

    [Fact]
    public void ServiceUri_EmptyEndpointUri_ThrowsServiceConfigurationMissingException()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = ""
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        var exception = Assert.Throws<ServiceConfigurationMissingException>(() => client.ServiceUri);
        Assert.Contains("Bot services URI", exception.Message);
    }

    [Fact]
    public void ServiceUri_WhitespaceEndpointUri_ThrowsServiceConfigurationMissingException()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "   "
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        var exception = Assert.Throws<ServiceConfigurationMissingException>(() => client.ServiceUri);
        Assert.Contains("Bot services URI", exception.Message);
    }

    [Fact]
    public void ServiceUri_CalledMultipleTimes_ReturnsCachedValue()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        var uri1 = client.ServiceUri;
        var uri2 = client.ServiceUri;

        Assert.Same(uri1, uri2);
    }

    [Fact]
    public void Options_ReturnsProvidedOptions()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com",
            MaxTimeout = 50000
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        Assert.Same(options, client.Options);
        Assert.Equal(50000, client.Options.MaxTimeout);
    }

    [Fact]
    public void AccessToken_ReturnsProvidedAccessToken()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        Assert.Same(accessToken, client.AccessToken);
    }

    [Fact]
    public async Task RestoreRepositoryWithTusAsync_NonGzFile_ThrowsServiceClientException()
    {
        var tempFile = Path.GetTempFileName(); // Creates a .tmp file
        try
        {
            var options = new BotServiceClientOptions
            {
                EndpointUri = "https://bot.example.com"
            };
            var accessToken = A.Fake<IBotServiceClientAccessToken>();
            var client = new BotServicesClient(options, accessToken);

            var exception = await Assert.ThrowsAsync<ServiceClientException>(
                () => client.RestoreRepositoryWithTusAsync("tenant-1", "db-1", tempFile,
                    cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains("not a supported file", exception.Message);
            Assert.Contains(".tar.gz", exception.Message);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task RestoreRepositoryWithTusAsync_OctobakZip_PassesFileValidation()
    {
        // AB#5141: a dump taken with --include-archive-data is an '.octobak.zip'; the client must let it
        // through to the upload (which fails here on purpose: nothing listens on the endpoint).
        var tempFile = Path.Combine(Path.GetTempPath(), $"tenant-{Guid.NewGuid():N}.octobak.zip");
        await File.WriteAllBytesAsync(tempFile, [0x50, 0x4B, 0x05, 0x06], TestContext.Current.CancellationToken);
        try
        {
            var options = new BotServiceClientOptions
            {
                EndpointUri = "https://127.0.0.1:9"
            };
            var accessToken = A.Fake<IBotServiceClientAccessToken>();
            var client = new BotServicesClient(options, accessToken);

            var exception = await Record.ExceptionAsync(
                () => client.RestoreRepositoryWithTusAsync("tenant-1", "db-1", tempFile, restoreArchiveData: true,
                    cancellationToken: TestContext.Current.CancellationToken));

            Assert.NotNull(exception);
            Assert.DoesNotContain("not a supported file", exception.Message);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task RestoreRepositoryWithTusAsync_NonExistentFile_ThrowsFileNotFoundException()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => client.RestoreRepositoryWithTusAsync("tenant-1", "db-1", "/nonexistent/backup.gz",
                cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DownloadDumpToFileAsync_EmptyTenantId_ThrowsArgumentException()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => client.DownloadDumpToFileAsync("", "job-1", "/tmp/output.gz",
                cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DownloadDumpToFileAsync_EmptyJobId_ThrowsArgumentException()
    {
        var options = new BotServiceClientOptions
        {
            EndpointUri = "https://bot.example.com"
        };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        var client = new BotServicesClient(options, accessToken);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => client.DownloadDumpToFileAsync("tenant-1", "", "/tmp/output.gz",
                cancellationToken: TestContext.Current.CancellationToken));
    }

    // ── Tenant-scoped job routes (AB#5060) ────────────────────────────────
    //
    // The five tenant-addressed job verbs moved from system/v1/jobs/…?tenantId= to
    // {tenantId}/v1/jobs/…, because only a tenant in the route value is matched against the caller's
    // token by the service's transport tenant gate. The tenant comes from the method argument, which
    // changes per call — the operations that have no tenant route must stay where they are.

    private static BotServicesClient CreateClient(string? endpointUri)
    {
        var options = new BotServiceClientOptions { EndpointUri = endpointUri };
        var accessToken = A.Fake<IBotServiceClientAccessToken>();
        return new BotServicesClient(options, accessToken);
    }

    private static string CreateTempFile(string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + extension);
        File.WriteAllText(path, "payload");
        return path;
    }

    [Fact]
    public async Task StartDumpRepositoryAsync_PostsToTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.StartDumpRepositoryAsync("acme", true);

        Assert.Equal("POST /acme/v1/jobs/dump-repository?includeArchiveData=True", _service.SingleRequest());
    }

    [Fact]
    public async Task StartRunFixupScriptAsync_PostsToTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.StartRunFixupScriptAsync("acme");

        Assert.Equal("POST /acme/v1/jobs/run-fixup-scripts", _service.SingleRequest());
    }

    [Fact]
    public async Task StartExportArchiveDataAsync_PostsToTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.StartExportArchiveDataAsync("acme", "archive-1", null, null);

        Assert.Equal("POST /acme/v1/jobs/export-archive-data?archiveRtId=archive-1", _service.SingleRequest());
    }

    /// <summary>
    ///     The upload and the job start live in one method body and now address the <b>same</b> tenant
    ///     route, so both are pinned here — including their order, since the job start must carry the
    ///     id the upload returned.
    /// </summary>
    /// <remarks>
    ///     The sink used to be <c>system/v1/tus-upload</c> with the tenant as upload metadata, which
    ///     the service's transport gate never saw and which bound nothing: the file was stored flat
    ///     under its tus file id and no consumer read the metadata back. Since AB#5060 the upload is
    ///     tenant-routed and stored under the tenant's own directory. A regression to the system path
    ///     would be a silently ungated upload, which is why the URL shape is asserted rather than
    ///     just the outcome.
    /// </remarks>
    [Fact]
    public async Task RestoreRepositoryWithTusAsync_UploadsAndStartsTheJobOnTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);
        var backupFile = CreateTempFile(".gz");

        try
        {
            await client.RestoreRepositoryWithTusAsync("acme", "db-1", backupFile,
                cancellationToken: TestContext.Current.CancellationToken);
        }
        finally
        {
            File.Delete(backupFile);
        }

        Assert.Equal(new[]
        {
            "POST /acme/v1/tus-upload",
            $"HEAD /acme/v1/tus-upload/{LoopbackHttpService.TusFileId}",
            $"PATCH /acme/v1/tus-upload/{LoopbackHttpService.TusFileId}",
            $"POST /acme/v1/jobs/restore-from-upload?tusFileId={LoopbackHttpService.TusFileId}" +
            "&databaseName=db-1&restoreArchiveData=False"
        }, _service.Requests);
    }

    /// <summary>
    ///     The deliberate ownership override (AB#8672) reaches the restore job as a query parameter; a plain
    ///     restore (above) does not send it at all.
    /// </summary>
    [Fact]
    public async Task RestoreRepositoryWithTusAsync_WithOwnershipOverride_SendsTheOverrideToTheRestoreJob()
    {
        var client = CreateClient(_service.BaseUrl);
        var backupFile = CreateTempFile(".gz");

        try
        {
            await client.RestoreRepositoryWithTusAsync("acme", "db-1", backupFile, null, false, null,
                TestContext.Current.CancellationToken, overrideForeignOwnership: true);
        }
        finally
        {
            File.Delete(backupFile);
        }

        Assert.Equal(
            $"POST /acme/v1/jobs/restore-from-upload?tusFileId={LoopbackHttpService.TusFileId}" +
            "&databaseName=db-1&restoreArchiveData=False&overrideForeignOwnership=True",
            _service.Requests[^1]);
    }

    /// <summary>
    ///     The signature from before the ownership override (AB#8672) still exists, so assemblies compiled against the
    ///     older SDK still bind, and it restores without the override.
    /// </summary>
    [Fact]
    public async Task RestoreRepositoryWithTusAsync_PreOverrideSignature_StillExists_AndSendsNoOverride()
    {
        var parameterTypes = new[]
        {
            typeof(string), typeof(string), typeof(string), typeof(string), typeof(bool), typeof(Action<double>),
            typeof(CancellationToken)
        };
        Assert.NotNull(typeof(IBotServicesClient).GetMethod(nameof(IBotServicesClient.RestoreRepositoryWithTusAsync),
            parameterTypes));
        Assert.NotNull(typeof(BotServicesClient).GetMethod(nameof(BotServicesClient.RestoreRepositoryWithTusAsync),
            parameterTypes));

        // Short calls (and the mock setups of consumers written for them) keep binding to the old signature: it
        // keeps its defaults, and the overload with the override has no optional parameter.
        var oldSignature = typeof(IBotServicesClient).GetMethod(nameof(IBotServicesClient.RestoreRepositoryWithTusAsync),
            parameterTypes)!;
        Assert.All(oldSignature.GetParameters().Skip(3), p => Assert.True(p.IsOptional, p.Name));
        var overrideSignature = typeof(IBotServicesClient).GetMethod(
            nameof(IBotServicesClient.RestoreRepositoryWithTusAsync), [.. parameterTypes, typeof(bool)])!;
        Assert.DoesNotContain(overrideSignature.GetParameters(), p => p.IsOptional);

        IBotServicesClient client = CreateClient(_service.BaseUrl);
        var backupFile = CreateTempFile(".gz");

        try
        {
            // Every argument of the old signature: binds to it, not to the overload with the override.
            await client.RestoreRepositoryWithTusAsync("acme", "db-1", backupFile, null, false, null,
                TestContext.Current.CancellationToken);
        }
        finally
        {
            File.Delete(backupFile);
        }

        Assert.Equal(
            $"POST /acme/v1/jobs/restore-from-upload?tusFileId={LoopbackHttpService.TusFileId}" +
            "&databaseName=db-1&restoreArchiveData=False",
            _service.Requests[^1]);
    }

    /// <summary>
    ///     The ownership override (AB#8672) also reaches the restore job when the upload and the start are separate
    ///     calls (AB#8447); both features met on main without each other (AB#8885).
    /// </summary>
    [Fact]
    public async Task StartRestoreFromUploadAsync_WithOwnershipOverride_SendsTheOverrideToTheRestoreJob()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.StartRestoreFromUploadAsync("acme", "tus-9", "db-1", null, false,
            overrideForeignOwnership: true);

        Assert.Equal(
            "POST /acme/v1/jobs/restore-from-upload?tusFileId=tus-9" +
            "&databaseName=db-1&restoreArchiveData=False&overrideForeignOwnership=True",
            _service.Requests[^1]);
    }

    /// <summary>
    ///     A start from an upload without the override does not send it at all, so older bot services see the request
    ///     unchanged; short calls keep binding to the signature from AB#8447 (AB#8885).
    /// </summary>
    [Fact]
    public async Task StartRestoreFromUploadAsync_WithoutOverride_SendsNoOverride_AndKeepsTheShortSignature()
    {
        var parameterTypes = new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(bool) };
        var shortSignature = typeof(IBotServicesClient).GetMethod(
            nameof(IBotServicesClient.StartRestoreFromUploadAsync), parameterTypes)!;
        Assert.All(shortSignature.GetParameters().Skip(3), p => Assert.True(p.IsOptional, p.Name));
        var overrideSignature = typeof(IBotServicesClient).GetMethod(
            nameof(IBotServicesClient.StartRestoreFromUploadAsync), [.. parameterTypes, typeof(bool)])!;
        Assert.DoesNotContain(overrideSignature.GetParameters(), p => p.IsOptional);

        IBotServicesClient client = CreateClient(_service.BaseUrl);

        await client.StartRestoreFromUploadAsync("acme", "tus-9", "db-1", restoreArchiveData: true);

        Assert.Equal(
            "POST /acme/v1/jobs/restore-from-upload?tusFileId=tus-9&databaseName=db-1&restoreArchiveData=True",
            _service.Requests[^1]);
    }

    /// <inheritdoc cref="RestoreRepositoryWithTusAsync_UploadsAndStartsTheJobOnTheTenantRoute" />
    [Fact]
    public async Task StartImportArchiveDataWithTusAsync_UploadsAndStartsTheJobOnTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);
        var exportFile = CreateTempFile(".zip");

        try
        {
            await client.StartImportArchiveDataWithTusAsync("acme", "archive-1", exportFile,
                ArchiveImportMode.Upsert,
                cancellationToken: TestContext.Current.CancellationToken);
        }
        finally
        {
            File.Delete(exportFile);
        }

        Assert.Equal(new[]
        {
            "POST /acme/v1/tus-upload",
            $"HEAD /acme/v1/tus-upload/{LoopbackHttpService.TusFileId}",
            $"PATCH /acme/v1/tus-upload/{LoopbackHttpService.TusFileId}",
            "POST /acme/v1/jobs/import-archive-data-from-upload?archiveRtId=archive-1" +
            $"&tusFileId={LoopbackHttpService.TusFileId}&mode=Upsert"
        }, _service.Requests);
    }

    /// <summary>
    ///     The tenant segment is built from a caller-supplied argument, and <see cref="Uri" /> normalises
    ///     dot segments — an unescaped value could walk straight back out into <c>system/v1</c>, which is
    ///     the scope the route exists to establish.
    /// </summary>
    [Fact]
    public async Task StartDumpRepositoryAsync_TenantIdWithPathSeparators_CannotEscapeTheTenantSegment()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.StartDumpRepositoryAsync("../system");

        Assert.StartsWith("POST /..%2Fsystem/v1/jobs/dump-repository", _service.SingleRequest());
    }

    // ── Operations without a tenant route stay system-scoped ──────────────

    [Fact]
    public void ServiceUri_StaysSystemScoped()
    {
        var client = CreateClient("https://bot.example.com");

        Assert.Equal("https://bot.example.com/system/v1", client.ServiceUri.ToString());
    }

    [Fact]
    public async Task GetImportJobStatus_StaysOnTheSystemRoute()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.GetImportJobStatus("job-1");

        Assert.Equal("GET /system/v1/jobs?id=job-1", _service.SingleRequest());
    }

    // AB#10948: the job status is the deprecated job API (BotJobs1); every read is reported, without tenant or job id.
    [Fact]
    public async Task GetImportJobStatus_RaisesTheDeprecationEvent()
    {
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);

        await client.GetImportJobStatus("job-1");

        var raised = Assert.Single(events);
        Assert.Equal("GET system/v1/jobs", raised.Endpoint);
        Assert.DoesNotContain("job-1", raised.ToString(), StringComparison.Ordinal);
        Assert.Contains("deprecated", raised.ToString(), StringComparison.Ordinal);
        Assert.Contains("BotJobs1", raised.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetImportJobStatus_ReadsTheRestoreOutcome()
    {
        _service.RespondWith("/system/v1/jobs", 200,
            """
            {"id":"job-1","status":"Succeeded","outcome":"SucceededWithWarnings",
             "failedArchives":[{"archiveRtId":"6700000000000000000000b1","reason":"copy failed"}],
             "notCheckedRollups":[
               {"rollupRtId":"6700000000000000000000a1","cause":"ArchiveFailed","reason":"archive failed","isBlocking":true},
               {"rollupRtId":"6700000000000000000000a2","cause":"NeverActivated","reason":"never activated","isBlocking":false}]}
            """);
        var client = CreateClient(_service.BaseUrl);

        var job = await client.GetImportJobStatus("job-1");

        Assert.Equal("SucceededWithWarnings", job.Outcome);
        Assert.True(job.HasWarnings);
        Assert.Equal("6700000000000000000000b1", Assert.Single(job.FailedArchives!).ArchiveRtId);
        Assert.Equal(2, job.NotCheckedRollups!.Count);
        Assert.True(job.NotCheckedRollups[0].IsBlocking);
        Assert.False(job.NotCheckedRollups[1].IsBlocking);
    }

    [Fact]
    public async Task GetImportJobStatus_OlderBotWithoutOutcome_HasNoWarnings()
    {
        _service.RespondWith("/system/v1/jobs", 200, """{"id":"job-1","status":"Succeeded"}""");
        var client = CreateClient(_service.BaseUrl);

        var job = await client.GetImportJobStatus("job-1");

        Assert.Null(job.Outcome);
        Assert.False(job.HasWarnings);
    }

    [Fact]
    public async Task GetImportJobStatus_ReadsEachWarning()
    {
        _service.RespondWith("/system/v1/jobs", 200,
            """
            {"id":"job-1","status":"Succeeded","outcome":"SucceededWithWarnings",
             "reason":"First warning. Second warning.",
             "warnings":["First warning.","Second warning."]}
            """);
        var client = CreateClient(_service.BaseUrl);

        var job = await client.GetImportJobStatus("job-1");

        Assert.Equal(["First warning.", "Second warning."], job.Warnings);
        Assert.True(job.HasWarnings);
    }

    [Fact]
    public async Task GetImportJobStatus_JobWithoutWarnings_HasAnEmptyList()
    {
        _service.RespondWith("/system/v1/jobs", 200,
            """{"id":"job-1","status":"Succeeded","outcome":"Succeeded","warnings":[]}""");
        var client = CreateClient(_service.BaseUrl);

        var job = await client.GetImportJobStatus("job-1");

        Assert.NotNull(job.Warnings);
        Assert.Empty(job.Warnings);
        Assert.False(job.HasWarnings);
    }

    [Fact]
    public async Task GetImportJobStatus_OlderBotWithoutWarningsField_KeepsTheReasonAndNullWarnings()
    {
        _service.RespondWith("/system/v1/jobs", 200,
            """{"id":"job-1","status":"Succeeded","outcome":"SucceededWithWarnings","reason":"Run ClearCache."}""");
        var client = CreateClient(_service.BaseUrl);

        var job = await client.GetImportJobStatus("job-1");

        Assert.Null(job.Warnings);
        Assert.Equal("Run ClearCache.", job.Reason);
        Assert.True(job.HasWarnings);
    }

    [Fact]
    public void JobDto_WarningsWithoutOutcome_HasWarnings()
    {
        var job = new JobDto { Status = "Succeeded", Warnings = ["Run ClearCache."] };

        Assert.True(job.HasWarnings);
    }

    [Fact]
    public void JobDto_OnlyInformationalNotChecked_HasNoWarnings()
    {
        var job = new JobDto
        {
            Status = "Succeeded",
            NotCheckedRollups = [new JobNotCheckedRollupDto("r1", "NeverActivated", "never activated", false)]
        };

        Assert.False(job.HasWarnings);
    }

    // AB#10948: the download uses the tenant route (AB#5070); the deprecated system route only as a fallback for a
    // service that answers 404 or 405 there, and that fallback is reported.
    [Fact]
    public async Task DownloadExportRtResultAsync_UsesTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);

#pragma warning disable CS0618 // the obsolete overload must keep routing correctly until it is removed
        await client.DownloadExportRtResultAsync("acme", "job-1");
#pragma warning restore CS0618

        Assert.Equal("GET /acme/v1/jobs/download?id=job-1", _service.SingleRequest());
        Assert.Empty(events);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(405)]
    public async Task DownloadExportRtResultAsync_TenantRouteMissing_FallsBackToTheSystemRoute(int statusCode)
    {
        _service.RespondWith("/acme/v1/jobs/download", statusCode, "");
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);

#pragma warning disable CS0618 // the obsolete overload must keep routing correctly until it is removed
        await client.DownloadExportRtResultAsync("acme", "job-1");
#pragma warning restore CS0618

        Assert.Equal(["GET /acme/v1/jobs/download?id=job-1", "GET /system/v1/jobs/download?tenantId=acme&id=job-1"],
            _service.Requests);
        Assert.Equal("GET system/v1/jobs/download", Assert.Single(events).Endpoint);
    }

    [Fact]
    public async Task DownloadExportRtResultAsync_TenantRouteForbidden_DoesNotFallBack()
    {
        _service.RespondWith("/acme/v1/jobs/download", 403, "");
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);

#pragma warning disable CS0618 // the obsolete overload must keep routing correctly until it is removed
        await Assert.ThrowsAnyAsync<Exception>(() => client.DownloadExportRtResultAsync("acme", "job-1"));
#pragma warning restore CS0618

        Assert.Equal("GET /acme/v1/jobs/download?id=job-1", _service.SingleRequest());
        Assert.Empty(events);
    }

    [Fact]
    public async Task DownloadDumpToFileAsync_UsesTheTenantRoute()
    {
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);
        var outputFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            await client.DownloadDumpToFileAsync("acme", "job-1", outputFile,
                cancellationToken: TestContext.Current.CancellationToken);
        }
        finally
        {
            File.Delete(outputFile);
        }

        Assert.Equal("GET /acme/v1/jobs/download?id=job-1", _service.SingleRequest());
        Assert.Empty(events);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(405)]
    public async Task DownloadDumpToFileAsync_TenantRouteMissing_FallsBackToTheSystemRoute(int statusCode)
    {
        _service.RespondWith("/acme/v1/jobs/download", statusCode, "");
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);
        var outputFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            await client.DownloadDumpToFileAsync("acme", "job-1", outputFile,
                cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(File.Exists(outputFile));
        }
        finally
        {
            File.Delete(outputFile);
        }

        Assert.Equal(["GET /acme/v1/jobs/download?id=job-1", "GET /system/v1/jobs/download?tenantId=acme&id=job-1"],
            _service.Requests);
        var raised = Assert.Single(events);
        Assert.Equal("GET system/v1/jobs/download", raised.Endpoint);
        Assert.DoesNotContain("acme", raised.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DownloadDumpToFileAsync_TenantRouteForbidden_DoesNotFallBack_AndLeavesNoFile()
    {
        _service.RespondWith("/acme/v1/jobs/download", 403, "");
        var client = CreateClient(_service.BaseUrl);
        var events = new List<BotDeprecatedEndpointEventArgs>();
        client.DeprecatedEndpointUsed += (_, e) => events.Add(e);
        var outputFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        await Assert.ThrowsAsync<HttpRequestException>(() => client.DownloadDumpToFileAsync("acme", "job-1",
            outputFile, cancellationToken: TestContext.Current.CancellationToken));

        Assert.False(File.Exists(outputFile));
        Assert.Equal("GET /acme/v1/jobs/download?id=job-1", _service.SingleRequest());
        Assert.Empty(events);
    }

    [Fact]
    public async Task DownloadDumpToFileAsync_EscapesTheTenantSegment()
    {
        var client = CreateClient(_service.BaseUrl);
        var outputFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            await client.DownloadDumpToFileAsync("../system", "job-1", outputFile,
                cancellationToken: TestContext.Current.CancellationToken);
        }
        finally
        {
            File.Delete(outputFile);
        }

        Assert.StartsWith("GET /..%2Fsystem/v1/jobs/download", _service.SingleRequest());
    }

    [Fact]
    public async Task ReconfigureLogLevelAsync_StaysOnTheSystemRoute()
    {
        var client = CreateClient(_service.BaseUrl);

        await client.ReconfigureLogLevelAsync("Microsoft.*", LogLevelDto.Debug, LogLevelDto.Error);

        Assert.Equal(
            "POST /system/v1/diagnostics/reconfigureLogLevel?loggerName=Microsoft.*&minLogLevel=Debug&maxLogLevel=Error",
            _service.SingleRequest());
    }
}
