using Padi.Vies.Validators;
using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public class IEVatValidatorTests
{
    [Theory]
    // Pre-2013 format (7 digits + check letter)
    [InlineData("IE6492726B")]
    [InlineData("IE1234567T")]
    [InlineData("IE0000000W")] // Remainder 0 -> W
    [InlineData("ie1234567t")] // Lowercase normalized by base class

    // Old-style format (1 digit + [A-Z/+/*] + 5 digits + check letter)
    [InlineData("IE8Z49289F")] // Letter in 2nd position (Z is valid here)
    [InlineData("IE7+12345J")] // '+' in 2nd position
    [InlineData("IE9*54321K")] // '*' in 2nd position

    // 2013+ 9-character format (7 digits + check letter + 2nd letter)
    [InlineData("IE3206488LH")] // Legacy 'H' 9th char
    [InlineData("IE1234567FA")] // Legacy 'A' 9th char
    [InlineData("IE1234567EF")] // Modern non-A/H 9th char ('F')
    [InlineData("IE1234567TW")] // 'W' 9th char (letterValue = 0)
    public void Validate_ValidIrishVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    [InlineData("IE123456T")]    // 7 chars after prefix (too short)
    [InlineData("IE12345678FA")] // 10 chars after prefix (too long)

    // Invalid checksums
    [InlineData("IE6492726A")]   // Pre-2013 wrong check letter (should be B)
    [InlineData("IE8Z49289A")]   // Old-style wrong check letter (should be F)
    [InlineData("IE7+12345A")]   // Old-style '+' wrong check letter (should be J)
    [InlineData("IE3206488AH")]  // 2013+ wrong check letter (should be L)
    [InlineData("IE1234567AF")]  // 2013+ wrong check letter for 'F' (should be E)

    // Invalid trailing letters (X, Y, Z are out of Modulo 23 range A-W)
    [InlineData("IE1234567X")]
    [InlineData("IE1234567Y")]
    [InlineData("IE1234567Z")]
    [InlineData("IE1234567TX")]  // Invalid 9th char 'X'

    // Invalid format / misplaced characters
    [InlineData("IE12345678")]   // 8 digits with no trailing letter
    [InlineData("IE123456789")]  // 9 digits with no trailing letters
    [InlineData("IE7-12345J")]   // '-' is not allowed in 2nd position (only letter, '+', '*')
    [InlineData("IEA123456T")]   // Old-style must start with a digit, not a letter
    [InlineData("IE12345678A")]  // 8 digits + 1 letter (must be 7 digits + 2 letters)
    public void Validate_InvalidIrishVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
