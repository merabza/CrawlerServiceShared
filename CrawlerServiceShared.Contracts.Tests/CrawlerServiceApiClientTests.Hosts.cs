using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerServiceShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace CrawlerServiceShared.Contracts.Tests;

//Host routes: list, get by name, create, update, delete
public sealed partial class CrawlerServiceApiClientTests
{
    private const string HostJson = """{"hostId":3,"hostName":"example.com","hostProhibited":false}""";

    private const string HostDtoJson = """{"HostId":3,"HostName":"example.com","HostProhibited":false}""";

    private static HostDto CreateHostDto()
    {
        return new HostDto { HostId = 3, HostName = HostName, HostProhibited = false };
    }

    [Fact]
    public async Task GetHostsList_Always_SendsGetToHostsListRoute()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetHostsList();

        // Assert
        AssertSentRequest(HttpMethod.Get, "/hosts/list");
    }

    [Fact]
    public async Task GetHostsList_WhenServerReturnsHosts_ReturnsThoseHosts()
    {
        // Arrange
        const string hostsJson = "[" + HostJson + "," +
                                 """{"hostId":4,"hostName":"example.org","hostProhibited":true}""" + "]";
        RespondWith(hostsJson);

        // Act
        Result<List<HostDto>> result = await _sut.GetHostsList();

        // Assert
        AssertReturned(hostsJson, result.Value);
    }

    [Fact]
    public async Task GetHostsList_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<List<HostDto>> result = await _sut.GetHostsList();

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetHostsList_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetHostsList();

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetHostsList_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.GetHostsList(CancelledToken));
    }

    [Fact]
    public async Task GetHostByName_WithName_SendsGetWithName()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetHostByName(HostName);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/hosts/getbyname/?name=" + HostName);
    }

    [Fact]
    public async Task GetHostByName_WhenHostExists_ReturnsHost()
    {
        // Arrange
        RespondWith(FoundValueJson(HostJson));

        // Act
        Result<HostDto?> result = await _sut.GetHostByName(HostName);

        // Assert
        AssertReturned(HostJson, result.Value);
    }

    [Fact]
    public async Task GetHostByName_WhenHostDoesNotExist_ReturnsSuccessWithoutHost()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        Result<HostDto?> result = await _sut.GetHostByName(HostName);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetHostByName_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<HostDto?> result = await _sut.GetHostByName(HostName);

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetHostByName_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetHostByName(HostName);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetHostByName_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.GetHostByName(HostName, CancelledToken));
    }

    [Fact]
    public async Task CreateHost_WithHost_PostsHostAsJson()
    {
        // Arrange
        RespondWith(HostJson);

        // Act
        await _sut.CreateHost(CreateHostDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/hosts/create", HostDtoJson);
    }

    [Fact]
    public async Task CreateHost_WhenServerSucceeds_ReturnsCreatedHost()
    {
        // Arrange
        RespondWith(HostJson);

        // Act
        Result<HostDto> result = await _sut.CreateHost(CreateHostDto());

        // Assert
        AssertReturned(HostJson, result.Value);
    }

    [Fact]
    public async Task CreateHost_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<HostDto> result = await _sut.CreateHost(CreateHostDto());

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task CreateHost_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(HostJson);

        // Act
        await _sut.CreateHost(CreateHostDto());

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task CreateHost_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.CreateHost(CreateHostDto(), CancelledToken));
    }

    [Fact]
    public async Task UpdateHost_WithHost_PutsHostAsJson()
    {
        // Act
        await _sut.UpdateHost(CreateHostDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Put, "/hosts/update", HostDtoJson);
    }

    [Fact]
    public async Task UpdateHost_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.UpdateHost(CreateHostDto());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateHost_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.HostWithNameNotFound(HostName));

        // Act
        Result result = await _sut.UpdateHost(CreateHostDto());

        // Assert
        AssertFailure(CrawlerServiceErrors.HostWithNameNotFound(HostName), result);
    }

    [Fact]
    public async Task UpdateHost_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.UpdateHost(CreateHostDto());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task UpdateHost_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.UpdateHost(CreateHostDto(), CancelledToken));
    }

    [Fact]
    public async Task DeleteHost_WithName_SendsDeleteWithName()
    {
        // Act
        await _sut.DeleteHost(HostName);

        // Assert
        AssertSentRequest(HttpMethod.Delete, "/hosts/delete/?name=" + HostName);
    }

    [Fact]
    public async Task DeleteHost_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.DeleteHost(HostName);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteHost_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.HostWithNameNotFound(HostName));

        // Act
        Result result = await _sut.DeleteHost(HostName);

        // Assert
        AssertFailure(CrawlerServiceErrors.HostWithNameNotFound(HostName), result);
    }

    [Fact]
    public async Task DeleteHost_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.DeleteHost(HostName);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task DeleteHost_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.DeleteHost(HostName, CancelledToken).AsTask());
    }
}
