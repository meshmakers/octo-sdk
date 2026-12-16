using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Communication.Contracts.Hubs;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants;
using Meshmakers.Octo.Sdk.ServiceClient.CommunicationControllerServices;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;

namespace Sdk.ServiceClient.Tests.CommunicationControllerServices;

/// <summary>
///     AB#11118 — what <see cref="OperatorHubClient.DeclareSupportedWorkloadTypesAsync" /> puts on the wire. The
///     controller sends an agent host only to an operator whose declaration it received, so the hub method name and the
///     numeric kinds in the invocation are the contract; a wrong name would leave every operator "Adapter, Application,
///     AdapterPool only", a kind written as a name would not bind on the controller.
/// </summary>
public class OperatorHubClientDeclareTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private sealed class ProbeClient(OperatorHubClientOptions options)
        : OperatorHubClient(options, A.Fake<ILogger<OperatorHubClient>>(), new ServiceClientAccessToken(),
            A.Fake<IOperatorHubCallbacks>())
    {
        public HubConnection Connection => HubConnection;
    }

    [Fact]
    public async Task DeclareSupportedWorkloadTypes_InvokesTheHubMethodWithTheNumericKinds()
    {
        await using var hub = new LongPollingHubFake();
        var client = new ProbeClient(new OperatorHubClientOptions { EndpointUri = hub.BaseUri });
        try
        {
            await client.Connection.StartAsync(TestContext.Current.CancellationToken)
                .WaitAsync(Timeout, TestContext.Current.CancellationToken);

            await client.DeclareSupportedWorkloadTypesAsync([WorkloadTypeDto.AgentHost, WorkloadTypeDto.Adapter])
                .WaitAsync(Timeout, TestContext.Current.CancellationToken);

            using var invocation = JsonDocument.Parse(
                await hub.Invocation.WaitAsync(Timeout, TestContext.Current.CancellationToken));
            Assert.Equal(nameof(IOperatorHub.DeclareSupportedWorkloadTypesAsync),
                invocation.RootElement.GetProperty("target").GetString());
            Assert.Equal("[[3,0]]", invocation.RootElement.GetProperty("arguments").GetRawText());
        }
        finally
        {
            await client.StopAsync();
        }
    }

    /// <summary>
    ///     A minimal SignalR server on loopback with the long-polling transport and the JSON protocol: it answers the
    ///     negotiation and the handshake, records the first invocation and completes it.
    /// </summary>
    private sealed class LongPollingHubFake : IAsyncDisposable
    {
        private const char RecordSeparator = '\u001e';
        private const int BindAttempts = 5;
        private readonly HttpListener _listener;
        private readonly Channel<string> _toClient = Channel.CreateUnbounded<string>();
        private readonly TaskCompletionSource<string> _invocation =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _acceptLoop;
        private int _polls;

        public LongPollingHubFake()
        {
            (_listener, BaseUri) = StartListenerOnAFreePort();
            _acceptLoop = Task.Run(AcceptAsync);
        }

        /// <summary>
        /// Takes a free loopback port and binds the listener to it. Another process can take the port between the
        /// probe and the bind; that bind fails with <see cref="HttpListenerException"/>, and a new port is tried.
        /// </summary>
        private static (HttpListener Listener, string BaseUri) StartListenerOnAFreePort()
        {
            for (var attempt = 1; ; attempt++)
            {
                var probe = new TcpListener(IPAddress.Loopback, 0);
                probe.Start();
                var port = ((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();

                var baseUri = $"http://127.0.0.1:{port}/";
                var listener = new HttpListener();
                listener.Prefixes.Add(baseUri);
                try
                {
                    listener.Start();
                    return (listener, baseUri);
                }
                catch (HttpListenerException) when (attempt < BindAttempts)
                {
                    listener.Close();
                }
            }
        }

        public string BaseUri { get; }

        public Task<string> Invocation => _invocation.Task;

        public async ValueTask DisposeAsync()
        {
            _toClient.Writer.TryComplete();
            await _stop.CancelAsync();
            _listener.Close();
            try
            {
                await _acceptLoop;
            }
            catch (Exception)
            {
                // the listener was closed under the accept call
            }

            _stop.Dispose();
        }

        private async Task AcceptAsync()
        {
            while (!_stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception) when (_stop.IsCancellationRequested)
                {
                    return;
                }

                _ = Task.Run(() => HandleAsync(context));
            }
        }

        private async Task HandleAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            try
            {
                if (request.Url!.AbsolutePath.EndsWith("/negotiate", StringComparison.Ordinal))
                {
                    await WriteAsync(response, 200, "{\"connectionId\":\"c1\",\"connectionToken\":\"t1\"," +
                                                    "\"negotiateVersion\":1,\"availableTransports\":[{\"transport\":" +
                                                    "\"LongPolling\",\"transferFormats\":[\"Text\",\"Binary\"]}]}");
                    return;
                }

                switch (request.HttpMethod)
                {
                    case "GET" when Interlocked.Increment(ref _polls) == 1:
                        await WriteAsync(response, 200, string.Empty);
                        return;
                    case "GET":
                        try
                        {
                            var message = await _toClient.Reader.ReadAsync(_stop.Token);
                            await WriteAsync(response, 200, message);
                        }
                        catch (Exception) when (_stop.IsCancellationRequested || _toClient.Reader.Completion.IsCompleted)
                        {
                            await WriteAsync(response, 204, string.Empty);
                        }

                        return;
                    case "POST":
                        using (var reader = new StreamReader(request.InputStream, Encoding.UTF8))
                        {
                            OnFrames(await reader.ReadToEndAsync());
                        }

                        await WriteAsync(response, 200, string.Empty);
                        return;
                    default:
                        _toClient.Writer.TryComplete();
                        await WriteAsync(response, 202, string.Empty);
                        return;
                }
            }
            catch (Exception)
            {
                response.Abort();
            }
        }

        private void OnFrames(string body)
        {
            foreach (var frame in body.Split(RecordSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                using var document = JsonDocument.Parse(frame);
                var root = document.RootElement;
                if (root.TryGetProperty("protocol", out _))
                {
                    _toClient.Writer.TryWrite("{}" + RecordSeparator);
                    continue;
                }

                if (root.GetProperty("type").GetInt32() != 1)
                {
                    continue;
                }

                _invocation.TrySetResult(frame);
                if (root.TryGetProperty("invocationId", out var id))
                {
                    _toClient.Writer.TryWrite($"{{\"type\":3,\"invocationId\":\"{id.GetString()}\"}}" + RecordSeparator);
                }
            }
        }

        private static async Task WriteAsync(HttpListenerResponse response, int status, string body)
        {
            response.StatusCode = status;
            var bytes = Encoding.UTF8.GetBytes(body);
            response.ContentLength64 = bytes.Length;
            if (bytes.Length > 0)
            {
                response.ContentType = "application/json";
                await response.OutputStream.WriteAsync(bytes);
            }

            response.Close();
        }
    }
}
