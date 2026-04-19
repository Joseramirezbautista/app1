using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace App1
{
    public sealed partial class ShellPage : Page
    {
        private object _lastItem;

        public ShellPage()
        {
            this.InitializeComponent();

            // Aplicar restricciones por Rol
            if (!SesionLogica.Instance.EsAdmin)
            {
                DatabaseItem.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
                SettingsItem.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            }

            ContentFrame.Navigate(typeof(DashboardPage));
            _lastItem = NavView.MenuItems[0];
            NavView.SelectedItem = _lastItem;
        }

        private async void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.IsSettingsSelected) return;

            if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            {
                if (tag == "VentaRapidaDialog")
                {
                    sender.SelectedItem = _lastItem;
                    await VentaRapidaHelper.ShowDialogAsync(this.XamlRoot);
                    return;
                }

                _lastItem = item;

                switch (tag)
                {
                    case "DashboardPage":  ContentFrame.Navigate(typeof(DashboardPage));  break;
                    case "NuevaOrdenPage": ContentFrame.Navigate(typeof(NuevaOrdenPage)); break;
                    case "OrdenesPage":    ContentFrame.Navigate(typeof(OrdenesPage));    break;
                    case "ClientesPage":   ContentFrame.Navigate(typeof(ClientesPage));   break;
                    case "ProductosPage":  ContentFrame.Navigate(typeof(ProductosPage));  break;
                    case "DatabasePage":   if (SesionLogica.Instance.EsAdmin) ContentFrame.Navigate(typeof(Views.DatabasePage)); break;
                    case "CorteCajaPage":  ContentFrame.Navigate(typeof(CorteCajaPage)); break;
                    case "SettingsPage":   if (SesionLogica.Instance.EsAdmin) ContentFrame.Navigate(typeof(SettingsPage));   break;
                    case "Logout":         SesionLogica.Instance.Logout(); Frame.Navigate(typeof(LoginPage)); break;
                }
            }
        }
        public Frame GetNavigationFrame() => ContentFrame;
    }
}

