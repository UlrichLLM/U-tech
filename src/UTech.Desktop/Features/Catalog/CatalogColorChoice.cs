using CommunityToolkit.Mvvm.ComponentModel;
using UTech.Application.Features.Catalog;

namespace UTech.Desktop.Features.Catalog;

public sealed partial class CatalogColorChoice(CatalogColorOption color) : ObservableObject
{
    public long Id { get; } = color.Id;

    public string Code { get; } = color.Code;

    public string Name { get; } = color.Name;

    [ObservableProperty]
    private bool _isSelected;
}
