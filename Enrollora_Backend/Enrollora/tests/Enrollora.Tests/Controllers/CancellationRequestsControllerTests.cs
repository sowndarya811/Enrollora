
using System.Security.Claims;
using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Enrollora.Tests.Controllers;

public class CancellationRequestsControllerTests
{
    private readonly Mock<ICancellationRequestService> _service = new();

    private static CancellationResponse CreateResponse() =>
        new CancellationResponse(
            1,
            10,
            1,
            "Alice",
            "alice@test.com",
            "C# Programming",
            "Unable to continue the course",
            CancellationStatus.Pending,
            DateTime.UtcNow,
            null,
            null
        );

    private CancellationRequestsController CreateController()
    {
        var controller =
            new CancellationRequestsController(_service.Object);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1")
        };

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(claims, "Test"))
            }
        };

        return controller;
    }

    [Fact]
    public async Task GetAll_ReturnsAllCancellationRequests()
    {
        var query = new CancellationQuery();

        var expected = new PagedResult<CancellationResponse>(
            new List<CancellationResponse> { CreateResponse() },
            1, 10, 1, 1);

        _service
            .Setup(x => x.GetAllAsync(
                query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.GetAll(
            query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("Alice", result.Items[0].StudentName);
        Assert.Equal(
            CancellationStatus.Pending,
            result.Items[0].Status);

        _service.Verify(
            x => x.GetAllAsync(
                query, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetMine_ReturnsCurrentStudentRequests()
    {
        var query = new CancellationQuery();

        var expected = new PagedResult<CancellationResponse>(
            new List<CancellationResponse> { CreateResponse() },
            1, 10, 1, 1);

        _service
            .Setup(x => x.GetMineAsync(
                1, query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.GetMine(
            query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(1, result.Items[0].StudentId);

        _service.Verify(
            x => x.GetMineAsync(
                1, query, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_ReturnsCreatedResult()
    {
        var request = new CreateCancellationRequest
        {
            Reason = "Unable to continue the course"
        };

        var expected = CreateResponse();

        _service
            .Setup(x => x.CreateAsync(
                1, 10, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.Create(
            10, request, CancellationToken.None);

        var createdResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status201Created,
            createdResult.StatusCode);

        var response =
            Assert.IsType<CancellationResponse>(createdResult.Value);

        Assert.Equal(1, response.StudentId);
        Assert.Equal(10, response.EnrollmentId);
    }

    [Fact]
    public async Task Create_CallsServiceWithCurrentStudentId()
    {
        var request = new CreateCancellationRequest
        {
            Reason = "Personal reasons"
        };

        _service
            .Setup(x => x.CreateAsync(
                1, 10, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateResponse());

        var controller = CreateController();

        await controller.Create(
            10, request, CancellationToken.None);

        _service.Verify(
            x => x.CreateAsync(
                1, 10, request, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task Approve_CallsServiceWithApproveTrue()
    {
        var request = new ReviewCancellationRequest
        {
            AdminRemarks = "Approved by administrator"
        };

        var expected = CreateResponse() with
        {
            Status = CancellationStatus.Approved,
            AdminRemarks = request.AdminRemarks
        };

        _service
            .Setup(x => x.ReviewAsync(
                1, true, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.Approve(
            1, request, CancellationToken.None);

        Assert.Equal(CancellationStatus.Approved, result.Status);

        _service.Verify(
            x => x.ReviewAsync(
                1, true, request, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task Reject_CallsServiceWithApproveFalse()
    {
        var request = new ReviewCancellationRequest
        {
            AdminRemarks = "Request rejected"
        };

        var expected = CreateResponse() with
        {
            Status = CancellationStatus.Rejected,
            AdminRemarks = request.AdminRemarks
        };

        _service
            .Setup(x => x.ReviewAsync(
                1, false, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.Reject(
            1, request, CancellationToken.None);

        Assert.Equal(CancellationStatus.Rejected, result.Status);

        _service.Verify(
            x => x.ReviewAsync(
                1, false, request, CancellationToken.None),
            Times.Once);
    }
}
