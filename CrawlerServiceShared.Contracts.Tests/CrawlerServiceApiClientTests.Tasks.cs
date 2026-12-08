using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerServiceShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace CrawlerServiceShared.Contracts.Tests;

//Task routes: list, get by name, create, update, delete, clear fetched data, and the start points of a task
public sealed partial class CrawlerServiceApiClientTests
{
    private const int TaskId = 4;

    private const string StartPointJson =
        """{"tspId":1,"taskId":4,"startPoint":"https://example.com/news?page=1"}""";

    private const string StartPointDtoJson =
        """{"TspId":1,"TaskId":4,"StartPoint":"https://example.com/news?page=1"}""";

    private const string TaskJson =
        """{"taskId":4,"taskName":"daily news","startPoints":[""" + StartPointJson + "]}";

    private const string TaskDtoJson =
        """{"TaskId":4,"TaskName":"daily news","StartPoints":[""" + StartPointDtoJson + "]}";

    private static TaskStartPointDto CreateStartPointDto()
    {
        return new TaskStartPointDto { TspId = 1, TaskId = TaskId, StartPoint = PageAddress };
    }

    private static TaskDto CreateTaskDto()
    {
        return new TaskDto { TaskId = TaskId, TaskName = TaskName, StartPoints = [CreateStartPointDto()] };
    }

    private static AddStartPointRequest CreateAddStartPointRequest()
    {
        return new AddStartPointRequest { TaskId = TaskId, StartPoint = PageAddress };
    }

    [Fact]
    public async Task GetTasksList_Always_SendsGetToTasksListRoute()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetTasksList();

