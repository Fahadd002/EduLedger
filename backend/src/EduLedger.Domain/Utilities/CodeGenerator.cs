namespace EduLedger.Domain.Utilities;

public static class CodeGenerator
{
    public static string GenerateNumberCode(int size, string? nums)
    {
        int current = 0;
        if (!string.IsNullOrWhiteSpace(nums))
            int.TryParse(nums, out current);

        current++;

        string newNumber = current.ToString();
        if (newNumber.Length > size)
            throw new InvalidOperationException("Generated number exceeds max size limit.");

        return newNumber.PadLeft(size, '0');
    }

    public static string GenerateCode(string prefix, int size, string? lastCode = null)
    {
        int current = 0;
        if (!string.IsNullOrWhiteSpace(lastCode))
        {
            var digits = new string(lastCode.Where(char.IsDigit).ToArray());
            if (!string.IsNullOrWhiteSpace(digits))
                int.TryParse(digits, out current);
        }

        current++;

        string number = current.ToString();
        if (number.Length > size)
            throw new InvalidOperationException("Generated number exceeds max size limit.");

        return $"{prefix}{number.PadLeft(size, '0')}";
    }
}