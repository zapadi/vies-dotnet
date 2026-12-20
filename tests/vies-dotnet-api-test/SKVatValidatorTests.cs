using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class SKVatValidatorTests
{
    [Theory]
    [InlineData("SK2022749619")] // Exceeds int.MaxValue (tests 64-bit math)
    [InlineData("SK1020000003")] // Starts with 1, 3rd digit 2, divisible by 11
    [InlineData("SK9999999999")] // Starts with 9, 3rd digit 9, divisible by 11
    [InlineData("sk2022749619")]
    public void IsValid_ValidSlovakVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    // Invalid length
    [InlineData("SK202274961")]   // 9 digits (too short)
    [InlineData("SK20227496190")] // 11 digits (too long)

    // Non-digits
    [InlineData("SK202274961A")]
    [InlineData("SK20A2749619")]

    // Invalid 1st digit (cannot be 0)
    [InlineData("SK0022749610")]

    // Invalid 3rd digit (cannot be 0, 1, or 5)
    [InlineData("SK2002749612")]
    [InlineData("SK2012749611")]
    [InlineData("SK2052749617")]

    // Invalid checksum (not divisible by 11)
    [InlineData("SK2022749618")]
    [InlineData("SK1020000005")]
    public void IsValid_InvalidSlovakVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
