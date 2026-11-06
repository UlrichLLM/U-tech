using System.Text;

namespace UTech.Application.Features.Invoices;

public static class InvoiceTextSanitizer
{
    public static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var result = new StringBuilder(value.Length);
        var previousWasSpace = true;
        foreach (var character in value)
        {
            if (char.IsControl(character) || char.IsWhiteSpace(character))
            {
                if (!previousWasSpace)
                {
                    result.Append(' ');
                    previousWasSpace = true;
                }

                continue;
            }

            result.Append(character);
            previousWasSpace = false;
        }

        return result.ToString().Trim();
    }
}
