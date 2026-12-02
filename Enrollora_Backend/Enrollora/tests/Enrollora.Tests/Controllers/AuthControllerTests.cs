
using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Enrollora.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _service = new();
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _controller = new AuthController(_service.Object);
    }

    private static RegisterStudentRequest CreateRegisterRequest()
    {
        return new RegisterStudentRequest
        {
            Name = "Alice",
            Email = "alice@test.com",
            Password = "Password@123",
            Department = "Computer Science",
            Age = 21,
            CGPA = 8.5m
        };
    }

    private static LoginRequest CreateLoginRequest()
    {
        return new LoginRequest
        {
            Email = "alice@test.com",
            Password = "Password@123"
        };
    }

    private static LoginResponse CreateLoginResponse()
    {
        return new LoginResponse(
            "sample-jwt-token",
            "Student",
            "Alice",
            "alice@test.com",
            DateTime.UtcNow.AddHours(1));
    }

    [Fact]
    public async Task Register_ReturnsCreatedResult()
    {
        var request = CreateRegisterRequest();

        _service
            .Setup(x => x.RegisterAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _controller.Register(
            request, CancellationToken.None);

        var createdResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);

        var message = Assert.IsType<ApiMessage>(createdResult.Value);

        Assert.Equal(
            "Registration submitted. Wait for administrator approval.",
            message.Message);
    }

    [Fact]
    public async Task Register_CallsServiceWithCorrectRequest()
    {
        var request = CreateRegisterRequest();

        _service
            .Setup(x => x.RegisterAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _controller.Register(request, CancellationToken.None);

        _service.Verify(
            x => x.RegisterAsync(request, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task Login_ReturnsOkResultWithLoginResponse()
    {
        var request = CreateLoginRequest();
        var expected = CreateLoginResponse();

        _service
            .Setup(x => x.LoginAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _controller.Login(
            request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);

        var response = Assert.IsType<LoginResponse>(okResult.Value);

        Assert.Equal(expected.Token, response.Token);
        Assert.Equal(expected.Role, response.Role);
        Assert.Equal(expected.Name, response.Name);
        Assert.Equal(expected.Email, response.Email);
    }

    [Fact]
    public async Task Login_CallsServiceWithCorrectRequest()
    {
        var request = CreateLoginRequest();

        _service
            .Setup(x => x.LoginAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateLoginResponse());

        await _controller.Login(request, CancellationToken.None);

        _service.Verify(
            x => x.LoginAsync(request, CancellationToken.None),
            Times.Once);
    }
}
