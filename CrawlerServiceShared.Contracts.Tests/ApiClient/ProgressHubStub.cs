using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CrawlerServiceShared.Contracts.Tests.ApiClient;

//Stand-in for the service's progress messages hub. The API client creates its own SignalR hub client from the
//server address, so the tests use this loopback HTTP endpoint as the server address: it records the target
//(path and query) of every request it gets - the hub client's negotiate request - and answers 404 Not Found,
//so the hub connection fails at once and the API call goes on. API requests never reach it (fake transport)
internal sealed class ProgressHubStub : IDisposable
{
    private static readonly byte[] NotFoundResponse =
        Encoding.ASCII.GetBytes("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly ConcurrentQueue<string> _requestTargets = new();
    private readonly CancellationTokenSource _stopping = new();

    public ProgressHubStub()
    {
        _listener.Start();
        var endPoint = (IPEndPoint)_listener.LocalEndpoint;
        Server = new UriBuilder(Uri.UriSchemeHttp, endPoint.Address.ToString(), endPoint.Port).Uri
            .GetLeftPart(UriPartial.Authority);
        _ = AnswerRequests(_stopping.Token);
    }

    //Server address for the API client: scheme, host and port, without a trailing slash
    public string Server { get; }

    //Targets of the received requests, in the order of arrival
    public string[] RequestTargets => [.. _requestTargets];

    public void Dispose()
    {
        _stopping.Cancel();
        _listener.Dispose();
        _stopping.Dispose();
    }

    private async Task AnswerRequests(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using TcpClient client = await _listener.AcceptTcpClientAsync(cancellationToken);
                await AnswerRequest(client.GetStream(), cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            //the stub was disposed
        }
    }

    private async Task AnswerRequest(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);

        //request line: "METHOD target HTTP/1.1"
        string? requestLine = await reader.ReadLineAsync(cancellationToken);
        if (requestLine is null)
        {
            return;
        }

        //the headers end with an empty line; the negotiate request has no body
        string? headerLine;
        do
        {
            headerLine = await reader.ReadLineAsync(cancellationToken);
        } while (!string.IsNullOrEmpty(headerLine));

        _requestTargets.Enqueue(requestLine.Split(' ')[1]);
        await stream.WriteAsync(NotFoundResponse, cancellationToken);
    }
}
