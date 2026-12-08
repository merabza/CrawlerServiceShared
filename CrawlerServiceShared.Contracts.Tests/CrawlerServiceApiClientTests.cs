using System;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CrawlerServiceShared.Contracts.Errors;
using CrawlerServiceShared.Contracts.Tests.ApiClient;
using Microsoft.Extensions.Logging;
using Moq;
using SystemTools.SharedKernel;
using Xunit;

namespace CrawlerServiceShared.Contracts.Tests;

//CrawlerServiceApiClient over a recording fake HTTP transport. For every method the tests check the request it sends
//(HTTP method, route with query string, JSON body), the result it maps from a success and from an error response,
//whether it shows the server's progress messages (connects to the progress hub) and that it forwards cancellation.
//The client builds its own SignalR hub client from the server address, so the server address is a loopback stub
//that records the hub's negotiate requests (ProgressHubStub); the API requests go to the fake transport only.
//The tests of each route group are in CrawlerServiceApiClientTests.<group>.cs
public sealed partial class CrawlerServiceApiClientTests : IDisposable
{
    private const string ApiKey = "test-api-key";
    private const string ProgressHubNegotiatePath = "/recounter/messages/negotiate";

    //Query values with characters that must be escaped, and their escaped forms
    private const string BatchName = "news & blogs";
    private const string EscapedBatchName = "news%20%26%20blogs";
    private const string TaskName = "daily news";
    private const string EscapedTaskName = "daily%20news";
    private const string PageAddress = "https://example.com/news?page=1";
    private const string EscapedPageAddress = "https%3A%2F%2Fexample.com%2Fnews%3Fpage%3D1";
    private const string HostName = "example.com";
    private const string SchemeName = "https";

    //GetByName-type routes wrap the item into ApiNullableResult; a null value means "not found", not an error
    private const string NotFoundValueJson = """{"value":null}""";

    private static readonly CancellationToken CancelledToken = new(true);

    //a failure without a route-specific meaning, as a database problem on the service side
    private static readonly Error ServerError = Error.Failure("Database.Unavailable", "The database is not available");

    //ASP.NET Core's JSON settings (camelCase), as the service writes its responses
    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RecordingHttpMessageHandler _handler = new();
    private readonly HttpClient _httpClient;
    private readonly ProgressHubStub _progressHub = new();
    private readonly CrawlerServiceApiClient _sut;

    public CrawlerServiceApiClientTests()
    {
        _httpClient = new HttpClient(_handler, false);
        _sut = CreateClient(null, Mock.Of<ILogger>());
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _handler.Dispose();
        _progressHub.Dispose();
    }

    [Fact]
    public async Task Constructor_WithServer_SendsApiRequestsToThatServer()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetBatchesList();

        // Assert
        RecordedRequest request = Assert.Single(_handler.Requests);
        Assert.Equal(_progressHub.Server, request.Uri?.GetLeftPart(UriPartial.Authority));
    }

    [Fact]
    public async Task Constructor_WithApiKey_AddsApiKeyToApiRequests()
    {
        // Arrange
        CrawlerServiceApiClient sut = CreateClient(ApiKey, Mock.Of<ILogger>());
        RespondWith("[]");

        // Act
        await sut.GetBatchesList();

        // Assert
        AssertSentRequest(HttpMethod.Get, "/batches/list?apikey=" + ApiKey);
    }

    [Fact]
    public async Task Constructor_WithApiKey_ConnectsToProgressHubWithApiKey()
    {
        // Arrange
        CrawlerServiceApiClient sut = CreateClient(ApiKey, Mock.Of<ILogger>());

        // Act
        await sut.RunBatch(BatchName, ECrawlMode.CollectTexts, 0, 1);

        // Assert
        string requestTarget = Assert.Single(_progressHub.RequestTargets);
        Assert.StartsWith(ProgressHubNegotiatePath + "?", requestTarget);
        Assert.Contains("ApiKey=" + ApiKey, requestTarget);
    }

    [Fact]
    public async Task Constructor_WithLogger_LogsServerErrorsToThatLogger()
    {
        // Arrange
        var logger = new Mock<ILogger>();
        logger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);
        CrawlerServiceApiClient sut = CreateClient(null, logger.Object);
        RespondWithError(CrawlerServiceErrors.CrawlAlreadyRunning);

        // Act
        await sut.GetBatchesList();

        // Assert
        logger.Verify(
            l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    private CrawlerServiceApiClient CreateClient(string? apiKey, ILogger logger)
    {
        var httpClientFactory = new Mock<IHttpClientFactory>();
        httpClientFactory.Setup(factory => factory.CreateClient(It.IsAny<string>())).Returns(_httpClient);
        return new CrawlerServiceApiClient(logger, httpClientFactory.Object, _progressHub.Server, apiKey, false);
    }

    private static string FoundValueJson(string itemJson)
    {
        return "{\"value\":" + itemJson + "}";
    }

    private void RespondWith(string jsonBody)
    {
        _handler.RespondWith(HttpStatusCode.OK, jsonBody);
    }

    //the service answers a failed call with 400 Bad Request and the error array
    private void RespondWithError(Error error)
    {
        _handler.RespondWith(HttpStatusCode.BadRequest, JsonSerializer.Serialize(new[] { error }, WebJsonOptions));
    }

    private void AssertSentRequest(HttpMethod expectedMethod, string expectedPathAndQuery)
    {
        RecordedRequest request = Assert.Single(_handler.Requests);
        Assert.Equal(expectedMethod, request.Method);
        Assert.Equal(expectedPathAndQuery, request.Uri?.PathAndQuery);
        Assert.Null(request.Body);
    }

    private void AssertSentJsonRequest(HttpMethod expectedMethod, string expectedPathAndQuery,
        string expectedJsonBody)
    {
        RecordedRequest request = Assert.Single(_handler.Requests);
        Assert.Equal(expectedMethod, request.Method);
        Assert.Equal(expectedPathAndQuery, request.Uri?.PathAndQuery);
        Assert.Equal(MediaTypeNames.Application.Json, request.MediaType);
        Assert.Equal(expectedJsonBody, request.Body);
    }

    private static void AssertFailure(Error expectedError, Result result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
    }

    //the returned value, written as the service writes it, is the JSON the service sent
    private static void AssertReturned(string expectedJson, object? value)
    {
        Assert.Equal(expectedJson, JsonSerializer.Serialize(value, WebJsonOptions));
    }

    private void AssertConnectedToProgressHub()
    {
        string requestTarget = Assert.Single(_progressHub.RequestTargets);
        Assert.StartsWith(ProgressHubNegotiatePath, requestTarget);
    }

    private void AssertNotConnectedToProgressHub()
    {
        Assert.Empty(_progressHub.RequestTargets);
    }
}
