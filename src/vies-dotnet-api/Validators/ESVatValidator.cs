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
internal sealed class EsVatValidator(string countryCode) : VatValidatorAbstract(countryCode)
{
    private const string Mod23Letters = "TRWAGMYFPDXBNJZSQVHLCKE";
    private const string CifControlLetters = "JABCDEFGHI";

    protected override VatValidationResult OnValidate(string vat)
    {
        ReadOnlySpan<char> vatSpan = vat.AsSpan();

        var length = vatSpan.Length;

        if (length != 9)
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetLengthMessage(9));
        }

        var firstChar = vatSpan[0];
        var lastChar = vatSpan[^1];

        ReadOnlySpan<char> middleDigits = vatSpan.Slice(1, 7);

        if(!middleDigits.ValidateAllDigits())
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetAllDigitsMessage());
        }

        // 1. DNI: 8 digits + Mod23 control letter
        if (char.IsAsciiDigit(firstChar))
        {
            if (!char.IsAsciiDigit(lastChar) && IsValidDni(firstChar, middleDigits, lastChar))
            {
                return VatValidationResult.Success();
            }
            return InvalidChecksumOrFormat(vat);
        }

        // 2. NIE: [X, Y, Z] + 7 digits + Mod23 control letter
        if (firstChar is 'X' or 'Y' or 'Z')
        {
            var niePrefixDigit = firstChar switch
            {
                'X' => '0',
                'Y' => '1',
                _ => '2',
            };

            if (!char.IsAsciiDigit(lastChar) && IsValidDni(niePrefixDigit, middleDigits, lastChar))
            {
                return VatValidationResult.Success();
            }
            return InvalidChecksumOrFormat(vat);
        }

        // 3. Legal Entities (CIF) & Special NIFs (K, L, M)
        if (IsValidCif(firstChar, middleDigits, lastChar))
        {
            return VatValidationResult.Success();
        }

        return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
    }

    private static bool IsValidDni(char firstDigit, ReadOnlySpan<char> middleDigits, char controlLetter)
    {
        var number = firstDigit.ToInt();
        for (var i = 0; i < middleDigits.Length; i++)
        {
            number = (number * 10) + (middleDigits[i].ToInt());
        }

        return Mod23Letters[number % 23] == controlLetter;
    }

    private static bool IsValidSpecialNif(ReadOnlySpan<char> middleDigits, char controlLetter)
    {
        var number = 0;
        for (var i = 0; i < middleDigits.Length; i++)
        {
            number = (number * 10) + (middleDigits[i].ToInt());
        }

        return Mod23Letters[number % 23] == controlLetter;
    }

    private static bool IsValidCif(char prefix, ReadOnlySpan<char> digits, char controlChar)
    {
        var evenSum = 0;
        var oddSum = 0;

        for (var i = 0; i < digits.Length; i++)
        {
            var digit = digits[i].ToInt();

            // 0-based index: even indices (0, 2, 4, 6) correspond to odd positions (1st, 3rd, 5th, 7th)
            if ((i & 1) == 0)
            {
                var doubled = digit * 2;
                oddSum += doubled >= 10 ? doubled - 9 : doubled;
            }
            else
            {
                evenSum += digit;
            }
        }

        var total = evenSum + oddSum;
        var checkDigit = (10 - (total % 10)) % 10;

        var expectedDigitChar = (char)('0' + checkDigit);
        var expectedLetterChar = CifControlLetters[checkDigit];

        return prefix switch
        {
            // Must end with a digit
            'A' or 'B' or 'E' or 'H' => controlChar == expectedDigitChar,

            // Must end with a letter (includes K, L, M special NIFs)
            'K' or 'L' or 'M' or 'N' or 'P' or 'Q' or 'R' or 'S' or 'W' =>
                controlChar == expectedLetterChar,

            // Can end with either a digit or a letter
            'C' or 'D' or 'F' or 'G' or 'J' or 'U' or 'V' =>
                controlChar == expectedDigitChar || controlChar == expectedLetterChar,

            _ => false,
        };
    }

    private VatValidationResult InvalidChecksumOrFormat(string vat) =>
        VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());

}
