namespace UTech.Desktop.Shell;

public sealed record NavigationGroup(string Label, IReadOnlyList<NavigationItem> Items);
