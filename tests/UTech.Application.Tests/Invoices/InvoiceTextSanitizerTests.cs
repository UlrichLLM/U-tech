using Shouldly;
using UTech.Application.Features.Invoices;

namespace UTech.Application.Tests.Invoices;

public sealed class InvoiceTextSanitizerTests
{
    [Theory]
    [InlineData("  Alice\u001B[31m Dupont  ", "Alice [31m Dupont")]
    [InlineData("Nom\tdu\nclient", "Nom du client")]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    public void Clean_RemovesControlsAndNormalizesWhitespace(string? value, string expected)
    {
        InvoiceTextSanitizer.Clean(value).ShouldBe(expected);
    }
}
