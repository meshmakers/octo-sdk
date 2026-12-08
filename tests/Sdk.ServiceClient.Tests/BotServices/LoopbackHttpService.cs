using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Sdk.ServiceClient.Tests.BotServices;

/// <summary>
///     A minimal in-process HTTP endpoint that records what it is sent and answers with just enough for
///     the bot services client to complete: a canned JSON body for the REST calls, and the create / head /
///     patch handshake of the tus resumable upload protocol for the two upload flows.
/// </summary>
/// <remarks>
///     <para>
///         The routing decisions of <c>BotServicesClient</c> — which URL a call uses, and whether the
///         tenant travels in the path or in a <c>tenantId</c> query parameter — are only observable on the
///         wire: <c>ServiceClient</c> constructs its own <c>RestClient</c>, so there is no message handler
///         to substitute, and the tus flows go out over a bare <c>HttpClient</c> entirely. Asserting on
///         <c>ServiceUri</c> would miss every call that deliberately does <i>not</i> use it, which after
///         AB#5060 is most of them. Binding a loopback listener is the smallest thing that proves the URL.
///     </para>
///     <para>
///         The endpoint is a raw <see cref="TcpListener" /> that reads the HTTP/1.1 request itself, so
///         <see cref="Requests" /> holds the request target exactly as the client sent it. It is deliberately
///         not <c>System.Net.HttpListener</c>: on Windows that runs on HTTP.sys, which refuses an
///         encoded slash (<c>%2F</c>) in the path with 403 before any handler sees the request, so the tests
///         proving that a tenant id like <c>../system</c> stays one escaped segment failed there while the
///         managed listener on Linux accepted it. Every response closes its connection, which keeps the
///         parser to one request per connection.
///     </para>
///     <para>
///         Used as an xUnit class fixture, i.e. one listener for the whole test class, with
///         <see cref="Reset" /> between tests.
///     </para>
/// </remarks>
public sealed class LoopbackHttpService : IDisposable
{
    /// <summary>The tus file id handed out by the fake upload sink.</summary>
    public const string TusFileId = "tus-file-1";

    /// <summary>
    ///     Canned body, shaped to satisfy every DTO the client deserialises here: <c>JobResponseDto</c>
    ///     (<c>jobId</c>) for the job starts and <c>JobDto</c> (<c>id</c>, <c>status</c>) for the status
    ///     read. One body keeps the fixture shareable across the whole class.
    /// </summary>
    private static readonly byte[] Payload =
        Encoding.UTF8.GetBytes("""{"jobId":"job-1","id":"job-1","status":"Succeeded"}""");

    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly List<string> _requests = [];
    private readonly List<string> _bodies = [];
    private readonly Lock _sync = new();
    private readonly Dictionary<string, (int StatusCode, string Body)> _responses = new(StringComparer.Ordinal);

    public LoopbackHttpService()
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        BaseUrl = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/";

