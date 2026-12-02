using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UTech.Desktop.Controls;

public partial class EmptyState : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(EmptyState),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(EmptyState),
        new PropertyMetadata(string.Empty, OnDescriptionChanged));

    public static readonly DependencyProperty ActionTextProperty = DependencyProperty.Register(
        nameof(ActionText),
        typeof(string),
        typeof(EmptyState),
        new PropertyMetadata(string.Empty, OnActionChanged));

    public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(
        nameof(ActionCommand),
        typeof(ICommand),
        typeof(EmptyState),
        new PropertyMetadata(null, OnActionChanged));

    public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(
        nameof(ActionCommandParameter),
        typeof(object),
        typeof(EmptyState),
        new PropertyMetadata(null));

    private static readonly DependencyPropertyKey HasDescriptionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasDescription),
        typeof(bool),
        typeof(EmptyState),
        new PropertyMetadata(false));

    public static readonly DependencyProperty HasDescriptionProperty = HasDescriptionPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasActionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasAction),
        typeof(bool),
        typeof(EmptyState),
        new PropertyMetadata(false));

    public static readonly DependencyProperty HasActionProperty = HasActionPropertyKey.DependencyProperty;

    public EmptyState()
    {
        InitializeComponent();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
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

    public bool HasDescription => (bool)GetValue(HasDescriptionProperty);

    public bool HasAction => (bool)GetValue(HasActionProperty);

    private static void OnDescriptionChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        var emptyState = (EmptyState)target;
        emptyState.SetValue(
            HasDescriptionPropertyKey,
            !string.IsNullOrWhiteSpace((string?)e.NewValue));
    }

    private static void OnActionChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        var emptyState = (EmptyState)target;
        emptyState.SetValue(
            HasActionPropertyKey,
            !string.IsNullOrWhiteSpace(emptyState.ActionText) && emptyState.ActionCommand is not null);
    }
}
