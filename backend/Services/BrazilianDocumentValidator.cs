namespace LojaVirtual.Services;

public static class BrazilianDocumentValidator
{
    public static string Normalize(string value) => new(value.Where(char.IsDigit).ToArray());

    public static bool IsValid(string? value)
    {
        var digits = Normalize(value ?? string.Empty);
        return digits.Length switch
        {
            11 => IsCpfValid(digits),
            14 => IsCnpjValid(digits),
            _ => false
        };
    }

    private static bool IsCpfValid(string digits)
    {
        if (digits.Distinct().Count() == 1) return false;
        var first = CheckDigit(digits[..9], 10);
        var second = CheckDigit(digits[..9] + first, 11);
        return digits[9] - '0' == first && digits[10] - '0' == second;
    }

    private static bool IsCnpjValid(string digits)
    {
        if (digits.Distinct().Count() == 1) return false;
        var first = CheckDigit(digits[..12], 5);
        var second = CheckDigit(digits[..12] + first, 6);
        return digits[12] - '0' == first && digits[13] - '0' == second;
    }

    private static int CheckDigit(string digits, int startWeight)
    {
        var sum = 0;
        var weight = startWeight;
        for (var index = 0; index < digits.Length; index++)
        {
            sum += (digits[index] - '0') * weight--;
            if (weight < 2) weight = 9;
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
