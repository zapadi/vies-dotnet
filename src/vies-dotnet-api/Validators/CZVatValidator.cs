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
internal sealed class CzVatValidator(string countryCode) : VatValidatorAbstract(countryCode)
{
    private static ReadOnlySpan<int> Multipliers => [8, 7, 6, 5, 4, 3, 2];

    protected override VatValidationResult OnValidate(string vat)
    {
        ReadOnlySpan<char> vatSpan = vat.AsSpan();

        if (vatSpan.Length is <8 or >10)
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetLengthRangeMessage(8, 10));
        }

        if(!vatSpan.ValidateAllDigits())
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetAllDigitsMessage());
        }

        return vatSpan.Length switch
        {
            8 => Validate8DigitIco(vat, vatSpan),
            9 => Validate9DigitDic(vat, vatSpan),
            10 => Validate10DigitRodneCislo(vat, vatSpan),
            _ => VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage()),
        };
    }

    private VatValidationResult Validate8DigitIco(string vat, ReadOnlySpan<char> vatSpan)
    {
        var sum = 0;
        for (var i = 0; i < 7; i++)
        {
            sum += vatSpan[i].ToInt() * Multipliers[i];
        }

        var checkDigit = 11 - (sum % 11);
        checkDigit = checkDigit switch
        {
            10 => 0,
            11 => 1,
            _ => checkDigit,
        };

        return ValidateChecksumDigit(vat, vatSpan[7].ToInt(), checkDigit);
    }

    private VatValidationResult Validate9DigitDic(string vat, ReadOnlySpan<char> vatSpan)
    {
        // Special tax-office identifier (VČP) starting with 6
        if (vatSpan[0] == '6')
        {
            return VatValidationResult.Success();
        }

        // Pre-1954 Rodné číslo (no check digit, validate YYMMDD date)
        return IsValidRodneCisloDate(vatSpan[..6], allowExtraMonthSeries: false)
            ? VatValidationResult.Success()
            : VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
    }

    private VatValidationResult Validate10DigitRodneCislo(string vat, ReadOnlySpan<char> vatSpan)
    {
        if (!IsValidRodneCisloDate(vatSpan[..6], allowExtraMonthSeries: true))
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
        }

        long first9 = 0;
        for (var i = 0; i < 9; i++)
        {
            first9 = (first9 * 10) + vatSpan[i].ToInt();
        }

        var remainder = (int)(first9 % 11);
        var expectedCheckDigit = remainder == 10 ? 0 : remainder;

        return ValidateChecksumDigit(vat, vatSpan[9].ToInt(), expectedCheckDigit);
    }

    private static bool IsValidRodneCisloDate(ReadOnlySpan<char> yymmdd, bool allowExtraMonthSeries)
    {
        var month = (yymmdd[2].ToInt() * 10) + yymmdd[3].ToInt();
        var day = (yymmdd[4].ToInt() * 10) + yymmdd[5].ToInt();

        switch (month)
        {
            case >= 51 and <= 62: month -= 50; break;
            default:
            {
                switch (allowExtraMonthSeries)
                {
                    case true when month is >= 71 and <= 82: month -= 70; break;
                    case true when month is >= 21 and <= 32: month -= 20; break;
                }

                break;
            }
        }

        if (month is < 1 or > 12 || day is < 1 or > 31)
        {
            return false;
        }

        var maxDays = month switch
        {
            2 => 29,
            4 or 6 or 9 or 11 => 30,
            _ => 31,
        };

        return day <= maxDays;
    }
}
