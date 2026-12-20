using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class BGVatValidatorTests
{
    [Theory]
    // 9-digit Legal Entities (EIK)
    [InlineData("BG123456786")] // Standard first-pass check digit
    [InlineData("BG100000086")] // First-pass remainder == 10 -> triggers second-pass (index + 3)
    [InlineData("BG100000550")] // Second-pass remainder == 10 -> check digit 0
    [InlineData("bg123456786")]

    // 10-digit Bulgarian Physical Persons (EGN)
    [InlineData("BG8505151234")] // 1900s birth date (month 05)
    [InlineData("BG0245151238")] // 2000s birth date (+40 -> month 45)
    [InlineData("BG9525151230")] // 1800s birth date (+20 -> month 25)

    // 10-digit Foreign Physical Persons (LNCh - non-EGN date, Mod 10 weights)
    [InlineData("BG1099123458")]

    // 10-digit Miscellaneous Persons (non-EGN date, fails LNCh, passes Misc Mod 11 weights)
    [InlineData("BG1088123455")]
    public void IsValid_ValidBulgarianVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    // Invalid length
    [InlineData("BG12345678")]    // 8 digits (too short)
    [InlineData("BG12345678901")] // 11 digits (too long)

    // Non-digits
    [InlineData("BG12345678A")]
    [InlineData("BG850515123X")]

    // All-zero 9-digit EIK
    [InlineData("BG000000000")]

    // Invalid 9-digit EIK checksums
    [InlineData("BG123456785")] // Wrong check digit (should be 6)
    [InlineData("BG100000087")] // Wrong second-pass check digit (should be 6)
    [InlineData("BG100000551")] // Wrong second-pass remainder=10 check digit (should be 0)

    // Invalid 10-digit numbers (fails EGN date/checksum, LNCh, and Misc)
    [InlineData("BG1099123450")] // Invalid date + fails both LNCh (expects 8) and Misc
    [InlineData("BG8502301235")] // Invalid EGN calendar date (Feb 30) and fails LNCh/Misc
    public void IsValid_InvalidBulgarianVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
