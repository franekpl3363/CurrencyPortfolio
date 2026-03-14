using CurrencyPortfolio.Domain.ValueObjects;
using FluentAssertions;

namespace CurrencyPortfolio.UnitTests.Domain.ValueObjects;

public class CurrencyCodeTests
{
    [Fact]
    public void Create_WithValidCode_ReturnsNormalizedUpperCase()
    {
        var code = CurrencyCode.Create("usd");

        code.Value.Should().Be("USD");
    }

    [Fact]
    public void Create_WithMixedCase_NormalizesToUpperCase()
    {
        var code = CurrencyCode.Create("eUr");

        code.Value.Should().Be("EUR");
    }

    [Fact]
    public void Create_WithPln_IsAlwaysValid()
    {
        var code = CurrencyCode.Create("pln");

        code.Value.Should().Be("PLN");
        code.IsPln.Should().BeTrue();
    }

    [Fact]
    public void Create_WithNonPln_IsPlnReturnsFalse()
    {
        var code = CurrencyCode.Create("USD");

        code.IsPln.Should().BeFalse();
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDC")]
    [InlineData("A")]
    public void Create_WithInvalidLength_ThrowsArgumentException(string input)
    {
        var act = () => CurrencyCode.Create(input);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*exactly 3 characters*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithNullOrWhitespace_ThrowsArgumentException(string? input)
    {
        var act = () => CurrencyCode.Create(input!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithWhitespace_TrimsAndValidates()
    {
        var code = CurrencyCode.Create(" gbp ");

        code.Value.Should().Be("GBP");
    }

    [Fact]
    public void Equality_SameValue_AreEqual()
    {
        var a = CurrencyCode.Create("USD");
        var b = CurrencyCode.Create("usd");

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        (a != b).Should().BeFalse();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentValue_AreNotEqual()
    {
        var a = CurrencyCode.Create("USD");
        var b = CurrencyCode.Create("EUR");

        a.Should().NotBe(b);
        (a == b).Should().BeFalse();
    }
}
