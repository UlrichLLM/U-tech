namespace UTech.Application.Features.Identity;

public sealed record SetupOwnerCommand(
    string ShopName,
    string Username,
    string DisplayName,
    string Password,
    string PasswordConfirmation,
    string? Address = null,
    string? Phone = null,
    string? Nif = null,
    string? Stat = null);
