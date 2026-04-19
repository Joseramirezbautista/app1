using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using ClosedXML.Excel;
using Windows.Storage.Pickers;
using System.IO;
using System.Threading.Tasks;

namespace App1
{
    public sealed partial class OrdenesPage : Page
    {
        private string _filtroEstado = "";
        private string _filtroTipo = "";
        private DateTime? _fechaSeleccionada = null;

        public OrdenesPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            AplicarFiltro();
        }

        // ── Filtros Clásicos (Estado) ──────────────────────────────────────────
        private void Filter_Click(object sender, RoutedEventArgs e)
        {
            string tag = "";
            if (sender is Button btn) tag = btn.Tag?.ToString() ?? "";
            else if (sender is MenuFlyoutItem mfi) tag = mfi.Tag?.ToString() ?? "";
            else return;

            _filtroEstado = tag;

            // Resetear estilo de botones de estado (Toolbar clásica)
            foreach (var b in new[] { BtnTodas, BtnRecibido, BtnEnProceso, BtnListo, BtnEntregado, BtnCancelado })
            {
                if (b == null) continue;
                b.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 241, 245, 249));
                b.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 41, 59));
            }

            // Aplicar seleccionado (Solo si el sender es un botón de la toolbar)
            if (sender is Button sBtn)
            {
                sBtn.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 173, 239));
                sBtn.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White);
            }

            AplicarFiltro();
        }

        // ── Filtros Rápidos (Tipo) ─────────────────────────────────────────────
        private void QuickFilter_Click(object sender, RoutedEventArgs e)
        {
            string tag = "";
            if (sender is Button btn) tag = btn.Tag?.ToString() ?? "";
            else if (sender is MenuFlyoutItem mfi) tag = mfi.Tag?.ToString() ?? "";
            else return;
            
            // Toggle effect
            _filtroTipo = (_filtroTipo == tag) ? "" : tag;

            // Visual feedback (Toolbar clásica)
            foreach (var b in new[] { BtnActivas, BtnHoy, BtnCreadas })
            {
                if (b != null)
                    b.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            }

            if (!string.IsNullOrEmpty(_filtroTipo) && sender is Button sBtn)
                sBtn.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(30, 0, 173, 239));

            AplicarFiltro();
        }

        // ── Calendario ────────────────────────────────────────────────────────
        private void FiltroCalendario_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            _fechaSeleccionada = args.NewDate?.DateTime;
            AplicarFiltro();
        }

        // ── Reset ─────────────────────────────────────────────────────────────
        private void LimpiarFiltros_Click(object sender, RoutedEventArgs e)
        {
            _filtroEstado = "";
            _filtroTipo = "";
            _fechaSeleccionada = null;
            FiltroCalendario.Date = null;
            if (FiltroCalendarioNarrow != null) FiltroCalendarioNarrow.Date = null;
            BusquedaBox.Text = "";

            // Reset Estilos
            foreach (var b in new[] { BtnTodas, BtnRecibido, BtnEnProceso, BtnListo, BtnEntregado, BtnCancelado })
            {
                b.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 241, 245, 249));
                b.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 41, 59));
            }
            BtnTodas.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 173, 239));
            BtnTodas.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White);
            
            foreach (var b in new[] { BtnActivas, BtnHoy, BtnCreadas })
                b.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

            AplicarFiltro();
        }

        private void BusquedaBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltro();
        }

        private void AplicarFiltro()
        {
            var todas = DataStore.Instance.Ordenes;
            string q = (BusquedaBox?.Text ?? "").Trim().ToLowerInvariant();

            IEnumerable<Orden> resultado = todas;

            // 1. Prioridad: Filtro por Calendario (Movimientos del día)
            if (_fechaSeleccionada.HasValue)
            {
                var target = _fechaSeleccionada.Value.Date;
                resultado = resultado.Where(o => 
                    o.FechaEntrada.Date == target || 
                    (o.FechaPagoSaldo.HasValue && o.FechaPagoSaldo.Value.Date == target));
            }
            else
            {
                // 2. Filtro por Tipo de Operación
                if (!string.IsNullOrEmpty(_filtroTipo))
                {
                    resultado = _filtroTipo switch
                    {
                        "Activas"    => resultado.Where(o => o.Estado != EstadoOrden.Entregado && o.Estado != EstadoOrden.Cancelado),
                        "EntregaHoy" => resultado.Where(o => o.FechaEntregaProgramada.Date == DateTime.Today),
                        "CreadasHoy" => resultado.Where(o => o.FechaEntrada.Date == DateTime.Today),
                        _ => resultado
                    };
                }

                // 3. Filtro por Estado (Clásico)
                if (!string.IsNullOrEmpty(_filtroEstado))
                {
                    resultado = _filtroEstado switch
                    {
                        "Recibido"  => resultado.Where(o => o.Estado == EstadoOrden.Recibido),
                        "EnProceso" => resultado.Where(o => o.Estado == EstadoOrden.EnProceso),
                        "Listo"     => resultado.Where(o => o.Estado == EstadoOrden.Listo),
                        "Entregado" => resultado.Where(o => o.Estado == EstadoOrden.Entregado),
                        "Cancelado" => resultado.Where(o => o.Estado == EstadoOrden.Cancelado),
                        _ => resultado
                    };
                }
            }

            // 4. Filtro por texto (Nombre, Telefono o ID)
            if (!string.IsNullOrEmpty(q))
            {
                resultado = resultado.Where(o =>
                    o.NombreCliente.ToLowerInvariant().Contains(q) ||
                    (o.Telefono != null && o.Telefono.Contains(q)) ||
                    o.Id.ToString().Contains(q));
            }

            OrdenesList.ItemsSource = resultado.ToList();
        }

        // ── Exportar a Excel ───────────────────────────────────────────────
        private async void ExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var items = OrdenesList.ItemsSource as List<Orden>;
                if (items == null || items.Count == 0) return;

                var savePicker = new FileSavePicker();
                savePicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                savePicker.FileTypeChoices.Add("Excel Workbook", new List<string>() { ".xlsx" });
                savePicker.SuggestedFileName = $"Ordenes_{DateTime.Now:yyyyMMdd_HHmm}";

                var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
                WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hWnd);

                var file = await savePicker.PickSaveFileAsync();
                if (file == null) return;

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Ordenes");

                    // Encabezados
                    worksheet.Cell(1, 1).Value = "TICKET #";
                    worksheet.Cell(1, 2).Value = "CLIENTE";
                    worksheet.Cell(1, 3).Value = "TELÉFONO";
                    worksheet.Cell(1, 4).Value = "DOMICILIO";
                    worksheet.Cell(1, 5).Value = "SERVICIOS";
                    worksheet.Cell(1, 6).Value = "TOTAL";
                    worksheet.Cell(1, 7).Value = "ESTADO";
                    worksheet.Cell(1, 8).Value = "FECHA INGRESO";
                    worksheet.Cell(1, 9).Value = "FECHA ENTREGA";

                    // Formato encabezados
                    var headerRange = worksheet.Range(1, 1, 1, 9);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#00ADEF");
                    headerRange.Style.Font.FontColor = XLColor.White;

                    // Datos
                    for (int i = 0; i < items.Count; i++)
                    {
                        var o = items[i];
                        int row = i + 2;
                        worksheet.Cell(row, 1).Value = o.Id;
                        worksheet.Cell(row, 2).Value = o.NombreCliente;
                        worksheet.Cell(row, 3).Value = o.Telefono;
                        worksheet.Cell(row, 4).Value = o.EsEntregaADomicilio ? "SÍ" : "NO";
                        worksheet.Cell(row, 5).Value = o.ResumenItems;
                        worksheet.Cell(row, 6).Value = (double)o.Total;
                        worksheet.Cell(row, 7).Value = o.EstadoDisplay;
                        worksheet.Cell(row, 8).Value = o.FechaEntrada.ToString("dd/MM/yyyy HH:mm");
                        worksheet.Cell(row, 9).Value = o.FechaEntregaProgramada.ToString("dd/MM/yyyy HH:mm");
                    }

                    worksheet.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var bytes = stream.ToArray();
                        await File.WriteAllBytesAsync(file.Path, bytes);
                    }
                }

                // Notificar éxito (opcional, pero recomendado)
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

        private async void WhatsApp_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Orden o)
            {
                string plantilla = AppSettings.Instance.MsgOrdenLista;
                string mensajeFinal;

                if (string.IsNullOrWhiteSpace(plantilla))
                {
                    string header = o.EsEntregaADomicilio 
                        ? "*¡Tu orden está en camino!* 🚚" 
                        : "*¡Tu pedido está listo para su recolección!* 🧺";
                    
                    string pagoStatus = o.SaldoPendiente <= 0 
                        ? "✅ *ESTADO: PAGADO*" 
                        : $"❌ *ESTADO: PENDIENTE ({o.SaldoPendienteDisplay})*";
                    
                    mensajeFinal = $"{header}\n\n" +
                                 $"*Cliente:* {o.NombreCliente}\n" +
                                 $"*Orden:* #{o.Id}\n" +
                                 $"*Teléfono:* {o.Telefono}\n" +
                                 $"\n{pagoStatus}\n\n" +
                                 "¡Gracias por tu preferencia! ✨";
                }
                else
                {
                    mensajeFinal = plantilla
                        .Replace("{{FOLIO}}", o.IdDisplay)
                        .Replace("{{CLIENTE}}", o.NombreCliente.ToUpper())
                        .Replace("{{TOTAL}}", o.TotalDisplay)
                        .Replace("{{ABONO}}", o.AnticipoDisplay)
                        .Replace("{{SALDO}}", o.SaldoPendienteDisplay)
                        .Replace("{{ENTREGA}}", o.FechaEntregaDisplay)
                        .Replace("{{NEGOCIO}}", AppSettings.Instance.NombreApp);
                }

                // Limpiar el teléfono y agregar prefijo +521 (México móvil)
                string digits = new string(o.Telefono.Where(char.IsDigit).ToArray());
                
                // Si tiene 10 dígitos (formato común en México), agregar 521
                if (digits.Length == 10)
                {
                    digits = "521" + digits;
                }
                // Si ya tiene el 52 pero no el 1 (a veces necesario para WhatsApp en México), asegurar formato
                else if (digits.StartsWith("52") && digits.Length == 12)
                {
                    // Ya parece estar completo pero si falta el '1' después del '52' para móviles:
                    // En WhatsApp el formato para México es 52 + 1 + 10 dígitos.
                    if (digits[2] != '1') 
                        digits = "521" + digits.Substring(2);
                }
                else if (digits.Length > 0 && !digits.StartsWith("52"))
                {
                    digits = "521" + digits;
                }

                try
                {
                    string url = $"https://wa.me/{digits}?text={Uri.EscapeDataString(mensajeFinal)}";
                    await Windows.System.Launcher.LaunchUriAsync(new Uri(url));
                }
                catch (Exception ex)
                {
                    var dialog = new ContentDialog
                    {
                        Title = "Error al abrir WhatsApp",
                        Content = "No se pudo abrir el enlace de WhatsApp. Verifique el número de teléfono.\n\n" + ex.Message,
                        CloseButtonText = "CERRAR",
                        XamlRoot = this.XamlRoot
                    };
                    await dialog.ShowAsync();
                }
            }
        }
        private async void AvanzarEstado_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is Orden orden && orden.PuedeAvanzar)
            {
                orden.Estado = (EstadoOrden)((int)orden.Estado + 1);
                await DataStore.Instance.ActualizarOrdenAsync(orden);
                AplicarFiltro();
            }
        }

        // ── Edición y detalle de la orden ─────────────────────────────────────
        private async void OrdenesList_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (e.ClickedItem is not Orden orden) return;
            
            ContentDialog? dialog = null;
            bool isReadOnly = orden.Estado == EstadoOrden.Cancelado || orden.Estado == EstadoOrden.Entregado;
            bool canCancel = orden.Estado != EstadoOrden.Cancelado;
            bool isCanceled = orden.Estado == EstadoOrden.Cancelado;

            // --- DISEÑO PREMIUM "BRISA DE MAR" ---
            var form = new StackPanel { Spacing = 16, Width = 400 };

            // Encabezado rápido con Estado
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var statusBadge = new Border
            {
                Background = orden.EstadoBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 4, 12, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            statusBadge.Child = new TextBlock { Text = orden.EstadoDisplay, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 41, 59)) };
            
            // Badge de Pago
            bool estaPagado = orden.SaldoPendiente <= 0;
            var pagoBadge = new Border
            {
                Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(estaPagado ? Windows.UI.Color.FromArgb(255, 22, 163, 74) : Windows.UI.Color.FromArgb(255, 217, 119, 6)),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 4, 12, 4),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            pagoBadge.Child = new TextBlock { 
                Text = estaPagado ? "✓ PAGADO" : "⚠ PENDIENTE", 
                FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)) 
            };

            var badgesStack = new StackPanel { Orientation = Orientation.Horizontal };
            badgesStack.Children.Add(statusBadge);
            badgesStack.Children.Add(pagoBadge);

            if (canCancel)
            {
                var cancelContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
                cancelContent.Children.Add(new FontIcon { Glyph = "\uE711", FontSize = 12 });
                cancelContent.Children.Add(new TextBlock { Text = "CANCELAR", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold });

                var cancelTopBtn = new Button
                {
                    Content = cancelContent,
                    Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
                    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 220, 38, 38)),
                    CornerRadius = new CornerRadius(14),
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Height = 32,
                    Padding = new Thickness(12, 0, 12, 0)
                };

                // Flyout de confirmacion
                var confirmFlyout = new Flyout();
                var flyoutContent = new StackPanel { Spacing = 12, Padding = new Thickness(4) };
                flyoutContent.Children.Add(new TextBlock { Text = "¿SEGURO DE CANCELAR?", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 153, 27, 27)) });
                flyoutContent.Children.Add(new TextBlock { Text = "Esta acción no se puede deshacer.", FontSize = 11, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 71, 85, 105)) });
                
                var btnConfirm = new Button { 
                    Content = "SI, CANCELAR", 
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 220, 38, 38)),
                    Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    CornerRadius = new CornerRadius(6)
                };

                btnConfirm.Click += async (fs, fe) => {
                    orden.Estado = EstadoOrden.Cancelado;
                    await DataStore.Instance.ActualizarOrdenAsync(orden);
                    confirmFlyout.Hide();
                    dialog?.Hide();
                    AplicarFiltro();
                };

                flyoutContent.Children.Add(btnConfirm);
                confirmFlyout.Content = flyoutContent;
                cancelTopBtn.Flyout = confirmFlyout;

                badgesStack.Children.Add(cancelTopBtn);
            }

            Grid.SetColumn(badgesStack, 1);
            headerGrid.Children.Add(new TextBlock { Text = $"TICKET #{orden.Id}", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            headerGrid.Children.Add(badgesStack);
            form.Children.Add(headerGrid);

            // Campos de Texto Refinados
            var nombreTb = new TextBox { Text = orden.NombreCliente, PlaceholderText = "Nombre del cliente *", CornerRadius = new CornerRadius(8), Height = 38 };
            var telefonoTb = new TextBox { Text = orden.Telefono ?? "", PlaceholderText = "Teléfono", CornerRadius = new CornerRadius(8), Height = 38 };
            var direccionTb = new TextBox { Text = orden.Direccion ?? "", PlaceholderText = "Dirección de entrega", CornerRadius = new CornerRadius(8), Height = 38 };
            var notasTb = new TextBox { Text = orden.Notas ?? "", PlaceholderText = "Instrucciones o notas adicionales...", AcceptsReturn = true, Height = 60, CornerRadius = new CornerRadius(8) };

            // Checkboxes de opciones
            var domicilioCheck = new CheckBox { Content = "Entrega a domicilio", IsChecked = orden.EsEntregaADomicilio, FontSize = 13 };
            var notasCheck = new CheckBox { Content = "Agregar notas", IsChecked = !string.IsNullOrEmpty(orden.Notas), FontSize = 13 };

            var checksPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 20 };
            checksPanel.Children.Add(domicilioCheck);
            checksPanel.Children.Add(notasCheck);

            // Campos Condicionales
            var direccionField = MakeLabeledField("DIRECCIÓN", direccionTb);
            direccionField.Visibility = domicilioCheck.IsChecked == true ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
            
            var notasField = MakeLabeledField("NOTAS", notasTb);
            notasField.Visibility = notasCheck.IsChecked == true ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

            // Handlers
            domicilioCheck.Checked += (s, e) => direccionField.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
            domicilioCheck.Unchecked += (s, e) => direccionField.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;

            notasCheck.Checked += (s, e) => notasField.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
            notasCheck.Unchecked += (s, e) => notasField.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;

            form.Children.Add(MakeLabeledField("CLIENTE", nombreTb));
            form.Children.Add(MakeLabeledField("TELÉFONO", telefonoTb));
            form.Children.Add(checksPanel);
            form.Children.Add(direccionField);
            form.Children.Add(notasField);

            // Resumen de Servicios (DataGrid Style)
            var itemsBorder = new Border
            {
                Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 248, 250, 252)),
                BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16)
            };

            var itemsStack = new StackPanel { Spacing = 8 };
            itemsStack.Children.Add(new TextBlock { Text = "RESUMEN DE SERVICIOS", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 100, 116, 139)), Margin = new Thickness(0,0,0,8) });

            if (orden.Items != null)
            {
                foreach (var it in orden.Items)
                {
                    var row = new Grid();
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var nom = new TextBlock { Text = $"{it.CantidadDisplay} {it.Servicio?.Nombre}", FontSize = 13, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 41, 59)) };
                    var sub = new TextBlock { Text = it.SubtotalDisplay, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 41, 59)) };

                    Grid.SetColumn(nom, 0);
                    Grid.SetColumn(sub, 1);
                    row.Children.Add(nom);
                    row.Children.Add(sub);
                    itemsStack.Children.Add(row);
                }
            }

            itemsStack.Children.Add(new Border { Height = 1, Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 226, 232, 240)), Margin = new Thickness(0, 8, 0, 8) });

            // Totales
            var totalsGrid = new Grid();
            totalsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            totalsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            totalsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            totalsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            totalsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            totalsGrid.Children.Add(new TextBlock { Text = "TOTAL:", FontWeight = Microsoft.UI.Text.FontWeights.Bold, FontSize = 14 });
            var totalVal = new TextBlock { Text = orden.TotalDisplay, FontWeight = Microsoft.UI.Text.FontWeights.Bold, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(totalVal, 1);
            totalsGrid.Children.Add(totalVal);

            var antLab = new TextBlock { Text = "ANTICIPO:", FontSize = 12, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 100, 116, 139)), Margin = new Thickness(0,4,0,0) };
            Grid.SetRow(antLab, 1);
            var antVal = new TextBlock { Text = orden.AnticipoDisplay, FontSize = 12, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 100, 116, 139)), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,4,0,0) };
            Grid.SetRow(antVal, 1); Grid.SetColumn(antVal, 1);
            totalsGrid.Children.Add(antLab); totalsGrid.Children.Add(antVal);

            var salLab = new TextBlock { Text = "PENDIENTE:", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 173, 239)), Margin = new Thickness(0,4,0,0) };
            Grid.SetRow(salLab, 2);
            var salVal = new TextBlock { Text = orden.SaldoPendienteDisplay, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 173, 239)), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,4,0,0) };
            Grid.SetRow(salVal, 2); Grid.SetColumn(salVal, 1);
            totalsGrid.Children.Add(salLab); totalsGrid.Children.Add(salVal);

            itemsStack.Children.Add(totalsGrid);
            itemsBorder.Child = itemsStack;
            form.Children.Add(itemsBorder);

            // Botón de Imprimir Moderno
            var imprimirBtn = new Button
            {
                Content = "🖨️ IMPRIMIR COMPROBANTE",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 173, 239)),
                Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                CornerRadius = new CornerRadius(8),
                Height = 40,
                Margin = new Thickness(0, 8, 0, 0),
                IsEnabled = orden.SaldoPendiente <= 0 // Solo permitir imprimir si está pagado
            };
            imprimirBtn.Click += async (s, args) => { await TicketGenerator.ImprimirTicketAsync(orden); };

            // CONTROL INTERACTIVO DE TURNOS EN DETALLES
            bool hayTurno = SesionLogica.Instance.HayCorteAbierto;

            // --- SECCIÓN DE ABONOS (SÓLO SI NO ESTÁ CANCELADA/ENTREGADA TOTALMENTE) ---

            if (!isReadOnly && orden.SaldoPendiente > 0)
            {
                var liquidarBtn = new Button { 
                    Content = hayTurno ? $"LIQUIDAR TOTAL ({orden.SaldoPendienteDisplay})" : "ABRIR TURNO PARA LIQUIDAR 🔒", 
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 22, 163, 74)),
                    Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    CornerRadius = new CornerRadius(8),
                    Height = 40,
                    IsEnabled = hayTurno // Bloqueo si no hay turno
                };
                
                liquidarBtn.Click += async (s, args) =>
                {
                    orden.Anticipo = orden.Total;
                    await DataStore.Instance.ActualizarOrdenAsync(orden);
                    liquidarBtn.Content = "CUENTA LIQUIDADA ✓";
                    liquidarBtn.IsEnabled = false;
                    
                    // Al liquidar, habilitar impresión y lanzar ticket automáticamente
                    imprimirBtn.IsEnabled = true;
                    await TicketGenerator.ImprimirTicketAsync(orden);
                    
                    AplicarFiltro();
                };

                form.Children.Add(liquidarBtn);
            }

            form.Children.Add(imprimirBtn);

            // BLOQUEO DE EDICIÓN SI ESTÁ CANCELADA, ENTREGADA O NO HAY TURNO
            if (isReadOnly || !hayTurno)
            {
                nombreTb.IsEnabled = false;
                telefonoTb.IsEnabled = false;
                direccionTb.IsEnabled = false;
                notasTb.IsEnabled = false;
                domicilioCheck.IsEnabled = false;

                if (!hayTurno && !isReadOnly)
                {
                    form.Children.Insert(0, new TextBlock { 
                        Text = "⚠️ Debes abrir un turno para editar o cobrar esta orden.",
                        Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 230, 40, 40)),
                        FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                        Margin = new Thickness(0,0,0,10),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });
                }

                // Si está cancelada, no permitir imprimir aunque esté "pagado" (opcional, ajustado según UX)
                if (isCanceled) imprimirBtn.IsEnabled = false;
            }

            var scroll = new ScrollViewer
            {
                Content = form,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 600 // Limitar altura para que el scroll se active
            };

            var dialogTitle = isCanceled ? "Orden Cancelada (Solo Lectura)" : 
                              (isReadOnly ? "Orden Entregada (Solo Lectura)" : "Detalles de la Orden");

            dialog = new ContentDialog
            {
                Title = dialogTitle,
                Content = scroll,
                PrimaryButtonText = isReadOnly ? null : "GUARDAR CAMBIOS",
                SecondaryButtonText = null, // Ahora esta arriba
                CloseButtonText = "CERRAR",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (!isReadOnly && result == ContentDialogResult.Primary)
            {
                if (!string.IsNullOrWhiteSpace(nombreTb.Text))
                {
                    orden.NombreCliente = nombreTb.Text;
                    orden.Telefono = telefonoTb.Text;
                    orden.Direccion = direccionTb.Text;
                    orden.EsEntregaADomicilio = domicilioCheck.IsChecked ?? false;
                    orden.Notas = notasTb.Text;
                    
                    await DataStore.Instance.ActualizarOrdenAsync(orden);
                    AplicarFiltro();
                }
            }
        }

        private static StackPanel MakeLabeledField(string label, Control field)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 136, 136, 153)), Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(field);
            return sp;
        }
    }
}

