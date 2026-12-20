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
internal sealed class BgVatValidator(string countryCode) : VatValidatorAbstract(countryCode)
{
    private static ReadOnlySpan<int> MultipliersPhysicalPerson => [2, 4, 8, 5, 10, 9, 7, 3, 6];
    private static ReadOnlySpan<int> MultipliersForeignPhysicalPerson => [21, 19, 17, 13, 11, 9, 7, 3, 1];
    private static ReadOnlySpan<int> MultipliersMiscellaneous => [4, 3, 2, 7, 6, 5, 4, 3, 2];

    protected override VatValidationResult OnValidate(string vat)
    {
        ReadOnlySpan<char> vatSpan = vat.AsSpan();

        if (vatSpan.Length is not 9 and not 10)
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidRangeDigitsMessage(9, 10));
        }

        if(!vatSpan.ValidateAllDigits())
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetAllDigitsMessage());
        }

        if (vatSpan.Length == 9)
        {
            return Validate9DigitVat(vat, vatSpan);
        }

        return ValidatePhysicalPerson(vatSpan) ??
               ValidateForeignPerson(vatSpan) ??
               ValidateMiscellaneous(vatSpan) ??
               VatValidationDispatcher.InvalidVatFormat(CountryCode, vat);
    }

    private VatValidationResult Validate9DigitVat(string vat, ReadOnlySpan<char> vatSpan)
    {
        if (vatSpan is "000000000")
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
        }

        var sum = 0;

        for (var index = 0; index < 8; index++)
        {
            sum += vatSpan[index].ToInt() * (index + 1);
        }

        var checkDigit = sum % 11;
        if (checkDigit == 10)
        {
            sum = 0;
            for (var index = 0; index < 8; index++)
            {
                sum += vatSpan[index].ToInt() * (index + 3);
            }
            checkDigit = sum % 11;
            if (checkDigit == 10)
            {
                checkDigit = 0;
            }
        }

        return ValidateChecksumDigit(vat, vatSpan[8].ToInt(), checkDigit, VatValidationErrorMessageHelper.GetInvalidChecksumMessage(), CountryCode);
    }

    private static VatValidationResult? ValidatePhysicalPerson(ReadOnlySpan<char> vatSpan)
    {
        // Check date format (YYMMDD)
        vatSpan.Slice(2, 2).TryConvertToInt(out var month);
        vatSpan.Slice(4, 2).TryConvertToInt(out var day);

        // Normalize century offsets: +20 for 1800s, +40 for 2000s
        if (month is >= 41 and <= 52)
        {
            month -= 40;
        }
        else
        {
            if (month is >= 21 and <= 32)
            {
                month -= 20;
            }
        }

        if (month is < 1 or > 12 || day is < 1 or > 31)
        {
            return null;
        }

        var maxDays = month switch
        {
            2 => 29,
            4 or 6 or 9 or 11 => 30,
            _ => 31,
        };

        if (day > maxDays)
        {
            return null;
        }

        var sum = vatSpan.Sum(MultipliersPhysicalPerson);

        var checkDigit = sum % 11;
        if (checkDigit == 10)
        {
            checkDigit = 0;
        }

        return checkDigit == vatSpan[9].ToInt()
            ? VatValidationResult.Success()
            : null;
    }

    private static VatValidationResult? ValidateForeignPerson(ReadOnlySpan<char> vatSpan)
    {
        var sum = vatSpan.Sum(MultipliersForeignPhysicalPerson);

        var checkDigit = sum % 10;
        return checkDigit == vatSpan[9].ToInt()
            ? VatValidationResult.Success()
            : null;
    }

    private static VatValidationResult? ValidateMiscellaneous(ReadOnlySpan<char> vatSpan)
    {
        var sum = vatSpan[..9].Sum(MultipliersMiscellaneous);

        var checkDigit = sum % 11;
        if (checkDigit == 10)
        {
            checkDigit = 0;
        }

        return checkDigit == vatSpan[9].ToInt()
            ? VatValidationResult.Success()
            : null;
    }
}