        _ = Task.Run(AcceptLoopAsync);
    }

    /// <summary>Base address to configure the client under test with.</summary>
    public string BaseUrl { get; }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
    }

    /// <summary>
    ///     Method, path and query of the requests received so far, in arrival order, as they stand in the request
    ///     line, e.g. <c>POST /acme/v1/jobs/dump-repository?includeArchiveData=True</c>.
    /// </summary>
    public IReadOnlyList<string> Requests
    {
        get
        {
            lock (_sync)
            {
                return _requests.ToArray();
            }
        }
    }

    /// <summary>
    ///     Bodies of the POST requests received so far (except the tus create handshake), decoded as UTF-8; a multipart
    ///     body keeps its boundaries and form members readable (AB#6966).
    /// </summary>
    public IReadOnlyList<string> Bodies
    {
        get
        {
            lock (_sync)
            {
                return _bodies.ToArray();
            }
        }
    }

    /// <summary>Drops the recorded requests. Call at the start of every test sharing this fixture.</summary>
    public void Reset()
    {
        lock (_sync)
        {
            _requests.Clear();
            _bodies.Clear();
            _responses.Clear();
        }
    }

    /// <summary>
    ///     Answers requests to <paramref name="absolutePath" /> (any method) with <paramref name="statusCode" />
    ///     and the JSON <paramref name="body" /> instead of the default payload. Cleared by <see cref="Reset" />.
    /// </summary>
    public void RespondWith(string absolutePath, int statusCode, string body)
    {
        lock (_sync)
        {
            _responses[absolutePath] = (statusCode, body);
        }
    }

    /// <summary>Returns the single request received, failing the test when there is not exactly one.</summary>
    public string SingleRequest()
    {
        var requests = Requests;
        Assert.Single(requests);
        return requests[0];
    }

    private async Task AcceptLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            TcpClient tcp;
            try
            {
                tcp = await _listener.AcceptTcpClientAsync(_stop.Token);
            }
            catch (Exception)
            {
                // Listener stopped while waiting — that is how the loop ends.
                return;
            }

            _ = Task.Run(() => ServeConnectionAsync(tcp));
        }
    }

    private async Task ServeConnectionAsync(TcpClient tcp)
    {
        using (tcp)
        {
            try
            {
                var stream = tcp.GetStream();
                var reader = new ConnectionReader(stream);
                var request = await ReadRequestAsync(reader, stream, _stop.Token);
                if (request is null)
                {
                    return;
                }

                lock (_sync)
                {
                    _requests.Add($"{request.Method} {request.Target}");
                    if (request is { Method: "POST", HasEntityBody: true } &&
                        !request.Path.EndsWith("/tus-upload", StringComparison.Ordinal))
                    {
                        _bodies.Add(Encoding.UTF8.GetString(request.Body));
                    }
                }

                await RespondAsync(stream, request, _stop.Token);
                tcp.Client.Shutdown(SocketShutdown.Send);
            }
            catch (Exception)
            {
                // A client that gave up mid-request or mid-response must not take the listener down.
            }
        }
    }

    private static async Task<HttpRequest?> ReadRequestAsync(ConnectionReader reader, NetworkStream stream,
        CancellationToken cancellationToken)
    {
        var requestLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrEmpty(requestLine))
        {
            return null;
        }

        // METHOD SP request-target SP HTTP-version
        var parts = requestLine.Split(' ');
        if (parts.Length != 3)
        {
            return null;
        }

        var method = parts[0];
        var target = parts[1];
        if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            // Absolute form (only sent to a proxy): keep what a server sees as path and query.
            target = new Uri(target).PathAndQuery;
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                return null;
            }

            if (line.Length == 0)
            {
                break;
            }

            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
        }

        if (headers.TryGetValue("Expect", out var expect) &&
            expect.Equals("100-continue", StringComparison.OrdinalIgnoreCase))
        {
            await stream.WriteAsync("HTTP/1.1 100 Continue\r\n\r\n"u8.ToArray(), cancellationToken);
        }

        byte[] body;
        bool hasEntityBody;
        if (headers.TryGetValue("Transfer-Encoding", out var transferEncoding) &&
            transferEncoding.Contains("chunked", StringComparison.OrdinalIgnoreCase))
        {
            body = await ReadChunkedBodyAsync(reader, cancellationToken);
            hasEntityBody = true;
        }
        else if (headers.TryGetValue("Content-Length", out var contentLength) &&
                 long.TryParse(contentLength, NumberStyles.None, CultureInfo.InvariantCulture, out var length) &&
                 length > 0)
        {
            body = await reader.ReadBytesAsync(checked((int)length), cancellationToken);
            hasEntityBody = true;
        }
        else
        {
            body = [];
            hasEntityBody = false;
        }

        var query = target.IndexOf('?', StringComparison.Ordinal);
        var path = query < 0 ? target : target[..query];
        return new HttpRequest(method, target, path, body, hasEntityBody);
    }

    private static async Task<byte[]> ReadChunkedBodyAsync(ConnectionReader reader,
        CancellationToken cancellationToken)
    {
        using var body = new MemoryStream();
        while (true)
        {
            var sizeLine = await reader.ReadLineAsync(cancellationToken)
                           ?? throw new IOException("Connection closed inside a chunked body.");
            var extension = sizeLine.IndexOf(';', StringComparison.Ordinal);
            var size = int.Parse(extension < 0 ? sizeLine : sizeLine[..extension], NumberStyles.HexNumber,
                CultureInfo.InvariantCulture);
            if (size == 0)
            {
                // Trailer section up to the empty line.
                while (!string.IsNullOrEmpty(await reader.ReadLineAsync(cancellationToken)))
                {
                }

                return body.ToArray();
            }

            body.Write(await reader.ReadBytesAsync(size, cancellationToken));
            await reader.ReadLineAsync(cancellationToken); // CRLF after the chunk data
        }
    }

    private async Task RespondAsync(NetworkStream stream, HttpRequest request, CancellationToken cancellationToken)
    {
        var path = request.Path;

        // tus: create returns 201 plus the file location the client then PATCHes to.
        if (request.Method == "POST" && path.EndsWith("/tus-upload", StringComparison.Ordinal))
        {
            await WriteResponseAsync(stream, request, (int)HttpStatusCode.Created,
                [
                    ("Tus-Resumable", "1.0.0"),
                    ("Location", $"{BaseUrl.TrimEnd('/')}{path}/{TusFileId}")
                ], null, [], cancellationToken);
            return;
        }

        // tus: the client asks for the current offset before it starts sending.
        if (request.Method == "HEAD")
        {
            await WriteResponseAsync(stream, request, (int)HttpStatusCode.OK,
                [("Tus-Resumable", "1.0.0"), ("Upload-Offset", "0"), ("Cache-Control", "no-store")], null, [],
                cancellationToken);
            return;
        }

        // tus: the upload itself is acknowledged with the new offset.
        if (request.Method == "PATCH")
        {
            await WriteResponseAsync(stream, request, (int)HttpStatusCode.NoContent,
                [
                    ("Tus-Resumable", "1.0.0"),
                    ("Upload-Offset", request.Body.Length.ToString(CultureInfo.InvariantCulture))
                ], null, [], cancellationToken);
            return;
        }

        (int StatusCode, string Body) configured;
        bool hasConfigured;
        lock (_sync)
        {
            hasConfigured = _responses.TryGetValue(path, out configured);
        }

        if (hasConfigured)
        {
            await WriteResponseAsync(stream, request, configured.StatusCode, [], "application/json",
                Encoding.UTF8.GetBytes(configured.Body), cancellationToken);
            return;
        }

        await WriteResponseAsync(stream, request, (int)HttpStatusCode.OK, [], "application/json", Payload,
            cancellationToken);
    }

    private static async Task WriteResponseAsync(NetworkStream stream, HttpRequest request, int statusCode,
        (string Name, string Value)[] headers, string? contentType, byte[] body, CancellationToken cancellationToken)
    {
        // 204 and 304 carry no body and no Content-Length (RFC 9110 8.6); a HEAD reply sends its headers but no body.
        var bodyAllowed = statusCode != (int)HttpStatusCode.NoContent && statusCode != (int)HttpStatusCode.NotModified;

        var head = new StringBuilder();
        head.Append(CultureInfo.InvariantCulture, $"HTTP/1.1 {statusCode} {(HttpStatusCode)statusCode}\r\n");
        foreach (var (name, value) in headers)
        {
            head.Append(CultureInfo.InvariantCulture, $"{name}: {value}\r\n");
        }

        if (bodyAllowed)
        {
            if (contentType is not null)
            {
                head.Append(CultureInfo.InvariantCulture, $"Content-Type: {contentType}\r\n");
            }

            head.Append(CultureInfo.InvariantCulture, $"Content-Length: {body.Length}\r\n");
        }

        head.Append("Connection: close\r\n\r\n");

        await stream.WriteAsync(Encoding.ASCII.GetBytes(head.ToString()), cancellationToken);
        if (bodyAllowed && request.Method != "HEAD" && body.Length > 0)
        {
            await stream.WriteAsync(body, cancellationToken);
        }

        await stream.FlushAsync(cancellationToken);
    }

    private sealed record HttpRequest(string Method, string Target, string Path, byte[] Body, bool HasEntityBody);

    /// <summary>Buffered reads of CRLF-terminated lines and exact byte counts from one connection.</summary>
    private sealed class ConnectionReader(Stream stream)
    {
        private readonly byte[] _buffer = new byte[16 * 1024];
        private int _start;
        private int _end;

        /// <summary>Reads one line without its CRLF; null when the connection closed before any byte of it.</summary>
        public async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            using var line = new MemoryStream();
            while (true)
            {
                for (var i = _start; i < _end; i++)
                {
                    if (_buffer[i] != (byte)'\n')
                    {
                        continue;
                    }

                    line.Write(_buffer, _start, i - _start);
                    _start = i + 1;
                    var bytes = line.ToArray();
                    var length = bytes.Length > 0 && bytes[^1] == (byte)'\r' ? bytes.Length - 1 : bytes.Length;
                    return Encoding.ASCII.GetString(bytes, 0, length);
                }

                line.Write(_buffer, _start, _end - _start);
                _start = _end;
                if (!await FillAsync(cancellationToken))
                {
                    return line.Length == 0 ? null : throw new IOException("Connection closed inside a line.");
                }
            }
        }

        /// <summary>Reads exactly <paramref name="count" /> bytes.</summary>
        public async Task<byte[]> ReadBytesAsync(int count, CancellationToken cancellationToken)
        {
            var result = new byte[count];
            var filled = 0;
            while (filled < count)
            {
                if (_start == _end && !await FillAsync(cancellationToken))
                {
                    throw new IOException("Connection closed inside a body.");
                }

                var take = Math.Min(count - filled, _end - _start);
                Array.Copy(_buffer, _start, result, filled, take);
                _start += take;
                filled += take;
            }

            return result;
        }

        private async Task<bool> FillAsync(CancellationToken cancellationToken)
        {
            _start = 0;
            _end = await stream.ReadAsync(_buffer, cancellationToken);
            return _end > 0;
        }
    }
}
