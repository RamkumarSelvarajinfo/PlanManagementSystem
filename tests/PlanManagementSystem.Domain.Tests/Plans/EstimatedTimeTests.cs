using FluentAssertions;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Domain.Tests.Plans;

public class EstimatedTimeTests
{
    [Theory]
    [InlineData("45m", 45)]
    [InlineData("1m", 1)]
    [InlineData("479m", 479)]
    [InlineData("1h", 60)]
    [InlineData("2h", 120)]
    [InlineData("7h", 420)]
    [InlineData("1h 30m", 90)]
    [InlineData("2h 15m", 135)]
    [InlineData("  1h  30m  ", 90)]
    [InlineData("1H 30M", 90)]
    [InlineData("90m", 90)]
    public void Parse_WithValidInput_ReturnsCorrectMinutes(string input, int expectedMinutes)
    {
        var result = EstimatedTime.Parse(input);

        result.TotalMinutes.Should().Be(expectedMinutes);
    }

    [Theory]
    [InlineData("0m")]
    [InlineData("0h")]
    [InlineData("0h 0m")]
    [InlineData("480m")]
    [InlineData("8h")]
    [InlineData("8h 0m")]
    [InlineData("-30m")]
    [InlineData("-1h")]
    [InlineData("1h -5m")]
    [InlineData("1h 60m")]
    [InlineData("1h 60")]
    [InlineData("abc")]
    [InlineData("1 h")]
    [InlineData("1hour")]
    [InlineData("1h30m")]
    [InlineData("01:30")]
    [InlineData("1m 1h")]
    [InlineData("h")]
    [InlineData("m")]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_WithInvalidInput_ThrowsDomainException(string input)
    {
        var act = () => EstimatedTime.Parse(input);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Parse_WithNull_Throws()
    {
        var act = () => EstimatedTime.Parse(null!);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(480)]
    [InlineData(1000)]
    public void FromMinutes_WithOutOfRange_Throws(int minutes)
    {
        var act = () => EstimatedTime.FromMinutes(minutes);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(60)]
    [InlineData(90)]
    [InlineData(479)]
    public void FromMinutes_WithValidRange_Returns(int minutes)
    {
        var result = EstimatedTime.FromMinutes(minutes);

        result.TotalMinutes.Should().Be(minutes);
    }

    [Theory]
    [InlineData(45, "45m")]
    [InlineData(60, "1h")]
    [InlineData(90, "1h 30m")]
    [InlineData(135, "2h 15m")]
    [InlineData(120, "2h")]
    public void Display_ReturnsHumanReadableForm(int minutes, string expected)
    {
        var result = EstimatedTime.FromMinutes(minutes);

        result.Display.Should().Be(expected);
    }

    [Fact]
    public void Equals_WithSameMinutes_IsTrue()
    {
        var a = EstimatedTime.Parse("1h 30m");
        var b = EstimatedTime.Parse("90m");

        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentMinutes_IsFalse()
    {
        var a = EstimatedTime.Parse("1h");
        var b = EstimatedTime.Parse("30m");

        a.Equals(b).Should().BeFalse();
    }

    [Fact]
    public void ToString_ReturnsDisplay()
    {
        var et = EstimatedTime.Parse("2h 30m");

        et.ToString().Should().Be("2h 30m");
    }
}