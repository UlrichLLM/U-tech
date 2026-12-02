using CommunityToolkit.Mvvm.ComponentModel;
using UTech.Domain.Identity;

namespace UTech.Desktop.Shell;

public sealed partial class NavigationItem : ObservableObject
{
    public NavigationItem(
        NavigationPage page,
        string label,
        string iconGlyph,
        string groupLabel,
        Permission requiredPermission,
        Role? requiredRole = null)
    {
        Page = page;
        Label = label;
        IconGlyph = iconGlyph;
        GroupLabel = groupLabel;
        RequiredPermission = requiredPermission;
        RequiredRole = requiredRole;
    }

    public NavigationPage Page { get; }

    public string Label { get; }

    public string IconGlyph { get; }

    public string GroupLabel { get; }

    public Permission RequiredPermission { get; }

    public Role? RequiredRole { get; }

    [ObservableProperty]
    private bool _isActive;
}
