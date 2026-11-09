using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using UTech.Desktop.Features.Identity;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Features.Catalog;

public partial class ProductsView : UserControl
{
    public ProductsView()
    {
        InitializeComponent();
    }

    private MainWindowViewModel ViewModel =>
        DataContext as MainWindowViewModel
        ?? throw new InvalidOperationException("The products view requires its main window view model.");

    private void OnChooseProductImage(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Strings.ProductImageDialogTitle,
            Filter = Strings.ProductImageFileFilter,
            CheckFileExists = true,
            Multiselect = false
        };
        var owner = Window.GetWindow(this)
            ?? throw new InvalidOperationException("The products view must be attached to a window.");
        if (dialog.ShowDialog(owner) == true)
        {
            ViewModel.CatalogProduct.SelectImage(dialog.FileName);
        }
    }

    private void OnClearProductImage(object sender, RoutedEventArgs e) =>
        ViewModel.CatalogProduct.ClearImage();

    private void OnReturnToCatalogClick(object sender, RoutedEventArgs e) =>
        ViewModel.CatalogProduct.ReturnToProductListCommand.Execute(null);
}
