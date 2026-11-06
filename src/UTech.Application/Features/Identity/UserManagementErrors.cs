using UTech.Domain.Common;

namespace UTech.Application.Features.Identity;

internal static class UserManagementErrors
{
    public static Error For(UserChangeOutcome outcome) => outcome switch
    {
        UserChangeOutcome.NotFound =>
            new Error("Identity.UserNotFound", "Le compte demandé n'existe pas."),
        UserChangeOutcome.LastActiveOwner =>
            new Error("Identity.LastActiveOwner", "Au moins un Propriétaire actif doit être conservé."),
        UserChangeOutcome.UsernameAlreadyExists =>
            new Error("Identity.UsernameAlreadyExists", "Ce nom d'utilisateur est déjà utilisé."),
        UserChangeOutcome.PasswordChangeNotRequired =>
            new Error("Identity.PasswordChangeNotRequired", "Aucun changement de mot de passe n'est requis."),
        UserChangeOutcome.Inactive =>
            new Error("Identity.UserInactive", "Ce compte est désactivé."),
        _ => new Error("Identity.UserChangeFailed", "La modification du compte a échoué.")
    };
}
