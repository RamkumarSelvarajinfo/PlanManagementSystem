using FluentAssertions;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Domain.Tests.Plans;

public class StepNameTests
{
    [Theory]
    [InlineData("Design")]
    [InlineData("  Build  ")]
    [InlineData("Deploy step")]
    public void Create_WithValidValue_ReturnsTrimmedStepName(string input)
    {
        var stepName = StepName.Create(input);

        stepName.Value.Should().Be(input.Trim());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithNullEmptyOrWhitespace_Throws(string? input)
    {
        var act = () => StepName.Create(input!);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("a")]
    [InlineData("ab")]
    [InlineData("  a  ")]
    public void Create_WithLengthBelowMinimum_Throws(string input)
    {
        var act = () => StepName.Create(input);

        act.Should().Throw<DomainException>()
            .WithMessage("*length must be between 3 and 100*");
    }

    [Fact]
    public void Create_WithLengthAboveMaximum_Throws()
    {
        var input = new string('x', 101);

        var act = () => StepName.Create(input);

        act.Should().Throw<DomainException>()
            .WithMessage("*length must be between 3 and 100*");
    }

    [Fact]
    public void Equals_WithSameNormalizedValue_IsTrue()
    {
        var a = StepName.Create("  Design  ");
        var b = StepName.Create("Design");

        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }
}