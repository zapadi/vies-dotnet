using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class CzechVatValidatorTests
{
    [Theory]
    // 8-digit Legal Entities (IČO)
    [InlineData("CZ25123891")] // Standard check digit
    [InlineData("CZ10000020")] // Check digit 10 -> 0 edge case
    [InlineData("CZ10000071")] // Check digit 11 -> 1 edge case
    [InlineData("cz25123891")]

    // 9-digit Special Tax-Office Identifiers (VČP starting with 6)
    [InlineData("CZ612345678")]
    [InlineData("CZ600000001")]

    // 9-digit Pre-1954 Rodné číslo (YYMMDDXXX, no check digit)
    [InlineData("CZ530515123")] // Male birthdate (May 15, 1953)
    [InlineData("CZ486224456")] // Female birthdate (+50 -> Dec 24, 1948)

    // 10-digit Rodné číslo (YYMMDDXXXX, Mod 11 check digit)
    [InlineData("CZ8505151237")] // Male birthdate (May 15, 1985)
    [InlineData("CZ9062244565")] // Female birthdate (+50 -> Dec 24, 1990)
    [InlineData("CZ0523107893")] // Extra male month series (+20 -> Mar 10, 2005)
    [InlineData("CZ8001011030")] // Remainder == 10 -> check digit 0 edge case
    public void IsValid_ValidCzechVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    [InlineData("CZ1234567")]     // 7 digits (too short)
    [InlineData("CZ12345678901")] // 11 digits (too long)

    // Non-digits
    [InlineData("CZ2512389A")]
    [InlineData("CZ850515123X")]

    // Invalid 8-digit IČO checksums
    [InlineData("CZ25123892")] // Wrong check digit (should be 1)
    [InlineData("CZ10000029")] // Wrong check digit on remainder=10 case (should be 0)
    [InlineData("CZ10000070")] // Wrong check digit on remainder=11 case (should be 1)

    // Invalid 9-digit Pre-1954 Rodné číslo (not starting with 6, invalid date)
    [InlineData("CZ531315123")] // Invalid month 13
    [InlineData("CZ530230123")] // Invalid day Feb 30
    [InlineData("CZ532515123")] // Extra month series (+20) not allowed on 9-digit format

    // Invalid 10-digit Rodné číslo (bad checksum or invalid date)
    [InlineData("CZ8505151238")] // Wrong check digit (should be 7)
    [InlineData("CZ8001011031")] // Wrong check digit on remainder=10 case (should be 0)
    [InlineData("CZ8513151234")] // Invalid month 13
    [InlineData("CZ8504311235")] // Invalid day Apr 31
    public void IsValid_InvalidCzechVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
