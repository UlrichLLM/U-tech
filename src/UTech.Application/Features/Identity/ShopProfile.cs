namespace UTech.Application.Features.Identity;

public sealed record ShopProfile(
    string ShopName,
    string? Address,
    string? Phone,
    string? Nif,
    string? Stat,
    string? TicketFooter = null,
    int MaxSellerDiscountBp = 0,
    bool AllowNegativeStock = false,
    int LowStockDefault = 2);
