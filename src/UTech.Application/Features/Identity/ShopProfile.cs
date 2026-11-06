namespace UTech.Application.Features.Identity;

public sealed record ShopProfile(
    string ShopName,
    string? Address,
    string? Phone,
    string? Nif,
    string? Stat);
