using FluentAssertions;
using Xunit;

namespace SmtYield.Domain.Tests;

public class YieldCalculatorTests
{
    [Fact]
    public void CalculateFpy_WhenNoEvents_ReturnsOne()
    {
        YieldCalculator.CalculateFpy(Array.Empty<StationEvent>())
            .Should().Be(1.0);
    }

    [Fact]
    public void CalculateFpy_WhenAllPass_ReturnsOne()
    {
        var events = Enumerable.Range(0, 10)
            .Select(i => new StationEvent(i, $"B{i}", "L1", Station.Aoi,
                DateTime.UtcNow, StationResult.Pass, null, 1500));

        YieldCalculator.CalculateFpy(events).Should().Be(1.0);
    }

    [Fact]
    public void CalculateFpy_WhenHalfFail_ReturnsHalf()
    {
        var events = new[]
        {
            new StationEvent(1, "B1", "L1", Station.Aoi, DateTime.UtcNow, StationResult.Pass, null, 1500),
            new StationEvent(2, "B2", "L1", Station.Aoi, DateTime.UtcNow, StationResult.Fail, "X", 1500),
        };

        YieldCalculator.CalculateFpy(events).Should().Be(0.5);
    }

    [Fact]
    public void CalculateRty_IsProductOfFpys()
    {
        var fpyByStation = new Dictionary<Station, double>
        {
            [Station.Loader]  = 0.99,
            [Station.Printer] = 0.98,
            [Station.Mounter] = 0.97,
        };

        // 0.99 × 0.98 × 0.97 ≈ 0.941094
        YieldCalculator.CalculateRty(fpyByStation)
            .Should().BeApproximately(0.941094, 0.0001);
    }

    [Fact]
    public void CalculateByStation_GroupsCorrectly()
    {
        var ts = DateTime.UtcNow;
        var events = new[]
        {
            new StationEvent(1, "B1", "L1", Station.Loader, ts, StationResult.Pass, null, 1500),
            new StationEvent(2, "B1", "L1", Station.Printer, ts, StationResult.Pass, null, 1500),
            new StationEvent(3, "B2", "L1", Station.Loader, ts, StationResult.Pass, null, 1500),
            new StationEvent(4, "B2", "L1", Station.Printer, ts, StationResult.Fail, "INSUFFICIENT", 1500),
        };

        var stats = YieldCalculator.CalculateByStation(events);

        stats[Station.Loader].Throughput.Should().Be(2);
        stats[Station.Loader].Yield.Should().Be(1.0);
        stats[Station.Printer].Throughput.Should().Be(2);
        stats[Station.Printer].Yield.Should().Be(0.5);
    }
}
