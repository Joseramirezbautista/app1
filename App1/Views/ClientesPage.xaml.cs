using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.UI;
using ClosedXML.Excel;
using Windows.Storage.Pickers;
using System.IO;
using System.Threading.Tasks;

namespace App1
{
    public sealed partial class ClientesPage : Page
    {
        private List<ClienteVM> _todos = new();

        public ClientesPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            BusquedaBox.Text = "";
            ConstruirClientes();
        }

        // ── Construir lista de clientes agrupando ordenes ────────────────────
        private void ConstruirClientes()
        {
            _todos = DataStore.Instance.Ordenes
                .GroupBy(o => o.NombreCliente.Trim().ToLowerInvariant())
                .Select(g =>
                {
                    var lista   = g.ToList();
                    var primera = lista.OrderBy(o => o.FechaEntrada).First();
                    return new ClienteVM
                    {
                        Nombre         = primera.NombreCliente,
                        Telefono       = primera.Telefono ?? "",
                        Direccion      = lista.OrderByDescending(o => o.FechaEntrada).FirstOrDefault(o => !string.IsNullOrEmpty(o.Direccion))?.Direccion ?? "",
                        TotalOrdenes   = lista.Count(o => o.Estado != EstadoOrden.Cancelado),
                        OrdenesActivas = lista.Count(o => o.Estado != EstadoOrden.Entregado && o.Estado != EstadoOrden.Cancelado),
                        TotalGastado   = lista.Where(o => o.Estado != EstadoOrden.Cancelado).Sum(o => o.Total),
                        UltimaVisita   = lista.Where(o => o.Estado != EstadoOrden.Cancelado).Any() 
                                            ? lista.Where(o => o.Estado != EstadoOrden.Cancelado).Max(o => o.FechaEntrada)
                                            : lista.Max(o => o.FechaEntrada),
                    };
                })
                .OrderByDescending(c => c.UltimaVisita)
                .ToList();

            // Stats
            TotalClientesText.Text  = _todos.Count.ToString();
            ClientesActivosText.Text = _todos.Count(c => c.OrdenesActivas > 0).ToString();
            IngresoTotalText.Text   = $"${_todos.Sum(c => c.TotalGastado):N0}";

            AplicarFiltro();
        }

        // ── Filtrado por nombre o teléfono ───────────────────────────────────
        private void BusquedaBox_TextChanged(object sender, TextChangedEventArgs e)
            => AplicarFiltro();

        private void AplicarFiltro()
        {
            string q = BusquedaBox.Text.Trim().ToLowerInvariant();

            var resultado = string.IsNullOrEmpty(q)
                ? _todos
                : _todos.Where(c =>
                    c.Nombre.ToLowerInvariant().Contains(q) ||
                    c.Telefono.Contains(q)).ToList();

            ClientesList.ItemsSource    = resultado;
            EmptyState.Visibility       = resultado.Count == 0
                ? Microsoft.UI.Xaml.Visibility.Visible
                : Microsoft.UI.Xaml.Visibility.Collapsed;
        }

        // ── Exportar a Excel ───────────────────────────────────────────────
        private async void ExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var items = ClientesList.ItemsSource as List<ClienteVM>;
                if (items == null || items.Count == 0) return;

                var savePicker = new FileSavePicker();
                savePicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                savePicker.FileTypeChoices.Add("Excel Workbook", new List<string>() { ".xlsx" });
                savePicker.SuggestedFileName = $"Clientes_{DateTime.Now:yyyyMMdd_HHmm}";

