using Microsoft.AspNetCore.Mvc;
using Moq;
using NetwarmAnalytics.API.Controllers;
using NetwarmAnalytics.API.Models;
using NetwarmAnalytics.API.Services;
using Xunit;

namespace NetwarmAnalytics.Tests;

public class BalanceCalculatorTests
{
    private readonly BalanceCalculator _calculator = new();

    [Fact]
    public void Evaluate_WhenImbalanceWithinThreshold_ReturnsNoLeak()
    {
        // Arrange (FR-2, FR-3)
        decimal supply = 400.0m, ret = 398.8m, threshold = 0.50m;

        // Act
        var result = _calculator.Evaluate(supply, ret, threshold);

        // Assert
        Assert.Equal(0.30m, result.ImbalancePct);
        Assert.Equal(1.200m, result.LossM3);
        Assert.False(result.IsLeak);
    }

    [Fact]
    public void Evaluate_WhenImbalanceExceedsThreshold_DetectsLeak()
    {
        // Arrange (FR-2, FR-3)
        decimal supply = 420.0m, ret = 405.3m, threshold = 0.50m;

        // Act
        var result = _calculator.Evaluate(supply, ret, threshold);

        // Assert
        Assert.Equal(3.50m, result.ImbalancePct);
        Assert.Equal(14.700m, result.LossM3);
        Assert.True(result.IsLeak);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-50, 10)]
    public void Evaluate_WhenSupplyNonPositive_ReturnsZeroWithoutException(decimal supply, decimal ret)
    {
        var result = _calculator.Evaluate(supply, ret, 0.50m);
        Assert.Equal((0m, 0m, false), result);
    }
}

public class NetwarmAnalyticsControllerTests
{
    private readonly Mock<INetwarmRepository> _repoMock = new();
    private readonly Mock<IBalanceCalculator> _calcMock = new();
    private readonly NetwarmAnalyticsController _controller;

    public NetwarmAnalyticsControllerTests()
    {
        _controller = new NetwarmAnalyticsController(_repoMock.Object, _calcMock.Object);
    }

    [Fact]
    public async Task CalculateBalance_WhenLeakDetected_CreatesIncidentAndReturns201()
    {
        // Arrange (FR-4)
        var contour = new HeatingContour { Id = 1, Name = "Магистраль Север-1", MaxImbalancePct = 0.50m };
        var request = new BalanceCalculateRequest(1, 420.0m, 405.3m);

        _repoMock.Setup(r => r.GetContourByIdAsync(1)).ReturnsAsync(contour);
        _calcMock.Setup(c => c.Evaluate(420.0m, 405.3m, 0.50m)).Returns((3.50m, 14.700m, true));
        _repoMock.Setup(r => r.CreateIncidentAsync(It.IsAny<LeakIncident>()))
                 .Callback<LeakIncident>(inc => inc.Id = 14)
                 .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        // Act
        var actionResult = await _controller.CalculateBalance(request);

        // Assert
        var createdResult = Assert.IsType<CreatedAtRouteResult>(actionResult.Result);
        var dto = Assert.IsType<BalanceCalculateResponse>(createdResult.Value);
        Assert.True(dto.IsLeakDetected);
        Assert.Equal(14L, dto.IncidentId);
        _repoMock.Verify(r => r.CreateIncidentAsync(It.IsAny<LeakIncident>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CalculateBalance_WhenInvalidVolumes_Returns400BadRequest()
    {
        // Arrange (FR-5)
        var request = new BalanceCalculateRequest(1, 0m, 120m);

        // Act
        var actionResult = await _controller.CalculateBalance(request);

        // Assert
        Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        _repoMock.Verify(r => r.GetContourByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task CalculateBalance_WhenContourNotFound_Returns404NotFound()
    {
        // Arrange (FR-5)
        var request = new BalanceCalculateRequest(999, 300m, 299m);
        _repoMock.Setup(r => r.GetContourByIdAsync(999)).ReturnsAsync((HeatingContour?)null);

        // Act
        var actionResult = await _controller.CalculateBalance(request);

        // Assert
        Assert.IsType<NotFoundObjectResult>(actionResult.Result);
    }
}
