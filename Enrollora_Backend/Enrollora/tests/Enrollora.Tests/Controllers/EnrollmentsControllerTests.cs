
using System.Security.Claims;
using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Enrollora.Tests.Controllers;

public class EnrollmentsControllerTests
{
    private readonly Mock<IEnrollmentService> _service = new();

    private static EnrollmentResponse CreateEnrollment() =>
        new EnrollmentResponse(
            1,
            1,
            "Alice",
            "alice@test.com",
            10,
            "C# Programming",
            DateTime.UtcNow,
            EnrollmentStatus.Active
        );

    private EnrollmentsController CreateController()
    {
        var controller = new EnrollmentsController(_service.Object);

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
    public async Task GetAll_ReturnsAllEnrollments()
    {
        var query = new EnrollmentQuery();

        var expected = new PagedResult<EnrollmentResponse>(
            new List<EnrollmentResponse> { CreateEnrollment() },
            1, 10, 1, 1);

        _service
            .Setup(x => x.GetAllAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.GetAll(
            query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("Alice", result.Items[0].StudentName);
        Assert.Equal("C# Programming", result.Items[0].CourseName);

        _service.Verify(
            x => x.GetAllAsync(query, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetMine_ReturnsCurrentStudentEnrollments()
    {
        var query = new EnrollmentQuery();

        var expected = new PagedResult<EnrollmentResponse>(
            new List<EnrollmentResponse> { CreateEnrollment() },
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
    public async Task GetForStudent_ReturnsStudentEnrollments()
    {
        var query = new EnrollmentQuery();

        var expected = new PagedResult<EnrollmentResponse>(
            new List<EnrollmentResponse> { CreateEnrollment() },
            1, 10, 1, 1);

        _service
            .Setup(x => x.GetForStudentAsync(
                1, query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.GetForStudent(
            1, query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(1, result.Items[0].StudentId);

        _service.Verify(
            x => x.GetForStudentAsync(
                1, query, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetForCourse_ReturnsCourseEnrollments()
    {
        var query = new EnrollmentQuery();

        var expected = new PagedResult<EnrollmentResponse>(
            new List<EnrollmentResponse> { CreateEnrollment() },
            1, 10, 1, 1);

        _service
            .Setup(x => x.GetForCourseAsync(
                10, query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.GetForCourse(
            10, query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(10, result.Items[0].CourseId);

        _service.Verify(
            x => x.GetForCourseAsync(
                10, query, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var request = new CreateEnrollmentRequest
        {
            CourseId = 10
        };

        var expected = CreateEnrollment();

        _service
            .Setup(x => x.CreateAsync(
                1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateController();

        var result = await controller.Create(
            request, CancellationToken.None);

        var createdResult =
            Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal(
            nameof(EnrollmentsController.GetMine),
            createdResult.ActionName);

        var response =
            Assert.IsType<EnrollmentResponse>(createdResult.Value);

        Assert.Equal(1, response.StudentId);
        Assert.Equal(10, response.CourseId);
    }

    [Fact]
    public async Task Create_CallsServiceWithCurrentStudentId()
    {
        var request = new CreateEnrollmentRequest
        {
            CourseId = 10
        };

        _service
            .Setup(x => x.CreateAsync(
                1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateEnrollment());

        var controller = CreateController();

        await controller.Create(request, CancellationToken.None);

        _service.Verify(
            x => x.CreateAsync(
                1, 10, CancellationToken.None),
            Times.Once);
    }
}
