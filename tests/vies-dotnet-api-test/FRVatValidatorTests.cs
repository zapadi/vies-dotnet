using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class FRVatValidatorTests
{
    [Theory]
    [InlineData("FR27552032534")]
    [InlineData("FR81775670417")]
    [InlineData("FR82542065479")]
    [InlineData("FR03100000207")]
    [InlineData("fr27552032534")]

    // Monaco VAT number (000-prefixed 9-digit ID, skips SIREN Luhn check)
    [InlineData("FR12000147537")]

    // Alphanumeric keys (valid letters excluding I and O + Luhn-valid SIREN)
    [InlineData("FR4Z552032534")]
    [InlineData("FRK9775670417")]
    [InlineData("FRAB542065479")]
    public void IsValid_ValidFrenchVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    // Invalid length
    [InlineData("FR2755203253")]   // 10 chars after FR (too short)
    [InlineData("FR275520325340")] // 12 chars after FR (too long)

    // Banned key letters ('I' and 'O') and non-alphanumeric chars ('+', '*')
    [InlineData("FRI1552032534")]
    [InlineData("FRO1552032534")]
    [InlineData("FR1I552032534")]
    [InlineData("FR1O552032534")]
    [InlineData("FR+1552032534")]
    [InlineData("FR*1552032534")]

    // Invalid numeric Mod 97 key checksum
    [InlineData("FR28552032534")] // Key should be 27, not 28
    [InlineData("FR00552032534")]

    // Invalid SIREN Luhn checksum (non-000 prefix)
    [InlineData("FR64552032535")] // Valid Mod 97 key (64) for 552032535, but 552032535 fails Luhn

    // Non-digits in 9-digit SIREN section
    [InlineData("FR2755203253A")]
    public void IsValid_InvalidFrenchVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
