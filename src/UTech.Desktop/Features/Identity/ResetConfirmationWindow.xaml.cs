using System.Windows;

namespace UTech.Desktop.Features.Identity;

public partial class ResetConfirmationWindow : Window
{
    public ResetConfirmationWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => AdminPassword.Focus();
    }

    public string Password => AdminPassword.Password;

    public void ClearPassword() => AdminPassword.Clear();

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (AdminPassword.Password.Length == 0)
        {
            AdminPassword.Focus();
            return;
        }

        DialogResult = true;
    }
}
