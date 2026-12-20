using Xunit;

namespace Padi.Vies.Test;

[Collection("ViesCollection")]
public sealed class XIVatValidatorTests
{
    [Theory]
    // Standard 9-digit post-2010 format (>= 1,000,000, uses +55 Mod 97)
    [InlineData("XI123456727")]
    [InlineData("xi123456727")]

    // 12-digit group/branch format (9-digit base + 3-digit branch code)
    [InlineData("XI123456727001")]
    [InlineData("XI123456727999")]

    // Legacy 9-digit pre-2010 format (< 1,000,000, uses standard Mod 97)
    [InlineData("XI012345620")]

    // Government Departments (GD000 - GD499)
    [InlineData("XIGD001")]
    [InlineData("XIGD499")]

    // Health Authorities (HA500 - HA999)
    [InlineData("XIHA500")]
    [InlineData("XIHA999")]
    public void IsValid_ValidNorthernIrelandVat_ReturnsSuccess(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);

        Assert.True(result.IsValid, $"VAT '{vatNumber}' is invalid");
    }

    [Theory]
    // Invalid length
    [InlineData("XI12345678")]     // 8 digits (too short)
    [InlineData("XI1234567820")]   // 10 digits (neither 9 nor 12)
    [InlineData("XI1234567820012")]// 13 digits (too long)

    // Non-digits in 9-digit or 12-digit branch suffix
    [InlineData("XI12345678A")]
    [InlineData("XI123456782ABC")] // Invalid non-digit branch code
    [InlineData("XI123+56782")]    // '+' allowed by Sanitize() for IE must fail for XI

    // All-zero base number
    [InlineData("XI000000000")]
    [InlineData("XI000000000001")]

    // Invalid checksums & cross-era mismatch
    [InlineData("XI123456783")]    // Wrong check digits (should be 82)
    [InlineData("XI123456740")]    // Uses pre-2010 checksum (40) on post-2010 number (>= 1,000,000)
    [InlineData("XI012345613")]    // Uses post-2010 checksum (13) on pre-2010 number (< 1,000,000)

    // Invalid GD / HA ranges & lengths
    [InlineData("XIGD500")]        // GD must be < 500
    [InlineData("XIGD999")]
    [InlineData("XIGD01")]         // GD must be 5 chars
    [InlineData("XIHA499")]        // HA must be >= 500
    [InlineData("XIHA000")]
    [InlineData("XIHA50")]         // HA must be 5 chars
    public void IsValid_InvalidNorthernIrelandVat_ReturnsFailure(string vatNumber)
    {
        VatValidationResult result = ViesManager.IsValid(vatNumber);
        Assert.False(result.IsValid, $"VAT '{vatNumber}' is VALID");
    }
}
