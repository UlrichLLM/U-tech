using UTech.Application.Features.Catalog;
using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface IProductImageStorage
{
    public Result<ProductImageFiles> Store(string sourcePath);

    public void Delete(ProductImageFiles image);

    public string GetAbsolutePath(string relativePath);
}
