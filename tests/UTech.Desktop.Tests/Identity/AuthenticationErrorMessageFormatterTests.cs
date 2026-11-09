using UTech.Desktop.Features.Identity;
using UTech.Domain.Common;

namespace UTech.Desktop.Tests.Identity;

public sealed class AuthenticationErrorMessageFormatterTests
{
    [Theory]
    [InlineData("Auth.InvalidCredentials", "", "Identifiant ou mot de passe incorrect.")]
    [InlineData("Auth.Inactive", "", "Connexion impossible. Contactez le Propriétaire.")]
    [InlineData("Auth.Locked", "5", "Compte verrouillé. Réessayez dans 5 min.")]
    public void Format_ReturnsLocalizedAuthenticationMessage(
        string code,
        string detail,
        string expected)
    {
        Assert.Equal(expected, AuthenticationErrorMessageFormatter.Format(new Error(code, detail)));
    }
}
