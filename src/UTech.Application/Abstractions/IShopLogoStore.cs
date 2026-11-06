namespace UTech.Application.Abstractions;

public interface IShopLogoStore
{
    public Task<byte[]?> GetAsync(CancellationToken cancellationToken);

    public Task SaveAsync(byte[]? logoBytes, CancellationToken cancellationToken);
}
