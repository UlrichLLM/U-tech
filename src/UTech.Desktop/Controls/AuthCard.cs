using System.Windows;
using System.Windows.Controls;

namespace UTech.Desktop.Controls;

public sealed class AuthCard : ContentControl
{
    public static readonly DependencyProperty ShopNameProperty =
        DependencyProperty.Register(
            nameof(ShopName),
            typeof(string),
            typeof(AuthCard),
            new PropertyMetadata(string.Empty));

    public string ShopName
    {
        get => (string)GetValue(ShopNameProperty);
        set => SetValue(ShopNameProperty, value);
    }
}
