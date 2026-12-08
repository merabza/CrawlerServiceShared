using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerServiceShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace CrawlerServiceShared.Contracts.Tests;

//Scheme routes: list, get by name, create, update, delete
public sealed partial class CrawlerServiceApiClientTests
{
    private const string SchemeJson = """{"schId":2,"schName":"https","schProhibited":false}""";

    private const string SchemeDtoJson = """{"SchId":2,"SchName":"https","SchProhibited":false}""";

    private static SchemeDto CreateSchemeDto()
    {
        return new SchemeDto { SchId = 2, SchName = SchemeName, SchProhibited = false };
    }

    [Fact]
    public async Task GetSchemesList_Always_SendsGetToSchemesListRoute()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetSchemesList();

        // Assert
        AssertSentRequest(HttpMethod.Get, "/schemes/list");
    }

    [Fact]
    public async Task GetSchemesList_WhenServerReturnsSchemes_ReturnsThoseSchemes()
    {
        // Arrange
        const string schemesJson = "[" + """{"schId":1,"schName":"http","schProhibited":true}""" + "," +
                                   SchemeJson + "]";
        RespondWith(schemesJson);

        // Act
        Result<List<SchemeDto>> result = await _sut.GetSchemesList();

        // Assert
        AssertReturned(schemesJson, result.Value);
    }

    [Fact]
    public async Task GetSchemesList_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<List<SchemeDto>> result = await _sut.GetSchemesList();

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetSchemesList_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetSchemesList();

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetSchemesList_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.GetSchemesList(CancelledToken));
    }

    [Fact]
    public async Task GetSchemeByName_WithName_SendsGetWithName()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetSchemeByName(SchemeName);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/schemes/getbyname/?name=" + SchemeName);
    }

    [Fact]
    public async Task GetSchemeByName_WhenSchemeExists_ReturnsScheme()
    {
        // Arrange
        RespondWith(FoundValueJson(SchemeJson));

        // Act
        Result<SchemeDto?> result = await _sut.GetSchemeByName(SchemeName);

        // Assert
        AssertReturned(SchemeJson, result.Value);
    }

    [Fact]
    public async Task GetSchemeByName_WhenSchemeDoesNotExist_ReturnsSuccessWithoutScheme()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        Result<SchemeDto?> result = await _sut.GetSchemeByName(SchemeName);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetSchemeByName_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<SchemeDto?> result = await _sut.GetSchemeByName(SchemeName);

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetSchemeByName_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetSchemeByName(SchemeName);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetSchemeByName_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.GetSchemeByName(SchemeName, CancelledToken));
    }

    [Fact]
    public async Task CreateScheme_WithScheme_PostsSchemeAsJson()
    {
        // Arrange
        RespondWith(SchemeJson);

        // Act
        await _sut.CreateScheme(CreateSchemeDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/schemes/create", SchemeDtoJson);
    }

    [Fact]
    public async Task CreateScheme_WhenServerSucceeds_ReturnsCreatedScheme()
    {
        // Arrange
        RespondWith(SchemeJson);

        // Act
        Result<SchemeDto> result = await _sut.CreateScheme(CreateSchemeDto());

        // Assert
        AssertReturned(SchemeJson, result.Value);
    }

    [Fact]
    public async Task CreateScheme_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<SchemeDto> result = await _sut.CreateScheme(CreateSchemeDto());

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task CreateScheme_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(SchemeJson);

        // Act
        await _sut.CreateScheme(CreateSchemeDto());

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task CreateScheme_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.CreateScheme(CreateSchemeDto(), CancelledToken));
    }

    [Fact]
    public async Task UpdateScheme_WithScheme_PutsSchemeAsJson()
    {
        // Act
        await _sut.UpdateScheme(CreateSchemeDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Put, "/schemes/update", SchemeDtoJson);
    }

    [Fact]
    public async Task UpdateScheme_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.UpdateScheme(CreateSchemeDto());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateScheme_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.SchemeWithNameNotFound(SchemeName));

        // Act
        Result result = await _sut.UpdateScheme(CreateSchemeDto());

        // Assert
        AssertFailure(CrawlerServiceErrors.SchemeWithNameNotFound(SchemeName), result);
    }

    [Fact]
    public async Task UpdateScheme_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.UpdateScheme(CreateSchemeDto());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task UpdateScheme_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.UpdateScheme(CreateSchemeDto(), CancelledToken));
    }

    [Fact]
    public async Task DeleteScheme_WithName_SendsDeleteWithName()
    {
        // Act
        await _sut.DeleteScheme(SchemeName);

        // Assert
        AssertSentRequest(HttpMethod.Delete, "/schemes/delete/?name=" + SchemeName);
    }

    [Fact]
    public async Task DeleteScheme_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.DeleteScheme(SchemeName);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteScheme_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.SchemeWithNameNotFound(SchemeName));

        // Act
        Result result = await _sut.DeleteScheme(SchemeName);

        // Assert
        AssertFailure(CrawlerServiceErrors.SchemeWithNameNotFound(SchemeName), result);
    }

    [Fact]
    public async Task DeleteScheme_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.DeleteScheme(SchemeName);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task DeleteScheme_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.DeleteScheme(SchemeName, CancelledToken).AsTask());
    }
}
