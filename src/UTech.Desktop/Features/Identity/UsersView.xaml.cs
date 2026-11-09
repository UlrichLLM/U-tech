using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace UTech.Desktop.Features.Identity;

public partial class UsersView : UserControl
{
    private MainWindowViewModel? _viewModel;

    public UsersView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private MainWindowViewModel ViewModel =>
        _viewModel ?? throw new InvalidOperationException("The users view requires a MainWindowViewModel.");

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = e.NewValue as MainWindowViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.NewUserPassword)
            && ViewModel.NewUserPassword.Length == 0)
        {
            NewAccountPassword.Clear();
        }

        if (e.PropertyName == nameof(MainWindowViewModel.TemporaryPassword)
            && ViewModel.TemporaryPassword.Length == 0)
        {
            TemporaryPassword.Clear();
        }
    }

    private void OnNewAccountPasswordChanged(object sender, RoutedEventArgs e) =>
        ViewModel.NewUserPassword = NewAccountPassword.Password;

    private void OnTemporaryPasswordChanged(object sender, RoutedEventArgs e) =>
        ViewModel.TemporaryPassword = TemporaryPassword.Password;
}