        // Assert
        AssertSentRequest(HttpMethod.Get, "/tasks/list");
    }

    [Fact]
    public async Task GetTasksList_WhenServerReturnsTasks_ReturnsThoseTasks()
    {
        // Arrange
        const string tasksJson = "[" + TaskJson + "," +
                                 """{"taskId":5,"taskName":"archive","startPoints":[]}""" + "]";
        RespondWith(tasksJson);

        // Act
        Result<List<TaskDto>> result = await _sut.GetTasksList();

        // Assert
        AssertReturned(tasksJson, result.Value);
    }

    [Fact]
    public async Task GetTasksList_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<List<TaskDto>> result = await _sut.GetTasksList();

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetTasksList_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith("[]");

        // Act
        await _sut.GetTasksList();

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetTasksList_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.GetTasksList(CancelledToken));
    }

    [Fact]
    public async Task GetTaskByName_WithName_SendsGetWithEscapedName()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetTaskByName(TaskName);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/tasks/getbyname/?name=" + EscapedTaskName);
    }

    [Fact]
    public async Task GetTaskByName_WhenTaskExists_ReturnsTask()
    {
        // Arrange
        RespondWith(FoundValueJson(TaskJson));

        // Act
        Result<TaskDto?> result = await _sut.GetTaskByName(TaskName);

        // Assert
        AssertReturned(TaskJson, result.Value);
    }

    [Fact]
    public async Task GetTaskByName_WhenTaskDoesNotExist_ReturnsSuccessWithoutTask()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        Result<TaskDto?> result = await _sut.GetTaskByName(TaskName);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetTaskByName_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<TaskDto?> result = await _sut.GetTaskByName(TaskName);

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetTaskByName_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetTaskByName(TaskName);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetTaskByName_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.GetTaskByName(TaskName, CancelledToken));
    }

    [Fact]
    public async Task CreateTask_WithTask_PostsTaskAsJson()
    {
        // Arrange
        RespondWith(TaskJson);

        // Act
        await _sut.CreateTask(CreateTaskDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/tasks/create", TaskDtoJson);
    }

    [Fact]
    public async Task CreateTask_WhenServerSucceeds_ReturnsCreatedTask()
    {
        // Arrange
        RespondWith(TaskJson);

        // Act
        Result<TaskDto> result = await _sut.CreateTask(CreateTaskDto());

        // Assert
        AssertReturned(TaskJson, result.Value);
    }

    [Fact]
    public async Task CreateTask_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<TaskDto> result = await _sut.CreateTask(CreateTaskDto());

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task CreateTask_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(TaskJson);

        // Act
        await _sut.CreateTask(CreateTaskDto());

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task CreateTask_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.CreateTask(CreateTaskDto(), CancelledToken));
    }

    [Fact]
    public async Task UpdateTask_WithTask_PutsTaskAsJson()
    {
        // Act
        await _sut.UpdateTask(CreateTaskDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Put, "/tasks/update", TaskDtoJson);
    }

    [Fact]
    public async Task UpdateTask_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.UpdateTask(CreateTaskDto());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateTask_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.TaskWithNameNotFound(TaskName));

        // Act
        Result result = await _sut.UpdateTask(CreateTaskDto());

        // Assert
        AssertFailure(CrawlerServiceErrors.TaskWithNameNotFound(TaskName), result);
    }

    [Fact]
    public async Task UpdateTask_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.UpdateTask(CreateTaskDto());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task UpdateTask_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.UpdateTask(CreateTaskDto(), CancelledToken));
    }

    [Fact]
    public async Task DeleteTask_WithName_SendsDeleteWithEscapedName()
    {
        // Act
        await _sut.DeleteTask(TaskName);

        // Assert
        AssertSentRequest(HttpMethod.Delete, "/tasks/delete/?name=" + EscapedTaskName);
    }

    [Fact]
    public async Task DeleteTask_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.DeleteTask(TaskName);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteTask_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.TaskWithNameNotFound(TaskName));

        // Act
        Result result = await _sut.DeleteTask(TaskName);

        // Assert
        AssertFailure(CrawlerServiceErrors.TaskWithNameNotFound(TaskName), result);
    }

    [Fact]
    public async Task DeleteTask_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.DeleteTask(TaskName);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task DeleteTask_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.DeleteTask(TaskName, CancelledToken).AsTask());
    }

    [Fact]
    public async Task ClearTaskFetchedData_WithName_SendsDeleteWithEscapedName()
    {
        // Act
        await _sut.ClearTaskFetchedData(TaskName);

        // Assert
        AssertSentRequest(HttpMethod.Delete, "/tasks/clearfetcheddata/?name=" + EscapedTaskName);
    }

    [Fact]
    public async Task ClearTaskFetchedData_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.ClearTaskFetchedData(TaskName);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ClearTaskFetchedData_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.TaskWithNameNotFound(TaskName));

        // Act
        Result result = await _sut.ClearTaskFetchedData(TaskName);

        // Assert
        AssertFailure(CrawlerServiceErrors.TaskWithNameNotFound(TaskName), result);
    }

    [Fact]
    public async Task ClearTaskFetchedData_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.ClearTaskFetchedData(TaskName);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task ClearTaskFetchedData_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.ClearTaskFetchedData(TaskName, CancelledToken).AsTask());
    }

    [Fact]
    public async Task GetStartPoint_WithTaskIdAndStartPoint_SendsGetWithTaskIdAndEscapedStartPoint()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetStartPoint(TaskId, PageAddress);

        // Assert
        AssertSentRequest(HttpMethod.Get, "/tasks/startpointget/?taskId=4&startPoint=" + EscapedPageAddress);
    }

    [Fact]
    public async Task GetStartPoint_WhenStartPointExists_ReturnsStartPoint()
    {
        // Arrange
        RespondWith(FoundValueJson(StartPointJson));

        // Act
        Result<TaskStartPointDto?> result = await _sut.GetStartPoint(TaskId, PageAddress);

        // Assert
        AssertReturned(StartPointJson, result.Value);
    }

    [Fact]
    public async Task GetStartPoint_WhenStartPointDoesNotExist_ReturnsSuccessWithoutStartPoint()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        Result<TaskStartPointDto?> result = await _sut.GetStartPoint(TaskId, PageAddress);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetStartPoint_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<TaskStartPointDto?> result = await _sut.GetStartPoint(TaskId, PageAddress);

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task GetStartPoint_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(NotFoundValueJson);

        // Act
        await _sut.GetStartPoint(TaskId, PageAddress);

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task GetStartPoint_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.GetStartPoint(TaskId, PageAddress, CancelledToken));
    }

    [Fact]
    public async Task AddStartPoint_WithRequest_PostsRequestAsJson()
    {
        // Arrange
        RespondWith(StartPointJson);

        // Act
        await _sut.AddStartPoint(CreateAddStartPointRequest());

        // Assert
        AssertSentJsonRequest(HttpMethod.Post, "/tasks/startpointadd",
            """{"TaskId":4,"StartPoint":"https://example.com/news?page=1"}""");
    }

    [Fact]
    public async Task AddStartPoint_WhenServerSucceeds_ReturnsAddedStartPoint()
    {
        // Arrange
        RespondWith(StartPointJson);

        // Act
        Result<TaskStartPointDto> result = await _sut.AddStartPoint(CreateAddStartPointRequest());

        // Assert
        AssertReturned(StartPointJson, result.Value);
    }

    [Fact]
    public async Task AddStartPoint_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(ServerError);

        // Act
        Result<TaskStartPointDto> result = await _sut.AddStartPoint(CreateAddStartPointRequest());

        // Assert
        AssertFailure(ServerError, result);
    }

    [Fact]
    public async Task AddStartPoint_Always_DoesNotConnectToProgressHub()
    {
        // Arrange
        RespondWith(StartPointJson);

        // Act
        await _sut.AddStartPoint(CreateAddStartPointRequest());

        // Assert
        AssertNotConnectedToProgressHub();
    }

    [Fact]
    public async Task AddStartPoint_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.AddStartPoint(CreateAddStartPointRequest(), CancelledToken));
    }

    [Fact]
    public async Task UpdateStartPoint_WithStartPoint_PutsStartPointAsJson()
    {
        // Act
        await _sut.UpdateStartPoint(CreateStartPointDto());

        // Assert
        AssertSentJsonRequest(HttpMethod.Put, "/tasks/startpointupdate", StartPointDtoJson);
    }

    [Fact]
    public async Task UpdateStartPoint_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.UpdateStartPoint(CreateStartPointDto());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateStartPoint_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.StartPointNotFound(TaskId, PageAddress));

        // Act
        Result result = await _sut.UpdateStartPoint(CreateStartPointDto());

        // Assert
        AssertFailure(CrawlerServiceErrors.StartPointNotFound(TaskId, PageAddress), result);
    }

    [Fact]
    public async Task UpdateStartPoint_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.UpdateStartPoint(CreateStartPointDto());

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task UpdateStartPoint_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.UpdateStartPoint(CreateStartPointDto(), CancelledToken));
    }

    [Fact]
    public async Task DeleteStartPoint_WithTaskIdAndStartPoint_SendsDeleteWithTaskIdAndEscapedStartPoint()
    {
        // Act
        await _sut.DeleteStartPoint(TaskId, PageAddress);

        // Assert
        AssertSentRequest(HttpMethod.Delete, "/tasks/startpointdelete/?taskId=4&startPoint=" + EscapedPageAddress);
    }

    [Fact]
    public async Task DeleteStartPoint_WhenServerSucceeds_ReturnsSuccess()
    {
        // Act
        Result result = await _sut.DeleteStartPoint(TaskId, PageAddress);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteStartPoint_WhenServerReturnsError_ReturnsThatError()
    {
        // Arrange
        RespondWithError(CrawlerServiceErrors.StartPointNotFound(TaskId, PageAddress));

        // Act
        Result result = await _sut.DeleteStartPoint(TaskId, PageAddress);

        // Assert
        AssertFailure(CrawlerServiceErrors.StartPointNotFound(TaskId, PageAddress), result);
    }

    [Fact]
    public async Task DeleteStartPoint_Always_ConnectsToProgressHub()
    {
        // Act
        await _sut.DeleteStartPoint(TaskId, PageAddress);

        // Assert
        AssertConnectedToProgressHub();
    }

    [Fact]
    public async Task DeleteStartPoint_WhenCancelled_ThrowsOperationCanceledException()
    {
        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.DeleteStartPoint(TaskId, PageAddress, CancelledToken).AsTask());
    }
}
