
using System.Security.Claims;
using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Enrollora.Tests.Controllers;

public class StudentsControllerTests
{
    private static StudentResponse CreateStudent() =>
        new StudentResponse(
            1,
            "Sowndarya",
            "sowndarya@test.com",
            "Computer Science",
            21,
            8.45m,
            StudentStatus.Approved,
            DateTime.UtcNow,
            null
        );

    private static StudentsController CreateStudentController(
        Mock<IStudentService> mockService)
    {
        var controller = new StudentsController(mockService.Object);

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
    public async Task GetById_ReturnsStudent_WhenStudentExists()
    {
        var mockService = new Mock<IStudentService>();
        var student = CreateStudent();

        mockService.Setup(s => s.GetByIdAsync(
            1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(student);

        var controller = CreateStudentController(mockService);

        var result = await controller.GetById(
            1, CancellationToken.None);

        Assert.Equal("Sowndarya", result.Name);

        mockService.Verify(s => s.GetByIdAsync(
            1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAll_ReturnsStudents_WhenStudentsExist()
    {
        var mockService = new Mock<IStudentService>();
        var query = new StudentQuery();

        var students = new PagedResult<StudentResponse>(
            new List<StudentResponse> { CreateStudent() },
            1, 10, 1, 1);

        mockService.Setup(s => s.GetStudentsAsync(
            query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(students);

        var controller = CreateStudentController(mockService);

        var result = await controller.GetAll(
            query, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("Sowndarya", result.Items[0].Name);

        mockService.Verify(s => s.GetStudentsAsync(
            query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetMe_ReturnsCurrentStudent()
    {
        var mockService = new Mock<IStudentService>();
        mockService.Setup(s => s.GetMeAsync(
            1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStudent());

        var controller = CreateStudentController(mockService);

        var result = await controller.GetMe(CancellationToken.None);

        Assert.Equal(1, result.StudentId);
        Assert.Equal("Sowndarya", result.Name);

        mockService.Verify(s => s.GetMeAsync(
            1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateMe_UpdatesCurrentStudent()
    {
        var mockService = new Mock<IStudentService>();
        var request = new UpdateStudentRequest
        {
            Name = "Sowndarya Updated",
            Department = "Information Technology",
            Age = 22,
            CGPA = 9.00m
        };

        var updatedStudent = CreateStudent() with
        {
            Name = "Sowndarya Updated",
            Department = "Information Technology",
            Age = 22,
            CGPA = 9.00m
        };

        mockService.Setup(s => s.UpdateMeAsync(
            1, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedStudent);

        var controller = CreateStudentController(mockService);

        var result = await controller.UpdateMe(
            request, CancellationToken.None);

        Assert.Equal("Sowndarya Updated", result.Name);
        Assert.Equal(22, result.Age);

        mockService.Verify(s => s.UpdateMeAsync(
            1, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_UpdatesStudent_WhenStudentExists()
    {
        var mockService = new Mock<IStudentService>();
        var request = new UpdateStudentRequest
        {
            Name = "Updated Student",
            Department = "IT",
            Age = 22,
            CGPA = 9.00m
        };

        mockService.Setup(s => s.UpdateAsync(
            1, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStudent() with
            {
                Name = "Updated Student",
                Department = "IT"
            });

        var controller = CreateStudentController(mockService);

        var result = await controller.Update(
            1, request, CancellationToken.None);

        Assert.Equal("Updated Student", result.Name);

        mockService.Verify(s => s.UpdateAsync(
            1, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Approve_ReturnsSuccessMessage()
    {
        var mockService = new Mock<IStudentService>();

        mockService.Setup(s => s.ReviewAsync(
            1, StudentStatus.Approved, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var controller = CreateStudentController(mockService);

        var result = await controller.Approve(
            1, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var message = Assert.IsType<ApiMessage>(okResult.Value);

        Assert.Equal("Student approved.", message.Message);

        mockService.Verify(s => s.ReviewAsync(
            1, StudentStatus.Approved, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Reject_ReturnsSuccessMessage()
    {
        var mockService = new Mock<IStudentService>();

        mockService.Setup(s => s.ReviewAsync(
            1, StudentStatus.Rejected, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var controller = CreateStudentController(mockService);

        var result = await controller.Reject(
            1, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var message = Assert.IsType<ApiMessage>(okResult.Value);

        Assert.Equal(
            "Student registration rejected.", message.Message);

        mockService.Verify(s => s.ReviewAsync(
            1, StudentStatus.Rejected, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Delete_ReturnsSuccessMessage()
    {
        var mockService = new Mock<IStudentService>();

        mockService.Setup(s => s.DeleteAsync(
            1, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var controller = CreateStudentController(mockService);

        var result = await controller.Delete(
            1, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var message = Assert.IsType<ApiMessage>(okResult.Value);

        Assert.Equal("Student deleted.", message.Message);

        mockService.Verify(s => s.DeleteAsync(
            1, It.IsAny<CancellationToken>()), Times.Once);
    }
}
