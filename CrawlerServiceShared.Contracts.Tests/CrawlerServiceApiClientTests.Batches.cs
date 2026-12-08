using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerServiceShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace CrawlerServiceShared.Contracts.Tests;

//Batch routes: list, get by name, create, update, delete, and the hosts of a batch
public sealed partial class CrawlerServiceApiClientTests
{
    private const string BatchJson =
        """{"batchId":7,"batchName":"weekly news","isOpen":true,"autoCreateNextPart":false}""";

    private const string BatchDtoJson =
        """{"BatchId":7,"BatchName":"weekly news","IsOpen":true,"AutoCreateNextPart":false}""";

    private static BatchDto CreateBatchDto()
    {
        return new BatchDto { BatchId = 7, BatchName = "weekly news", IsOpen = true, AutoCreateNextPart = false };
    }

    private static HostByBatchRequest CreateHostByBatchRequest()
    {
        return new HostByBatchRequest { BatchName = "weekly news", SchemeName = SchemeName, HostName = HostName };
    }

    [Fact]
    public async Task GetBatchesList_Always_SendsGetToBatchesListRoute()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetBatchesList();

        // Assert
        AssertSentRequest(HttpMethod.Get, "/batches/list");
    }

    [Fact]
    public async Task GetBatchesList_WhenServerReturnsBatches_ReturnsThoseBatches()
    {
        // Arrange
        const string batchesJson = "[" + BatchJson + "," +
                                   """{"batchId":8,"batchName":"blogs","isOpen":false,"autoCreateNextPart":true}""" +
                                   "]";
        RespondWith(batchesJson);

        // Act
        Result<List<BatchDto>> result = await _sut.GetBatchesList();

        // Assert
        AssertReturned(batchesJson, result.Value);
    }

    [Fact]
    public async Task GetBatchesList_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<List<BatchDto>> result = await _sut.GetBatchesList();

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetBatchesList_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetBatchesList();

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetBatchesList_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.GetBatchesList(CancelledToken));
    }

    [Fact]
    public async Task GetBatchByName_WithName_SendsGetWithEscapedName()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetBatchByName(BatchName);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/batches/getbyname/?name=" + EscapedBatchName);
    }

    [Fact]
    public async Task GetBatchByName_WhenBatchExists_ReturnsBatch()
    {
        // Arrange
        RespondWith(FoundValueJson(BatchJson));

        // Act
        Result<BatchDto?> result = await _sut.GetBatchByName(BatchName);

        // Assert
        AssertReturned(BatchJson, result.Value);
    }

    [Fact]
    public async Task GetBatchByName_WhenBatchDoesNotExist_ReturnsSuccessWithoutBatch()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        Result<BatchDto?> result = await _sut.GetBatchByName(BatchName);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetBatchByName_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<BatchDto?> result = await _sut.GetBatchByName(BatchName);

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetBatchByName_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetBatchByName(BatchName);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetBatchByName_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.GetBatchByName(BatchName, CancelledToken));
    }

    [Fact]
    public async Task CreateBatch_WithBatch_PostsBatchAsJson()
    {
        // Arrange
        RespondWith(BatchJson);

        // Act
        await _sut.CreateBatch(CreateBatchDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/batches/create", BatchDtoJson);
    }

    [Fact]
    public async Task CreateBatch_WhenServerSucceeds_ReturnsCreatedBatch()
    {
        // Arrange
        RespondWith(BatchJson);

        // Act
        Result<BatchDto> result = await _sut.CreateBatch(CreateBatchDto());

        // Assert
        AssertReturned(BatchJson, result.Value);
    }

    [Fact]
    public async Task CreateBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<BatchDto> result = await _sut.CreateBatch(CreateBatchDto());

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task CreateBatch_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(BatchJson);

        // Act
        await _sut.CreateBatch(CreateBatchDto());

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task CreateBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.CreateBatch(CreateBatchDto(), CancelledToken));
    }

    [Fact]
    public async Task UpdateBatch_WithBatch_PutsBatchAsJson()
    {
        // Act
        await _sut.UpdateBatch(CreateBatchDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Put, "/batches/update", BatchDtoJson);
    }

    [Fact]
    public async Task UpdateBatch_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.UpdateBatch(CreateBatchDto());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.BatchWithNameNotFound("weekly news"));

        // Act
        Result result = await _sut.UpdateBatch(CreateBatchDto());

        // Assert
        AssertFailure(CrawlerServiceErrors.BatchWithNameNotFound("weekly news"), result);
    }

    [Fact]
    public async Task UpdateBatch_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.UpdateBatch(CreateBatchDto());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task UpdateBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.UpdateBatch(CreateBatchDto(), CancelledToken));
    }

    [Fact]
    public async Task DeleteBatch_WithName_SendsDeleteWithEscapedName()
    {
        // Act
        await _sut.DeleteBatch(BatchName);

        // Assert
        AssertSentRequest(HttpMethod.Delete, "/batches/delete/?name=" + EscapedBatchName);
    }

    [Fact]
    public async Task DeleteBatch_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.DeleteBatch(BatchName);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.BatchWithNameNotFound(BatchName));

        // Act
        Result result = await _sut.DeleteBatch(BatchName);

        // Assert
        AssertFailure(CrawlerServiceErrors.BatchWithNameNotFound(BatchName), result);
    }

    [Fact]
    public async Task DeleteBatch_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.DeleteBatch(BatchName);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task DeleteBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.DeleteBatch(BatchName, CancelledToken).AsTask());
    }

    [Fact]
    public async Task GetHostStartUrlNamesByBatch_WithBatchName_SendsGetWithEscapedBatchName()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetHostStartUrlNamesByBatch(BatchName);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/batches/hostbybatchlist/?batchName=" + EscapedBatchName);
    }

    [Fact]
    public async Task GetHostStartUrlNamesByBatch_WhenServerReturnsNames_ReturnsThoseNames()
    {
        // Arrange
        const string namesJson = """["https://example.com","http://example.org"]""";
        RespondWith(namesJson);

        // Act
        Result<List<string>> result = await _sut.GetHostStartUrlNamesByBatch(BatchName);

        // Assert
        AssertReturned(namesJson, result.Value);
    }

    [Fact]
    public async Task GetHostStartUrlNamesByBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.BatchWithNameNotFound(BatchName));

        // Act
        Result<List<string>> result = await _sut.GetHostStartUrlNamesByBatch(BatchName);

        // Assert
        AssertFailure(CrawlerServiceErrors.BatchWithNameNotFound(BatchName), result);
    }

    [Fact]
    public async Task GetHostStartUrlNamesByBatch_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetHostStartUrlNamesByBatch(BatchName);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetHostStartUrlNamesByBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.GetHostStartUrlNamesByBatch(BatchName, CancelledToken));
    }

    [Fact]
    public async Task AddHostByBatch_WithRequest_PostsRequestAsJson()
    {
        // Act
        await _sut.AddHostByBatch(CreateHostByBatchRequest());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/batches/hostbybatchadd",
            """{"BatchName":"weekly news","SchemeName":"https","HostName":"example.com"}""");
    }

    [Fact]
    public async Task AddHostByBatch_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.AddHostByBatch(CreateHostByBatchRequest());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task AddHostByBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.HostWithNameNotFound(HostName));

        // Act
        Result result = await _sut.AddHostByBatch(CreateHostByBatchRequest());

        // Assert
        AssertFailure(CrawlerServiceErrors.HostWithNameNotFound(HostName), result);
    }

    [Fact]
    public async Task AddHostByBatch_Always_DoesNotConnectToProgressHub()
    {
        // Act
        await _sut.AddHostByBatch(CreateHostByBatchRequest());

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task AddHostByBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.AddHostByBatch(CreateHostByBatchRequest(), CancelledToken).AsTask());
    }

    [Fact]
    public async Task RemoveHostByBatch_WithNames_SendsDeleteWithBatchSchemeAndHostNames()
    {
        // Act
        await _sut.RemoveHostByBatch(BatchName, SchemeName, HostName);

        // Assert
        AssertSentRequest(HttpMethod.Delete,
            "/batches/hostbybatchremove/?batchName=" + EscapedBatchName + "&schemeName=" + SchemeName +
            "&hostName=" + HostName);
    }

    [Fact]
    public async Task RemoveHostByBatch_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.RemoveHostByBatch(BatchName, SchemeName, HostName);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RemoveHostByBatch_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.BatchWithNameNotFound(BatchName));

        // Act
        Result result = await _sut.RemoveHostByBatch(BatchName, SchemeName, HostName);

        // Assert
        AssertFailure(CrawlerServiceErrors.BatchWithNameNotFound(BatchName), result);
    }

    [Fact]
    public async Task RemoveHostByBatch_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.RemoveHostByBatch(BatchName, SchemeName, HostName);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task RemoveHostByBatch_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.RemoveHostByBatch(BatchName, SchemeName, HostName, CancelledToken).AsTask());
    }
}
