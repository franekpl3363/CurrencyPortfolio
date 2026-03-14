using CurrencyPortfolio.Domain.ValueObjects;
using FluentAssertions;

namespace CurrencyPortfolio.UnitTests.Domain.ValueObjects;

public class MoneyAmountTests
{
    [Fact]
    public void Create_WithPositiveValue_Succeeds()
    {
        var amount = MoneyAmount.Create(100.50m);

        amount.Value.Should().Be(100.50m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Create_WithZeroOrNegative_ThrowsArgumentException(decimal value)
    {
        var act = () => MoneyAmount.Create(value);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*positive*");
    }

    [Fact]
    public void Zero_ReturnsZeroValue()
    {
        var zero = MoneyAmount.Zero();

        zero.Value.Should().Be(0m);
    }

    [Fact]
    public void Add_TwoAmounts_ReturnsSum()
    {
        var a = MoneyAmount.Create(100m);
        var b = MoneyAmount.Create(50.25m);

        var result = a.Add(b);

        result.Value.Should().Be(150.25m);
    }

    [Fact]
    public void Subtract_SufficientFunds_ReturnsDifference()
    {
        var a = MoneyAmount.Create(100m);
        var b = MoneyAmount.Create(40m);

        var result = a.Subtract(b);

        result.Value.Should().Be(60m);
    }

    [Fact]
    public void Subtract_InsufficientFunds_ThrowsInvalidOperationException()
    {
        var a = MoneyAmount.Create(40m);
        var b = MoneyAmount.Create(100m);

        var act = () => a.Subtract(b);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*negative*");
    }

    [Fact]
    public void Subtract_ExactAmount_ReturnsZero()
    {
        var a = MoneyAmount.Create(500m);
        var b = MoneyAmount.Create(500m);

        var result = a.Subtract(b);

        result.Value.Should().Be(0m);
    }

    [Fact]
    public void RoundConversionResult_AppliesBankersRounding()
    {
        // 0.12345 rounds to 0.1234 (banker's rounding - round to even)
        var result = MoneyAmount.RoundConversionResult(0.12345m);
        result.Value.Should().Be(0.1234m);

        // 0.12355 rounds to 0.1236 (banker's rounding - round to even)
        var result2 = MoneyAmount.RoundConversionResult(0.12355m);
        result2.Value.Should().Be(0.1236m);

        // 0.12335 rounds to 0.1234 (banker's rounding - round to even)
        var result3 = MoneyAmount.RoundConversionResult(0.12335m);
        result3.Value.Should().Be(0.1234m);
    }

    [Fact]
    public void RoundConversionResult_WithFourDecimals_NoChange()
    {
        var result = MoneyAmount.RoundConversionResult(123.4567m);

        result.Value.Should().Be(123.4567m);
    }

    [Fact]
    public void Equality_SameValue_AreEqual()
    {
        var a = MoneyAmount.Create(100m);
        var b = MoneyAmount.Create(100m);

        a.Should().Be(b);
        (a == b).Should().BeTrue();
    }

    [Fact]
    public void Comparison_GreaterThan_Works()
    {
        var a = MoneyAmount.Create(200m);
        var b = MoneyAmount.Create(100m);

        (a > b).Should().BeTrue();
        (b < a).Should().BeTrue();
    }
}
