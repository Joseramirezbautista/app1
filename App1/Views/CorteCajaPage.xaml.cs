using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI;
using Microsoft.UI.Text;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;

namespace App1
{
    public sealed partial class CorteCajaPage : Page
    {
        public ObservableCollection<CorteCaja> HistorialCortes { get; set; } = new ObservableCollection<CorteCaja>();

        public CorteCajaPage()
        {
            this.InitializeComponent();
            this.Loaded += CorteCajaPage_Loaded;
            this.Unloaded += CorteCajaPage_Unloaded;
            SesionLogica.Instance.TurnoEstadoCambiado += Instance_TurnoEstadoCambiado;
        }

        private void CorteCajaPage_Unloaded(object sender, RoutedEventArgs e)
        {
            SesionLogica.Instance.TurnoEstadoCambiado -= Instance_TurnoEstadoCambiado;
        }

        private async void Instance_TurnoEstadoCambiado(object? sender, EventArgs e)
        {
            await RefreshDataAsync();
        }

        private async void CorteCajaPage_Loaded(object sender, RoutedEventArgs e)
        {
            await RefreshDataAsync();
        }

        private async Task RefreshDataAsync()
        {
            // Cargar Historial
            var historial = await DataStore.Instance.ObtenerHistorialCortesAsync();
            HistorialCortes.Clear();
            foreach (var c in historial) HistorialCortes.Add(c);
            HistorialCortesList.ItemsSource = HistorialCortes;

            // Actualizar Estado Actual
            await ActualizarUIAsync();
        }

        private async Task ActualizarUIAsync()
        {
            var corte = SesionLogica.Instance.CorteActual;

            if (corte == null)
            {
                StatusText.Text = "SIN TURNO";
                StatusBadge.Background = new SolidColorBrush(Colors.Gray);
                StatusText.Foreground  = new SolidColorBrush(Colors.White);

                MontoInicialText.Text  = "$0.00";
                VentasTurnoText.Text   = "$0.00";
                TotalEsperadoText.Text = "$0.00";

                UsuarioCajaText.Text   = "No hay un turno activo.";
                FechaAperturaText.Text = "";

                ActionBtn.Visibility     = Microsoft.UI.Xaml.Visibility.Visible;
                ActionLabel.Text         = "Abrir Turno";
                ActionIcon.Glyph         = "\uE710"; // Symbol Add
                CierreSection.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            }
            else
            {
                StatusText.Text = "TURNO ABIERTO";
                StatusBadge.Background = new SolidColorBrush(Colors.Green);
                StatusText.Foreground  = new SolidColorBrush(Colors.White);

                // Cálculo dinámico para turno abierto
                decimal ventasActuales = await DataStore.Instance.ObtenerIngresosEnRangoAsync(corte.FechaApertura, DateTime.Now);

                MontoInicialText.Text  = corte.MontoInicial.ToString("C");
                VentasTurnoText.Text   = ventasActuales.ToString("C");
                TotalEsperadoText.Text = (corte.MontoInicial + ventasActuales).ToString("C");

                string nombreUsuario = SesionLogica.Instance.UsuarioActual?.Nombre ?? "—";
                UsuarioCajaText.Text   = $"Atendido por: {nombreUsuario}";
                FechaAperturaText.Text = $"Apertura: {corte.FechaApertura:dd/MM/yyyy HH:mm}";

                ActionBtn.Visibility     = Microsoft.UI.Xaml.Visibility.Visible;
                ActionLabel.Text         = "Cerrar Turno";
                ActionIcon.Glyph         = "\uE73E"; // Symbol CheckMark
                CierreSection.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            }
        }

        private async void ActionBtn_Click(object sender, RoutedEventArgs e)
        {
            if (SesionLogica.Instance.HayCorteAbierto)
                await TurnoHelper.CerrarTurnoAsync(this.XamlRoot);
            else
                await TurnoHelper.AbrirTurnoAsync(this.XamlRoot);
        }
    }
}
