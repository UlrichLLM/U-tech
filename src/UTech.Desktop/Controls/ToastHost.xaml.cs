using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UTech.Desktop.Controls;

public partial class ToastHost : UserControl
{
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message),
        typeof(string),
        typeof(ToastHost),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind),
        typeof(StatusMessageKind),
        typeof(ToastHost),
        new PropertyMetadata(StatusMessageKind.Info, OnKindChanged));

    public static readonly DependencyProperty ActionTextProperty = DependencyProperty.Register(
        nameof(ActionText),
        typeof(string),
        typeof(ToastHost),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(
        nameof(ActionCommand),
        typeof(ICommand),
        typeof(ToastHost),
        new PropertyMetadata(null));

    public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(
        nameof(ActionCommandParameter),
        typeof(object),
        typeof(ToastHost),
        new PropertyMetadata(null));

    public static readonly DependencyProperty ActionVisibilityProperty = DependencyProperty.Register(
        nameof(ActionVisibility),
        typeof(Visibility),
        typeof(ToastHost),
        new PropertyMetadata(Visibility.Collapsed));

    public static readonly DependencyProperty ActionEnabledProperty = DependencyProperty.Register(
        nameof(ActionEnabled),
        typeof(bool),
        typeof(ToastHost),
        new PropertyMetadata(true));

    private static readonly DependencyPropertyKey IsSuccessPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsSuccess),
        typeof(bool),
        typeof(ToastHost),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IsSuccessProperty = IsSuccessPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsError),
        typeof(bool),
        typeof(ToastHost),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IsErrorProperty = IsErrorPropertyKey.DependencyProperty;

    public ToastHost()
    {
        InitializeComponent();
        UpdateKindState();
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

    public string ActionText
    {
        get => (string)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public ICommand? ActionCommand
    {
        get => (ICommand?)GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    public object? ActionCommandParameter
    {
        get => GetValue(ActionCommandParameterProperty);
        set => SetValue(ActionCommandParameterProperty, value);
    }

    public Visibility ActionVisibility
    {
        get => (Visibility)GetValue(ActionVisibilityProperty);
        set => SetValue(ActionVisibilityProperty, value);
    }

    public bool ActionEnabled
    {
        get => (bool)GetValue(ActionEnabledProperty);
        set => SetValue(ActionEnabledProperty, value);
    }

    public bool IsSuccess => (bool)GetValue(IsSuccessProperty);

    public bool IsError => (bool)GetValue(IsErrorProperty);

    private static void OnKindChanged(DependencyObject target, DependencyPropertyChangedEventArgs e) =>
        ((ToastHost)target).UpdateKindState();

    private void UpdateKindState()
    {
        SetValue(IsSuccessPropertyKey, Kind == StatusMessageKind.Success);
        SetValue(IsErrorPropertyKey, Kind == StatusMessageKind.Error);
    }
}
