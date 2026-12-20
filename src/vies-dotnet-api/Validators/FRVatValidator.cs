/*
   Copyright 2017-2026 Adrian Popescu.
   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at
       http://www.apache.org/licenses/LICENSE-2.0
   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using System;
using Padi.Vies.Errors;
using Padi.Vies.Internal.Extensions;

namespace Padi.Vies.Validators;

/// <summary>
///
/// </summary>
internal sealed class FrVatValidator(string countryCode) : VatValidatorAbstract(countryCode)
{
    protected override VatValidationResult OnValidate(string vat)
    {
        ReadOnlySpan<char> vatSpan = vat.AsSpan();

        if (vatSpan.Length != 11)
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetLengthMessage(11));
        }

        ReadOnlySpan<char> validationKey = vatSpan[..2];
        ReadOnlySpan<char> numericPart = vatSpan[2..];

        if (!IsValidKeyChar(validationKey[0]) || !IsValidKeyChar(validationKey[1]))
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
        }

        if(!numericPart.ValidateAllDigits())
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, "Characters from position 3 onwards must be digits");
        }

        // Alphanumeric keys (at least one letter in [A-H, J-N, P-Z]) do not use the numeric Mod 97 key check
        if (!validationKey.TryConvertToInt(out var keyValue))
        {
            return VatValidationResult.Success();
        }

        if (!numericPart.TryConvertToInt(out var numericValue))
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, "Invalid numeric format for characters from position 3 onwards");
        }

        var checkDigit = (12 + 3 * (numericValue % 97)) % 97;

        return ValidateChecksumDigit(vat, keyValue, checkDigit);
    }

    private static bool IsValidKeyChar(char c) => char.IsAsciiDigit(c) || (c is >= 'A' and <= 'Z' and not ('I' or 'O'));

    private static bool IsValidLuhn(ReadOnlySpan<char> digits)
    {
        var sum = 0;
        var doubleDigit = false;

        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var digit = digits[i].ToInt();
            if (doubleDigit)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }
}
