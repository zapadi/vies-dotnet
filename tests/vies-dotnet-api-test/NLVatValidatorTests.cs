using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class NLVatValidatorTests
{
    [Theory]
    // Pre-2020 format (Modulus 11 on first 9 digits)
    [InlineData("NL004495445B01")]
    [InlineData("NL800000006B01")] // Mod 11 valid (72 % 11 == 6)
    [InlineData("NL100000010B01")] // Mod 11 remainder 0 -> 9th digit 0
    [InlineData("nl004495445b01")]

    // Post-2020 format
    [InlineData("NL123456789B13")] // Fails Mod 11, passes Mod 97 (23211234567891113 % 97 == 1)
    [InlineData("NL000000001B64")] // Fails Mod 11, passes Mod 97 (23210000000011164 % 97 == 1)
    public void IsValid_ValidDutchVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    [InlineData("NL004495445B0")]   // 11 chars (too short)
    [InlineData("NL004495445B012")] // 13 chars (too long)

    // Invalid format / missing 'B' / '00' suffix / all-zero base
    [InlineData("NL004495445A01")]  // 10th char must be 'B'
    [InlineData("NL004495445B00")]  // Suffix cannot be '00' (must be 01-99)
    [InlineData("NL000000000B01")]  // All-zero base number
    [InlineData("NL00449544AB01")]  // Non-digit in first 9 chars
    [InlineData("NL004495445B0A")]  // Non-digit in last 2 chars

    // Invalid checksums (fails BOTH Mod 11 and Mod 97)
    [InlineData("NL004495446B01")]  // Wrong 9th digit for Mod 11 and fails Mod 97
    [InlineData("NL100000000B02")]  // Mod 11 remainder == 10 must NOT wrap to 0
    [InlineData("NL123456789B58")]  // Off-by-one on post-2020 Mod 97 check
    public void IsValid_InvalidDutchVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
