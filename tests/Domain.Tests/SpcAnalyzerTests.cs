using FluentAssertions;
using Xunit;

namespace SmtYield.Domain.Tests;

public class SpcAnalyzerTests
{
    [Fact]
    public void Analyze_WhenStableProcess_NoOutOfControl()
    {
        // 全部都是接近 0.99 的穩定良率
        var values = Enumerable.Range(0, 50)
            .Select(_ => 0.99 + (Random.Shared.NextDouble() - 0.5) * 0.001)
            .ToList();

        var chart = SpcAnalyzer.Analyze(values, subgroupSize: 5);

        chart.Points.Should().NotBeEmpty();
        chart.Ucl.Should().BeGreaterThan(chart.CenterLine);
        chart.Lcl.Should().BeLessThan(chart.CenterLine);
        chart.Points.All(p => !p.OutOfControl).Should().BeTrue();
    }

    [Fact]
    public void Analyze_WithOutlier_DetectsOutOfControl()
    {
        var values = Enumerable.Repeat(0.99, 25).ToList();
        // 加一組明顯異常的子組
        values.AddRange(Enumerable.Repeat(0.50, 5));

        var chart = SpcAnalyzer.Analyze(values, subgroupSize: 5);

        chart.Points.Should().Contain(p => p.OutOfControl);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(11)]
    public void Analyze_InvalidSubgroupSize_Throws(int size)
    {
        var act = () => SpcAnalyzer.Analyze(new[] { 1.0, 2.0, 3.0 }, size);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
