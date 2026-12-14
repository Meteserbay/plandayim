using Plandayim.Application.Common;

namespace Plandayim.Infrastructure.Common;

/// <summary>
/// Türkiye telefon numaralarını doğrular ve tek biçime getirir
/// ("0532 123 45 67", "0216 123 45 67", "0850 123 45 67", "444 1 234").
/// SMS ile doğrulama yapılmaz; amaç rastgele ve uydurma numaraları
/// engellemektir.
/// </summary>
public static class PhoneNumber
{
    public static string Normalize(string? value, string fieldName = "Telefon")
    {
        return NormalizeOptional(value, fieldName)
            ?? throw new RequestValidationException($"{fieldName} numarası zorunludur.");
    }

    public static string? NormalizeOptional(string? value, string fieldName = "Telefon")
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var invalid = new RequestValidationException(
            $"{fieldName}: geçerli bir Türkiye telefon numarası girin (örn. 0532 xxx xx xx).");

        var trimmed = value.Trim();

        if (trimmed.Any(c => !char.IsDigit(c) && " +-().".IndexOf(c) < 0))
        {
            throw invalid;
        }

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        // 444 ile başlayan kurumsal numaralar 7 hanelidir.
        if (digits.Length == 7 && digits.StartsWith("444", StringComparison.Ordinal))
        {
            if (digits[3..].Distinct().Count() == 1)
            {
                throw invalid;
            }

            return $"444 {digits[3]} {digits[4..]}";
        }

        // +90 / 0090 / 90 ön ekleri ve baştaki 0 atılır; geriye 10 hane kalmalı.
        if (digits.StartsWith("0090", StringComparison.Ordinal))
        {
            digits = digits[4..];
        }
        else if (digits.Length == 12 && digits.StartsWith("90", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        if (digits.Length == 11 && digits[0] == '0')
        {
            digits = digits[1..];
        }

        if (digits.Length != 10 || !IsValidAreaCode(digits[..3]))
        {
            throw invalid;
        }

        if (IsFakeSubscriberNumber(digits[3..]))
        {
            throw invalid;
        }

        return $"0{digits[..3]} {digits[3..6]} {digits[6..8]} {digits[8..]}";
    }

    // Cep: 50x, 53x, 54x, 55x, 561. Kurumsal: 850. Sabit hat alan kodları
    // 2-4 ile başlar ve ikinci hanesi 0 değildir (212, 216, 232, 312, 412...).
    private static bool IsValidAreaCode(string code)
    {
        return code[0] switch
        {
            '2' or '3' or '4' => code[1] != '0',
            '5' => code[1] is '0' or '3' or '4' or '5' || code == "561",
            '8' => code == "850",
            _ => false
        };
    }

    // Abone numarası (son 7 hane) tamamen aynı rakamlardan oluşuyorsa ya da
    // 1234567 / 7654321 gibi ardışıksa uydurma sayılır.
    private static bool IsFakeSubscriberNumber(string subscriber)
    {
        if (subscriber.Distinct().Count() == 1)
        {
            return true;
        }

        var ascending = true;
        var descending = true;

        for (var i = 1; i < subscriber.Length; i++)
        {
            var diff = subscriber[i] - subscriber[i - 1];
            ascending &= diff == 1;
            descending &= diff == -1;
        }

        return ascending || descending;
    }
}
