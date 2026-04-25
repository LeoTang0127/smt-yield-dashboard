using FluentAssertions;
using Xunit;

namespace SmtYield.Domain.Tests;

public class ParetoAnalyzerTests
{
    [Fact]
    public void TopN_OrdersByCountDescending()
    {
        var ts = DateTime.UtcNow;
        StationEvent E(int id, StationResult r, string? code) =>
            new(id, $"B{id}", "L1", Station.Reflow, ts, r, code, 1500);

        var events = new[]
        {
            E(1, StationResult.Fail, DefectCodes.SolderBall),
            E(2, StationResult.Fail, DefectCodes.SolderBall),
            E(3, StationResult.Fail, DefectCodes.SolderBall),
            E(4, StationResult.Fail, DefectCodes.Bridge),
            E(5, StationResult.Fail, DefectCodes.Tombstone),
            E(6, StationResult.Pass, null),
        };

        var result = ParetoAnalyzer.TopN(events, n: 3);

        result.Should().HaveCount(3);
        result[0].Code.Should().Be(DefectCodes.SolderBall);
        result[0].Count.Should().Be(3);
        result[0].Ratio.Should().BeApproximately(0.6, 0.001); // 3/5
    }

    [Fact]
    public void TopN_FilterByStation_OnlyReturnsThatStation()
    {
        var ts = DateTime.UtcNow;
        var events = new[]
        {
            new StationEvent(1, "B1", "L1", Station.Reflow, ts, StationResult.Fail, DefectCodes.Bridge, 1500),
            new StationEvent(2, "B2", "L1", Station.Mounter, ts, StationResult.Fail, DefectCodes.Tombstone, 1500),
        };

        var reflowOnly = ParetoAnalyzer.TopN(events, filterStation: Station.Reflow);

        reflowOnly.Should().HaveCount(1);
        reflowOnly[0].Code.Should().Be(DefectCodes.Bridge);
    }
}
