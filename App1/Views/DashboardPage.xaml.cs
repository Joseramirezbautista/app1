using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace App1
{
    public sealed partial class DashboardPage : Page
    {
        public DashboardPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _ = RefreshStatsAsync();
            UniversalLimpiarBusqueda();
            SesionLogica.Instance.TurnoEstadoCambiado += Instance_TurnoEstadoCambiado;
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            SesionLogica.Instance.TurnoEstadoCambiado -= Instance_TurnoEstadoCambiado;
        }

        private async void Instance_TurnoEstadoCambiado(object? sender, EventArgs e)
        {
            await RefreshStatsAsync();
        }

        private async System.Threading.Tasks.Task RefreshStatsAsync()
        {
            var ordenes = DataStore.Instance.Ordenes;
            var corteActivo = SesionLogica.Instance.CorteActual;

            int ordenesHoy = 0;
            decimal ingresosHoy = 0;

            if (corteActivo != null)
            {
                var inicioTurno = corteActivo.FechaApertura;

                ordenesHoy = ordenes.Count(o => o.FechaEntrada >= inicioTurno && o.Estado != EstadoOrden.Cancelado);

                // Usamos la función centralizada para asegurar consistencia
                ingresosHoy = await DataStore.Instance.ObtenerIngresosEnRangoAsync(inicioTurno, DateTime.Now);
            }

            int enProceso = ordenes.Count(o => o.Estado == EstadoOrden.EnProceso
                                               || o.Estado == EstadoOrden.Recibido);
            int listas = ordenes.Count(o => o.Estado == EstadoOrden.Listo);

            OrdenHoyText.Text = ordenesHoy.ToString();
            IngresosHoyText.Text = $"${ingresosHoy:N0}";
            EnProcesoText.Text = enProceso.ToString();
            ListasText.Text = listas.ToString();

            // Status indicator para el usuario
            if (corteActivo == null)
            {
                DashboardSubtitle.Text = "⚠️ No hay un turno abierto";
                DashboardSubtitle.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 230, 40, 40));
            }
            else
            {
                DashboardSubtitle.Text = $"Turno iniciado: {corteActivo.FechaApertura:HH:mm}";
                DashboardSubtitle.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 136, 136, 153));
            }

            RecentOrdersList.ItemsSource = ordenes.Take(8).ToList();
        }

        private void UniversalLimpiar_Click(object sender, RoutedEventArgs e) => UniversalLimpiarBusqueda();

        private void UniversalLimpiarBusqueda()
        {
            UniversalBusquedaBox.Text = "";
            ActualizarBusqueda();
        }

        private void UniversalBusquedaBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ActualizarBusqueda();
        }

        private void ActualizarBusqueda()
        {
            string q = UniversalBusquedaBox.Text.Trim().ToLowerInvariant();
            
            if (string.IsNullOrEmpty(q))
            {
                UniversalLimpiarBtn.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
                SearchResultsPanel.Visibility  = Microsoft.UI.Xaml.Visibility.Collapsed;
                RecentOrdersPanel.Visibility   = Microsoft.UI.Xaml.Visibility.Visible;
                SearchResultsList.ItemsSource  = null;
                return;
            }

            UniversalLimpiarBtn.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
            SearchResultsPanel.Visibility  = Microsoft.UI.Xaml.Visibility.Visible;
            RecentOrdersPanel.Visibility   = Microsoft.UI.Xaml.Visibility.Collapsed;

            var resultados = new List<object>();

            // 1. Buscar en Productos
            var matchProductos = DataStore.Instance.Productos
                .Where(p => p.Nombre.ToLowerInvariant().Contains(q) || (p.CodigoBarra != null && p.CodigoBarra.Contains(q)))
                .Take(5)
                .ToList();
            resultados.AddRange(matchProductos);

            // 2. Buscar en Ordenes
            var matchOrdenes = DataStore.Instance.Ordenes
                .Where(o => o.Id.ToString().Contains(q) || o.NombreCliente.ToLowerInvariant().Contains(q))
                .Take(5)
                .ToList();
            resultados.AddRange(matchOrdenes);

            // 3. Buscar en Clientes (usando grouping al vuelo como en ClientesPage)
            var matchClientes = DataStore.Instance.Ordenes
                .Where(o => o.NombreCliente.ToLowerInvariant().Contains(q) || (o.Telefono != null && o.Telefono.Contains(q)))
                .GroupBy(o => o.NombreCliente.Trim().ToLowerInvariant())
                .Select(g =>
                {
                    var lista   = g.ToList();
                    var primera = lista.OrderBy(o => o.FechaEntrada).First();
                    return new ClienteVM
                    {
                        Nombre         = primera.NombreCliente,
                        Telefono       = primera.Telefono ?? "",
                        TotalOrdenes   = lista.Count(o => o.Estado != EstadoOrden.Cancelado),
                        OrdenesActivas = lista.Count(o => o.Estado != EstadoOrden.Entregado && o.Estado != EstadoOrden.Cancelado),
                        TotalGastado   = lista.Where(o => o.Estado != EstadoOrden.Cancelado).Sum(o => o.Total),
                        UltimaVisita   = lista.Where(o => o.Estado != EstadoOrden.Cancelado).Any() 
                                            ? lista.Where(o => o.Estado != EstadoOrden.Cancelado).Max(o => o.FechaEntrada)
                                            : lista.Max(o => o.FechaEntrada),
                    };
                })
                .Take(5)
                .ToList();
            
            // Avoid duplicates if client matched via order (simplified UX: if we show the client aggregate, maybe that's enough, but hybrid is fine)
            resultados.AddRange(matchClientes);

            SearchResultsList.ItemsSource = resultados;
        }
    }

    // ── Universal Selector para dibujar diferentes tipos de objeto ────────────
    public class UniversalSearchSelector : DataTemplateSelector
    {
        public DataTemplate? ProductoTemplate { get; set; }
        public DataTemplate? OrdenTemplate    { get; set; }
        public DataTemplate? ClienteTemplate  { get; set; }

        protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container)
        {
            if (item is Producto)  return ProductoTemplate;
            if (item is Orden)     return OrdenTemplate;
            if (item is ClienteVM) return ClienteTemplate;

            return base.SelectTemplateCore(item, container);
        }
    }
}
