using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Services;
using Moq;

namespace Enrollora.Tests.Controllers;

public class DashboardControllerTests
{
    private readonly Mock<IDashboardService> _service = new();

    private static DashboardSummary CreateSummary() =>
        new DashboardSummary(
            100,
            10,
            70,
            20,
            15,
            12,
            80,
            5,
            3,
            8.45m,
            150
        );

    [Fact]
    public async Task GetSummary_ReturnsDashboardSummary()
    {
        var expected = CreateSummary();

        _service
            .Setup(x => x.GetSummaryAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = new DashboardController(_service.Object);

        var result = await controller.GetSummary(
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(100, result.TotalStudents);
        Assert.Equal(10, result.PendingApprovals);
        Assert.Equal(70, result.ApprovedStudents);
        Assert.Equal(20, result.RejectedStudents);
        Assert.Equal(15, result.TotalCourses);
        Assert.Equal(12, result.ActiveCourses);
        Assert.Equal(80, result.ActiveEnrollments);
        Assert.Equal(5, result.CancelledEnrollments);
        Assert.Equal(3, result.PendingCancellationRequests);
        Assert.Equal(8.45m, result.AverageCgpa);
        Assert.Equal(150, result.TotalAvailableSeats);
    }

    [Fact]
    public async Task GetSummary_CallsDashboardServiceOnce()
    {
        _service
            .Setup(x => x.GetSummaryAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateSummary());

        var controller = new DashboardController(_service.Object);

        await controller.GetSummary(CancellationToken.None);

        _service.Verify(
            x => x.GetSummaryAsync(CancellationToken.None),
            Times.Once);
    }
}