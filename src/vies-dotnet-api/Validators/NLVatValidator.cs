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
internal sealed class NlVatValidator(string countryCode) : VatValidatorAbstract(countryCode)
{
    private static ReadOnlySpan<int> Multipliers => [9, 8, 7, 6, 5, 4, 3, 2];

    protected override VatValidationResult OnValidate(string vat)
    {
        ReadOnlySpan<char> vatSpan = vat.AsSpan();

        if (vatSpan.Length != 12)
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetLengthMessage(12));
        }

        if(!vatSpan.ValidateAllDigits(0, 9))
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidRangeDigitsMessage(0, 9));
        }

        if (vatSpan[9] != 'B')
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidCharacterAtMessage(10, "'B'"));
        }

        if (!char.IsAsciiDigit(vatSpan[10]) || !char.IsAsciiDigit(vatSpan[11]))
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidNumberMessage());
        }

        // Sub-entity suffix after 'B' must be 01-99 ("00" is invalid) and base cannot be all zeros
        if ((vatSpan[10] == '0' && vatSpan[11] == '0') || vatSpan[..9] is "000000000")
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
        }

        // Old VAT numbers (pre-2020) - Modulus 11 test (remainder 10 is invalid)
        var sum = vatSpan[..8].Sum(Multipliers);
        if ((sum % 11) == vatSpan[8].ToInt())
        {
            return VatValidationResult.Success();
        }

        // New VAT numbers (post 2020) - IBAN-style Modulus 97 test
        Span<char> mod97Input = stackalloc char[17];

        ReadOnlySpan<char> nlValue = ['2','3','2','1'];
        ReadOnlySpan<char> bValueMap = ['1','1'];

        nlValue.CopyTo(mod97Input);
        vatSpan[..9].CopyTo(mod97Input[4..]);

        bValueMap.CopyTo(mod97Input[13..]);
        vatSpan[10..].CopyTo(mod97Input[15..]);

        if (!((ReadOnlySpan<char>)mod97Input).TryConvertToLong(out var nr))
        {
            return VatValidationDispatcher.InvalidVatFormat(CountryCode, vat, VatValidationErrorMessageHelper.GetInvalidFormatMessage());
        }

        return ValidateChecksumDigit(vat, nr % 97 == 1);
    }
}
