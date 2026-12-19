using Padi.Vies.Validators;
using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class EsVatValidatorTests
{
    [Theory]
    [InlineData("ES00000000T")] // Remainder 0 -> T
    [InlineData("ES12345678Z")]
    [InlineData("ES12345678z")]

    [InlineData("ESX1234567L")]
    [InlineData("ESY1234567X")]
    [InlineData("ESZ1234567R")]

    [InlineData("ESA58818501")]
    [InlineData("ESB12345674")]

    [InlineData("ESC12345674")] // Numeric control
    [InlineData("ESC1234567D")] // Alphabetic control (4 -> D in JABCDEFGHI)
    [InlineData("ESJ12345674")]
    [InlineData("ESV1234567D")]
    public void OnValidate_ValidSpanishVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    [InlineData("ES12345678")]
    [InlineData("ES1234567890")]

    [InlineData("ES12345678A")] // DNI wrong letter (should be Z)
    [InlineData("ESX1234567A")] // NIE wrong letter (should be L)
    [InlineData("ESK1234567A")] // Special NIF wrong letter (should be S)
    [InlineData("ESA58818502")] // CIF wrong check digit (should be 1)

    [InlineData("ESA5881850A")] // 'A' must end in a digit, not 'A'
    [InlineData("ESB1234567D")] // 'B' must end in a digit, not 'D'
    [InlineData("ESP28000005")] // 'P' must end in a letter, not '5'
    [InlineData("ESW00123451")] // 'W' must end in a letter, not '1'
    [InlineData("ES123456789")] // DNI cannot end in a digit
    [InlineData("ESX12345678")] // NIE cannot end in a digit

    [InlineData("ESI1234567A")] // 'I' is not a valid prefix
    [InlineData("ESO1234567A")] // 'O' is not a valid prefix
    [InlineData("EST1234567A")] // 'T' is not a valid prefix
    [InlineData("ES12345678I")] // 'I' is never a Mod 23 letter
    [InlineData("ES12345678O")] // 'O' is never a Mod 23 letter
    [InlineData("ES12345678U")] // 'U' is never a Mod 23 letter
    [InlineData("ES12345678Ñ")] // 'Ñ' is never a Mod 23 letter

    [InlineData("ESA123B5674")]
    [InlineData("ES1234 678Z")]
    [InlineData("ESK1234567S")]
    [InlineData("ESL1234567S")]
    [InlineData("ESM1234567S")]
    [InlineData("ESP2800000E")]
    [InlineData("ESW0012345A")]
    public void OnValidate_InvalidSpanishVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
