using CommunityToolkit.Mvvm.ComponentModel;
using UTech.Application.Features.Catalog;

namespace UTech.Desktop.Features.Catalog;

public sealed partial class CatalogSizeChoice(CatalogSizeOption size) : ObservableObject
{
    public long Id { get; } = size.Id;

    public string Code { get; } = size.Code;

    public string Label { get; } = size.Label;

    public int SortOrder { get; } = size.SortOrder;

    [ObservableProperty]
    private bool _isSelected;
}
