using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI;
using Microsoft.UI.Text;
using Windows.UI;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace App1
{
    public static class TurnoHelper
    {
        public static async Task<bool> AbrirTurnoAsync(XamlRoot xamlRoot)
        {
            var stack = new StackPanel { Spacing = 15, Width = 300 };
            
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0,0,0,10) };
            header.Children.Add(new FontIcon { Glyph = "\uE710", Foreground = new SolidColorBrush(Colors.DodgerBlue) });
            header.Children.Add(new TextBlock { Text = "Fondo Inicial de Caja", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            stack.Children.Add(header);

            var input = new TextBox
            {
                PlaceholderText = "0.00",
                Text = "0.00",
                FontSize = 18,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                SelectionStart = 0,
                SelectionLength = 4
            };
            stack.Children.Add(input);

            var dialog = new ContentDialog
            {
                Title = "Apertura de Turno",
                Content = stack,
                PrimaryButtonText = "Abrir Turno",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot
            };

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                if (decimal.TryParse(input.Text.Replace("$","").Trim(), out decimal monto))
                {
                    int usuarioId = SesionLogica.Instance.UsuarioActual?.Id ?? 0;
                    await DataStore.Instance.AbrirCorteAsync(usuarioId, monto);
                    
                    var active = await DataStore.Instance.ObtenerCorteActivoAsync();
                    SesionLogica.Instance.CorteActual = active;
                    
                    // Notificar a toda la app
                    SesionLogica.Instance.NotificarCambioTurno();
                    return true;
                }
            }
            return false;
        }

        public static async Task<bool> CerrarTurnoAsync(XamlRoot xamlRoot)
        {
            var corte = SesionLogica.Instance.CorteActual;
            if (corte == null) return false;

            // Asegurarnos de tener los ingresos actuales calculados
            decimal ventasActuales = await DataStore.Instance.ObtenerIngresosEnRangoAsync(corte.FechaApertura, DateTime.Now);
            decimal esperado = corte.MontoInicial + ventasActuales;

            var stack = new StackPanel { Spacing = 15, Width = 320 };
            
            var infoBox = new Border { 
                Background = new SolidColorBrush(Color.FromArgb(20, 0, 173, 239)), 
                Padding = new Thickness(15), 
                CornerRadius = new CornerRadius(8) 
            };
            var stInfo = new StackPanel { Spacing = 5 };
            stInfo.Children.Add(new TextBlock { Text = "VENTAS CALCULADAS", FontSize = 10, Foreground = new SolidColorBrush(Colors.Gray) });
            stInfo.Children.Add(new TextBlock { Text = esperado.ToString("C"), FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Colors.DodgerBlue) });
            infoBox.Child = stInfo;
            stack.Children.Add(infoBox);

            var input = new TextBox
            {
                Header = "¿Cuánto efectivo hay físicamente en caja?",
                PlaceholderText = "0.00",
                FontSize = 18,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Margin = new Thickness(0,10,0,0)
            };
            stack.Children.Add(input);

            var dialog = new ContentDialog
            {
                Title = "Cierre de Turno",
                Content = stack,
                PrimaryButtonText = "Cerrar Caja",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot
            };

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                if (decimal.TryParse(input.Text.Replace("$","").Trim(), out decimal montoReal))
                {
                    await DataStore.Instance.CerrarCorteAsync(corte.Id, montoReal);
                    SesionLogica.Instance.CorteActual = null;
                    
                    // Notificar a toda la app
                    SesionLogica.Instance.NotificarCambioTurno();
                    return true;
                }
            }
            return false;
        }
    }
}
