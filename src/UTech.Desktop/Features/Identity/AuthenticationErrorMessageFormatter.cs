using System.Globalization;
using System.Text;
using UTech.Desktop.Resources;
using UTech.Domain.Common;

namespace UTech.Desktop.Features.Identity;

public static class AuthenticationErrorMessageFormatter
{
    private static readonly CompositeFormat LockedAccountMessageFormat =
        CompositeFormat.Parse(Strings.AuthenticationLockedAccount);

    public static string Format(Error error) =>
        error.Code switch
        {
            "Auth.InvalidCredentials" => Strings.AuthenticationInvalidCredentials,
            "Auth.Inactive" => Strings.AuthenticationInactiveAccount,
            "Auth.Locked" => string.Format(
                CultureInfo.CurrentCulture,
                LockedAccountMessageFormat,
                error.Message),
            _ => error.Message
        };
}
