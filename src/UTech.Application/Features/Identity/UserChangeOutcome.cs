namespace UTech.Application.Features.Identity;

public enum UserChangeOutcome
{
    Succeeded,
    NotFound,
    LastActiveOwner,
    UsernameAlreadyExists,
    PasswordChangeNotRequired,
    Inactive
}
