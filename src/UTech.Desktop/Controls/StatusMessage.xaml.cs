using System.Windows;
using System.Windows.Controls;

namespace UTech.Desktop.Controls;

public enum StatusMessageKind
{
    Info,
    Success,
    Error
}

public partial class StatusMessage : UserControl
{
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message),
        typeof(string),
        typeof(StatusMessage),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind),
        typeof(StatusMessageKind),
        typeof(StatusMessage),
        new PropertyMetadata(StatusMessageKind.Info));

    public StatusMessage()
    {
        InitializeComponent();
    }

    public string? Message
    {
        get => (string?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public StatusMessageKind Kind
    {
        get => (StatusMessageKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }
}
