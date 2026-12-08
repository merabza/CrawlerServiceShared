using System;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerServiceShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace CrawlerServiceShared.Contracts.Tests;

//Crawler routes: RunBatch, PreCheck, RunTask, TestOnePage
public sealed partial class CrawlerServiceApiClientTests
{
    private const string PreCheckResultJson =
        """{"autoCreateNextPart":true,"hasOpenPart":false,"pageAlreadyAnalyzed":true}""";

    private static RunTaskRequest CreateRunTaskRequest()
    {
        return new RunTaskRequest
        {
            TaskName = TaskName, NewPartsCreateLimit = 5, CrawlMode = ECrawlMode.CountWords, ProgressDelaySeconds = 3
        };
    }

    private static TestOnePageRequest CreateTestOnePageRequest()
    {
        return new TestOnePageRequest
        {
            TaskName = TaskName,
            Url = PageAddress,
            DeleteContentForReanalyze = true,
            NewPartsCreateLimit = 5,
            CrawlMode = ECrawlMode.CountWords,
            ProgressDelaySeconds = 3
        };
    }

    [Theory]
    [InlineData(ECrawlMode.CollectTexts, "CollectTexts")]
    [InlineData(ECrawlMode.CountWords, "CountWords")]
    public async Task RunBatch_WithCrawlMode_PostsBatchNameModeAndLimitsInQuery(ECrawlMode crawlMode,
        string expectedCrawlModeName)
    {
        // Act
        await _sut.RunBatch(BatchName, crawlMode, 5, 3);

        // Assert
        AssertSentRequest(HttpMethod.Post,
            "/crawler/runbatch/?batchName=" + EscapedBatchName + "&crawlMode=" + expectedCrawlModeName +
            "&newPartsCreateLimit=5&progressDelaySeconds=3");
    }

    [Fact]
    public async Task RunBatch_WhenServerSucceeds_ReturnsSuccess()
    {
        // Arrange
        RespondWith("true");

        // Act
        Result result = await _sut.RunBatch(BatchName, ECrawlMode.CountWords, 5, 3);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RunBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.CrawlAlreadyRunning);

        // Act
        Result result = await _sut.RunBatch(BatchName, ECrawlMode.CountWords, 5, 3);

        // Assert
        AssertFailure(CrawlerServiceErrors.CrawlAlreadyRunning, result);
    }

    [Fact]
    public async Task RunBatch_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.RunBatch(BatchName, ECrawlMode.CountWords, 5, 3);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task RunBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.RunBatch(BatchName, ECrawlMode.CountWords, 5, 3, CancelledToken).AsTask());
    }

    [Fact]
    public async Task PreCheck_WithPageAddress_GetsPreCheckWithBatchNameAndUrl()
    {
        // Arrange
        RespondWith(PreCheckResultJson);

        // Act
        await _sut.PreCheck(BatchName, PageAddress);

        // Assert
        AssertSentRequest(HttpMethod.Get,
            "/crawler/precheck/?batchName=" + EscapedBatchName + "&url=" + EscapedPageAddress);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PreCheck_WithoutPageAddress_GetsPreCheckWithBatchNameOnly(string? pageAddress)
    {
        // Arrange
        RespondWith(PreCheckResultJson);

        // Act
        await _sut.PreCheck(BatchName, pageAddress);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/crawler/precheck/?batchName=" + EscapedBatchName);
    }

    [Fact]
    public async Task PreCheck_WhenServerSucceeds_ReturnsPreCheckResult()
    {
        // Arrange
        RespondWith(PreCheckResultJson);

        // Act
        Result<CrawlerPreCheckResult> result = await _sut.PreCheck(BatchName, PageAddress);

        // Assert
        AssertReturned(PreCheckResultJson, result.Value);
    }

    [Fact]
    public async Task PreCheck_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.BatchWithNameNotFound(BatchName));

        // Act
        Result<CrawlerPreCheckResult> result = await _sut.PreCheck(BatchName, PageAddress);

        // Assert
        AssertFailure(CrawlerServiceErrors.BatchWithNameNotFound(BatchName), result);
    }

    [Fact]
    public async Task PreCheck_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(PreCheckResultJson);

        // Act
        await _sut.PreCheck(BatchName, PageAddress);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task PreCheck_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.PreCheck(BatchName, PageAddress, CancelledToken));
    }

    [Fact]
    public async Task RunTask_WithRequest_PostsRequestAsJson()
    {
        // Act
        await _sut.RunTask(CreateRunTaskRequest());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/crawler/runtask",
            """{"TaskName":"daily news","NewPartsCreateLimit":5,"CrawlMode":1,"ProgressDelaySeconds":3}""");
    }

    [Fact]
    public async Task RunTask_WhenServerSucceeds_ReturnsSuccess()
    {
        // Arrange
        RespondWith("true");

        // Act
        Result result = await _sut.RunTask(CreateRunTaskRequest());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RunTask_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.TaskWithNameNotFound(TaskName));

        // Act
        Result result = await _sut.RunTask(CreateRunTaskRequest());

        // Assert
        AssertFailure(CrawlerServiceErrors.TaskWithNameNotFound(TaskName), result);
    }

    [Fact]
    public async Task RunTask_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.RunTask(CreateRunTaskRequest());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task RunTask_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.RunTask(CreateRunTaskRequest(), CancelledToken).AsTask());
    }

    [Fact]
    public async Task TestOnePage_WithRequest_PostsRequestAsJson()
    {
        // Act
        await _sut.TestOnePage(CreateTestOnePageRequest());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/crawler/testonepage",
            """{"TaskName":"daily news","Url":"https://example.com/news?page=1","DeleteContentForReanalyze":true,"NewPartsCreateLimit":5,"CrawlMode":1,"ProgressDelaySeconds":3}""");
    }

    [Fact]
    public async Task TestOnePage_WhenServerSucceeds_ReturnsSuccess()
    {
        // Arrange
        RespondWith("true");

        // Act
        Result result = await _sut.TestOnePage(CreateTestOnePageRequest());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task TestOnePage_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.ParseOnePageParametersNotCreated);

        // Act
        Result result = await _sut.TestOnePage(CreateTestOnePageRequest());

        // Assert
        AssertFailure(CrawlerServiceErrors.ParseOnePageParametersNotCreated, result);
    }

    [Fact]
    public async Task TestOnePage_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.TestOnePage(CreateTestOnePageRequest());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task TestOnePage_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.TestOnePage(CreateTestOnePageRequest(), CancelledToken).AsTask());
    }
}