                var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
                WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hWnd);

                var file = await savePicker.PickSaveFileAsync();
                if (file == null) return;

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Clientes");

                    // Encabezados
                    worksheet.Cell(1, 1).Value = "NOMBRE";
                    worksheet.Cell(1, 2).Value = "TELÉFONO";
                    worksheet.Cell(1, 3).Value = "DIRECCIÓN";
                    worksheet.Cell(1, 4).Value = "TOTAL GASTADO";
                    worksheet.Cell(1, 5).Value = "ÓRDENES TOTALES";
                    worksheet.Cell(1, 6).Value = "ÓRDENES ACTIVAS";
                    worksheet.Cell(1, 7).Value = "ÚLTIMA VISITA";

                    // Formato encabezados
                    var headerRange = worksheet.Range(1, 1, 1, 7);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                    headerRange.Style.Font.FontColor = XLColor.White;

                    // Datos
                    for (int i = 0; i < items.Count; i++)
                    {
                        var c = items[i];
                        int row = i + 2;
                        worksheet.Cell(row, 1).Value = c.Nombre;
                        worksheet.Cell(row, 2).Value = c.Telefono;
                        worksheet.Cell(row, 3).Value = c.Direccion;
                        worksheet.Cell(row, 4).Value = (double)c.TotalGastado;
                        worksheet.Cell(row, 5).Value = c.TotalOrdenes;
                        worksheet.Cell(row, 6).Value = c.OrdenesActivas;
                        worksheet.Cell(row, 7).Value = c.UltimaVisita.ToString("dd/MM/yyyy HH:mm");
                    }

                    worksheet.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var bytes = stream.ToArray();
                        await File.WriteAllBytesAsync(file.Path, bytes);
                    }
                }

                var dialog = new ContentDialog
                {
                    Title = "Exportación Exitosa",
                    Content = $"Se ha guardado el archivo en: {file.Path}",
                    CloseButtonText = "OK",
                    XamlRoot = this.XamlRoot
                };
                await dialog.ShowAsync();
            }
            catch (Exception ex)
            {
                var dialog = new ContentDialog
                {
                    Title = "Error al exportar",
                    Content = ex.Message,
                    CloseButtonText = "CERRAR",
                    XamlRoot = this.XamlRoot
                };
                await dialog.ShowAsync();
            }
        }
        private void ClientesList_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (e.ClickedItem is not ClienteVM cliente) return;

            // 1. Mostrar panel (Ancho aumentado a 500)
            DetailColumn.Width = new GridLength(500);
            DetailPanel.Visibility = Microsoft.UI.Xaml.Visibility.Visible;

            // 2. Info básica
            DetailNombre.Text = cliente.Nombre;
            DetailTelefono.Text = cliente.TelefonoDisplay;
            DetailInicial.Text = cliente.Inicial;
            DetailAvatarBorder.Background = new SolidColorBrush(cliente.AvatarColor);
            DetailDireccion.Text = string.IsNullOrEmpty(cliente.Direccion) ? "Sin dirección registrada" : cliente.Direccion;
            DetailTotalGastado.Text = cliente.TotalDisplay;
            DetailTotalVisitas.Text = cliente.TotalOrdenes.ToString();

            // 3. Cargar historial (Exact name match o telefono)
            var historial = DataStore.Instance.Ordenes
                .Where(o => o.NombreCliente.Trim().ToLowerInvariant() == cliente.Nombre.Trim().ToLowerInvariant())
                .OrderByDescending(o => o.FechaEntrada)
                .ToList();

            HistoryList.ItemsSource = historial;
        }

        private async void EditarCliente_Click(object sender, RoutedEventArgs e)
        {
            if (ClientesList.SelectedItem is not ClienteVM cliente) return;

            var stack = new StackPanel { Spacing = 12, Width = 350 };
            var nameTb = new TextBox { Text = cliente.Nombre, PlaceholderText = "Nombre completo", Header = "NOMBRE" };
            var telTb = new TextBox { Text = cliente.Telefono, PlaceholderText = "Teléfono", Header = "TELÉFONO" };
            var dirTb = new TextBox { Text = cliente.Direccion, PlaceholderText = "Dirección", Header = "DIRECCIÓN", AcceptsReturn = true, Height = 80 };

            stack.Children.Add(nameTb);
            stack.Children.Add(telTb);
            stack.Children.Add(dirTb);

            var dialog = new ContentDialog
            {
                Title = "Editar Información de Cliente",
                Content = stack,
                PrimaryButtonText = "GUARDAR CAMBIOS",
                CloseButtonText = "CANCELAR",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                if (!string.IsNullOrWhiteSpace(nameTb.Text))
                {
                    // Guardar cambios masivos en DataStore
                    await DataStore.Instance.ActualizarInformacionClienteAsync(
                        cliente.Nombre, 
                        nameTb.Text.Trim(), 
                        telTb.Text.Trim(), 
                        dirTb.Text.Trim()
                    );

                    // Refrescar lista y panel
                    ConstruirClientes();
                    
                    // Re-seleccionar para actualizar panel lateral
                    var actualizado = _todos.FirstOrDefault(c => c.Nombre.ToLowerInvariant() == nameTb.Text.Trim().ToLowerInvariant());
                    if (actualizado != null)
                    {
                        ClientesList.SelectedItem = actualizado;
                        DetailNombre.Text = actualizado.Nombre;
                        DetailTelefono.Text = actualizado.TelefonoDisplay;
                        DetailDireccion.Text = string.IsNullOrEmpty(actualizado.Direccion) ? "Sin dirección registrada" : actualizado.Direccion;
                    }
                }
            }
        }

        private void CerrarDetalle_Click(object sender, RoutedEventArgs e)
        {
            DetailColumn.Width = new GridLength(0);
            DetailPanel.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            ClientesList.SelectedItem = null;
        }
    }

    // ── ViewModel de cliente ─────────────────────────────────────────────────
    public class ClienteVM
    {
        public string   Nombre         { get; set; } = "";
        public string   Telefono       { get; set; } = "";
        public string   Direccion      { get; set; } = "";
        public int      TotalOrdenes   { get; set; }
        public int      OrdenesActivas { get; set; }
        public decimal  TotalGastado   { get; set; }
        public System.DateTime UltimaVisita { get; set; }

        public string TotalDisplay        => $"${TotalGastado:N0}";
        public string UltimaVisitaDisplay => UltimaVisita.ToString("dd/MM HH:mm");
        public string TelefonoDisplay     => string.IsNullOrEmpty(Telefono) ? "—" : Telefono;
        public string OrdenesDisplay      => TotalOrdenes.ToString();
        public string Inicial             => Nombre.Length > 0
            ? Nombre[0].ToString().ToUpper() : "?";

        // Color del avatar según la inicial
        public Color AvatarColor => Nombre.Length > 0 ? char.ToUpper(Nombre[0]) switch
        {
            >= 'A' and <= 'E' => Color.FromArgb(255, 0, 173, 239),   // azul
            >= 'F' and <= 'J' => Color.FromArgb(255, 202,  80,  16),  // naranja
            >= 'K' and <= 'O' => Color.FromArgb(255,  73, 130,   5),  // verde
            >= 'P' and <= 'T' => Color.FromArgb(255, 135, 100, 184),  // violeta
            _                 => Color.FromArgb(255,  16, 137, 150),  // teal
        } : Color.FromArgb(255, 80, 80, 80);

        // Badge de órdenes: naranja si hay activas, gris si todas entregadas
        public Brush OrdenActivaBrush => OrdenesActivas > 0
            ? new SolidColorBrush(Color.FromArgb(255, 202, 80, 16))
            : new SolidColorBrush(Color.FromArgb(255, 60, 80, 100));
    }
}

