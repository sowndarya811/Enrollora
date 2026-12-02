
using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Enrollora.Tests.Controllers;

public class CoursesControllerTests
{
    private readonly Mock<ICourseService> _service = new();
    private readonly CoursesController _controller;

    public CoursesControllerTests()
    {
        _controller = new CoursesController(_service.Object);
    }

    private static CourseResponse CreateCourse()
    {
        return new CourseResponse(
            1, "C# Programming", "3 Months",
            5000, 30, 5, 25, true);
    }

    [Fact]
    public async Task GetAll_ReturnsCourses()
    {
        var query = new CourseQuery();

        var expected = new PagedResult<CourseResponse>(
            new List<CourseResponse> { CreateCourse() },
            1, 10, 1, 1);

        _service
            .Setup(x => x.GetCoursesAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _controller.GetAll(query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("C# Programming", result.Items[0].CourseName);
        Assert.Equal(1, result.TotalRecords);
    }

    [Fact]
    public async Task GetById_ReturnsCourse()
    {
        _service
            .Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCourse());

        var result = await _controller.GetById(1, CancellationToken.None);

        Assert.Equal(1, result.CourseId);
        Assert.Equal("C# Programming", result.CourseName);
        Assert.Equal(5000, result.Fees);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var request = new SaveCourseRequest
        {
            CourseName = "C# Programming",
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 30,
            IsActive = true
        };

        _service
            .Setup(x => x.CreateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCourse());

        var result = await _controller.Create(request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal(nameof(CoursesController.GetById), createdResult.ActionName);
        Assert.Equal(1, createdResult.RouteValues!["id"]);

        var course = Assert.IsType<CourseResponse>(createdResult.Value);
        Assert.Equal("C# Programming", course.CourseName);
    }

    [Fact]
    public async Task Update_ReturnsUpdatedCourse()
    {
        var request = new SaveCourseRequest
        {
            CourseName = "Updated C# Course",
            Duration = "6 Months",
            Fees = 8000,
            Capacity = 40,
            IsActive = true
        };

        var expected = new CourseResponse(
            1, "Updated C# Course", "6 Months",
            8000, 40, 5, 35, true);

        _service
            .Setup(x => x.UpdateAsync(1, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _controller.Update(1, request, CancellationToken.None);

        Assert.Equal("Updated C# Course", result.CourseName);
        Assert.Equal(8000, result.Fees);
        Assert.Equal(40, result.Capacity);
    }

    [Fact]
    public async Task Deactivate_ReturnsSuccessMessage()
    {
        _service
            .Setup(x => x.DeactivateAsync(1, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _controller.Deactivate(1, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var message = Assert.IsType<ApiMessage>(okResult.Value);

        Assert.Equal(
            "Course deactivated. Historical enrollments are preserved.",
            message.Message);
    }
}
