using FluentAssertions;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Domain.Tests.Plans;

public class PlanNameTests
{
    [Theory]
    [InlineData("My Plan")]
    [InlineData(" abc ")]
    [InlineData("Plan-2026-Release")]
    [InlineData("   Trimmed Plan   ")]
    public void Create_WithValidValue_ReturnsTrimmedPlanName(string input)
    {
        var planName = PlanName.Create(input);

        planName.Value.Should().NotBeNullOrWhiteSpace();
        planName.Value.Should().Be(input.Trim());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData(null)]
    public void Create_WithNullEmptyOrWhitespace_Throws(string? input)
    {
        var act = () => PlanName.Create(input!);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("a")]
    [InlineData("  ab  ")]
    public void Create_WithLengthBelowMinimum_Throws(string input)
    {
        var act = () => PlanName.Create(input);

        act.Should().Throw<DomainException>()
            .WithMessage("*length must be between 3 and 100*");
    }

    [Fact]
    public void Create_WithLengthAboveMaximum_Throws()
    {
        var input = new string('x', 101);

        var act = () => PlanName.Create(input);

        act.Should().Throw<DomainException>()
            .WithMessage("*length must be between 3 and 100*");
    }

    [Fact]
    public void Create_WithLengthAtBoundaries_Succeeds()
    {
        var min = new string('a', PlanName.MinLength);
        var max = new string('a', PlanName.MaxLength);

        PlanName.Create(min).Value.Should().HaveLength(PlanName.MinLength);
        PlanName.Create(max).Value.Should().HaveLength(PlanName.MaxLength);
    }

    [Fact]
    public void Equals_WithSameNormalizedValue_IsTrue()
    {
        var a = PlanName.Create("  My Plan  ");
        var b = PlanName.Create("My Plan");

        (a == b).Should().BeTrue();
        a.Equals(b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentValue_IsFalse()
    {
        var a = PlanName.Create("Plan A");
        var b = PlanName.Create("Plan B");

        a.Equals(b).Should().BeFalse();
    }

    [Fact]
    public void ToString_ReturnsValue()
    {
        var name = PlanName.Create("My Plan");

        name.ToString().Should().Be("My Plan");
    }
}