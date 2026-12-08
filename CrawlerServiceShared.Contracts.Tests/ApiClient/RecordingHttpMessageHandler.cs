using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CrawlerServiceShared.Contracts.Tests.ApiClient;

//Fake HTTP transport for the API client: records every request and answers it with the canned response
//(200 OK with an empty body until RespondWith sets another one)
internal sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    private string _responseBody = string.Empty;
    private HttpStatusCode _responseStatusCode = HttpStatusCode.OK;

    public List<RecordedRequest> Requests { get; } = [];

    public void RespondWith(HttpStatusCode statusCode, string body)
    {
        _responseStatusCode = statusCode;
        _responseBody = body;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string? body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(request.Method, request.RequestUri,
            request.Content?.Headers.ContentType?.MediaType, body));

        return new HttpResponseMessage(_responseStatusCode)
        {
            Content = new StringContent(_responseBody, Encoding.UTF8, MediaTypeNames.Application.Json),
            RequestMessage = request
        };
    }
}
