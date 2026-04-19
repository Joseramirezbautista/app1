using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace App1
{
    public static class VentaRapidaHelper
    {
        public static async Task ShowDialogAsync(XamlRoot xamlRoot)
        {
            var carrito = new ObservableCollection<VentaItem>();

            var searchBox = new AutoSuggestBox { PlaceholderText = "Escanear codigo de barras o buscar...", Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
            var listPanel = new StackPanel { Spacing = 4, Margin = new Thickness(0,10,0,10), Height = 200 };
            var scrollViewer = new ScrollViewer { Content = listPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            
            var totalTb = new TextBlock { Text = "$0.00", FontSize = 32, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromArgb(255, 73, 130, 5)) };
            var recibidoBox = new TextBox { PlaceholderText = "0.00", Width = 260, Height = 50, FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.Bold };
            var cambioTb = new TextBlock { Text = "$0.00", FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold };
            
            Action updateTotals = () =>
            {
                decimal t = carrito.Sum(x => x.Subtotal);
                totalTb.Text = $"${t:N2}";
                
                decimal rec = 0;
                if (!string.IsNullOrWhiteSpace(recibidoBox.Text))
                    decimal.TryParse(recibidoBox.Text.Replace("$","").Trim(), out rec);
                
                decimal c = rec - t;
                cambioTb.Text = $"${c:N2}";
                cambioTb.Foreground = new SolidColorBrush(c < 0 ? Color.FromArgb(255, 230, 40, 40) : Color.FromArgb(255, 0, 173, 239));
            };

            recibidoBox.TextChanged += (s, args) => updateTotals();

            Action<decimal> addEf = (val) => { 
                if (val < 0) recibidoBox.Text = carrito.Sum(x => x.Subtotal).ToString("0.00");
                else {
                   decimal cur = 0;
                   if (!string.IsNullOrWhiteSpace(recibidoBox.Text)) decimal.TryParse(recibidoBox.Text.Replace("$","").Trim(), out cur);
                   recibidoBox.Text = (cur + val).ToString("0.00"); 
                }
            };

            var btnExacto = new Button { Content = "Exacto", FontSize=12, Padding=new Thickness(6,4,6,4), Height=30, Background=new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)) };
            btnExacto.Click += (s,e) => addEf(-1);
            var btn50 = new Button { Content = "$50", FontSize=12, Padding=new Thickness(6,4,6,4), Height=30, Background=new SolidColorBrush(Color.FromArgb(50, 0, 120, 212)) };
            btn50.Click += (s,e) => addEf(50);
            var btn100 = new Button { Content = "$100", FontSize=12, Padding=new Thickness(6,4,6,4), Height=30, Background=new SolidColorBrush(Color.FromArgb(50, 0, 120, 212)) };
            btn100.Click += (s,e) => addEf(100);
            var btn200 = new Button { Content = "$200", FontSize=12, Padding=new Thickness(6,4,6,4), Height=30, Background=new SolidColorBrush(Color.FromArgb(50, 73, 130, 5)) };
            btn200.Click += (s,e) => addEf(200);
            var btn500 = new Button { Content = "$500", FontSize=12, Padding=new Thickness(6,4,6,4), Height=30, Background=new SolidColorBrush(Color.FromArgb(50, 73, 130, 5)) };
            btn500.Click += (s,e) => addEf(500);
            var btnClearBtn = new Button { Content = "Borrar", FontSize=12, Padding=new Thickness(6,4,6,4), Height=30, Foreground = new SolidColorBrush(Color.FromArgb(255, 230, 40, 40)) };
            btnClearBtn.Click += (s,e) => { recibidoBox.Text = ""; updateTotals(); };

            var quickBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0,6,0,10) };
            quickBtns.Children.Add(btnExacto);
            quickBtns.Children.Add(btn50);
            quickBtns.Children.Add(btn100);
            quickBtns.Children.Add(btn200);
            quickBtns.Children.Add(btn500);
            quickBtns.Children.Add(btnClearBtn);

            Action renderList = null!;
            renderList = () =>
            {
                listPanel.Children.Clear();
                foreach (var item in carrito)
                {
                    var row = new Grid { Margin = new Thickness(0,2,0,2) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var nom = new TextBlock { Text = item.ProductoNombre, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                    var sub = new TextBlock { Text = item.SubtotalDisplay, VerticalAlignment = VerticalAlignment.Center, Width = 60, TextAlignment = TextAlignment.Right };
                    
                    var cantSb = new TextBox { Text = item.Cantidad.ToString(), Width = 70, Height = 40, FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Margin = new Thickness(5,0,5,0), TextAlignment = TextAlignment.Center };
                    cantSb.TextChanged += (s, e) => {
                        if (int.TryParse(cantSb.Text, out int qty) && qty >= 1) {
                            item.Cantidad = qty;
                            sub.Text = item.SubtotalDisplay;
                            updateTotals();
                        }
                    };

                    var delBtn = new Button { Content = "✕", FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 41, 59)), Background = new SolidColorBrush(Color.FromArgb(255, 230, 40, 40)), Margin=new Thickness(5,0,0,0), Padding = new Thickness(10,6,10,6), CornerRadius = new CornerRadius(6) };
                    delBtn.Click += (s, e) => { carrito.Remove(item); renderList(); updateTotals(); };

                    Grid.SetColumn(nom, 0); Grid.SetColumn(cantSb, 1); Grid.SetColumn(sub, 2); Grid.SetColumn(delBtn, 3);
                    row.Children.Add(nom); row.Children.Add(cantSb); row.Children.Add(sub); row.Children.Add(delBtn);
                    listPanel.Children.Add(row);
                }
            };

            searchBox.TextChanged += (sender, args) =>
            {
                if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
                {
                    var q = sender.Text.Trim().ToLower();
                    if (string.IsNullOrEmpty(q))
                    {
                        sender.ItemsSource = null;
                        return;
                    }
                    sender.ItemsSource = DataStore.Instance.Productos
                        .Where(p => p.Nombre.ToLower().Contains(q) || (p.CodigoBarra != null && p.CodigoBarra.ToLower().Contains(q)))
                        .Select(p => p.Nombre)
                        .ToList();
                }
            };

            searchBox.QuerySubmitted += (sender, args) =>
            {
                Producto? prod = null;
                if (args.ChosenSuggestion != null)
                {
                    var nb = args.ChosenSuggestion.ToString();
                    prod = DataStore.Instance.Productos.FirstOrDefault(p => p.Nombre == nb);
                }
                else if (!string.IsNullOrEmpty(args.QueryText))
                {
                    var q = args.QueryText.Trim().ToLower();
                    prod = DataStore.Instance.Productos.FirstOrDefault(p => 
                        (p.CodigoBarra != null && p.CodigoBarra.ToLower() == q) || p.Nombre.ToLower().Contains(q)
                    );
                }

                if (prod != null)
                {
                    var existente = carrito.FirstOrDefault(x => x.ProductoId == prod.Id);
                    if (existente != null) existente.Cantidad++;
                    else carrito.Add(new VentaItem { Producto = prod, Cantidad = 1 });
                    
                    searchBox.Text = "";
                    searchBox.ItemsSource = null;
                    renderList();
                    updateTotals();
                }
            };

            // Layout
            var body = new StackPanel { Width = 460 };
            
            // Envolver todo en un ScrollViewer para pantallas pequeñas
            var mainScroll = new ScrollViewer 
            { 
                Content = body, 
                MaxHeight = 600, 
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            body.Children.Add(new TextBlock { Text = "Venta Rápida", FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Margin = new Thickness(0,0,0,14) });
            body.Children.Add(searchBox);
            
            var headGrid = new Grid { Margin = new Thickness(0,10,0,5) };
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            var h1 = new TextBlock{Text="Escanear Producto", FontSize=12, Foreground=new SolidColorBrush(Windows.UI.Color.FromArgb(255,136,136,153))};
            var h2 = new TextBlock{Text="Cant", FontSize=12, Foreground=new SolidColorBrush(Windows.UI.Color.FromArgb(255,136,136,153)), Margin=new Thickness(5,0,0,0)};
            var h3 = new TextBlock{Text="Subt", FontSize=12, Foreground=new SolidColorBrush(Windows.UI.Color.FromArgb(255,136,136,153)), TextAlignment=TextAlignment.Right};
            Grid.SetColumn(h1,0); Grid.SetColumn(h2,1); Grid.SetColumn(h3,2);
            headGrid.Children.Add(h1); headGrid.Children.Add(h2); headGrid.Children.Add(h3);
            
            body.Children.Add(headGrid);
            body.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)) });
            body.Children.Add(scrollViewer);
            body.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)), Margin = new Thickness(0,0,0,10) });

            recibidoBox.Width = double.NaN;
            recibidoBox.HorizontalAlignment = HorizontalAlignment.Stretch;

            var footGrid = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            
            var totalPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,0,0,15) };
            totalPanel.Children.Add(new TextBlock { Text = "TOTAL A COBRAR", FontSize=12, Foreground=new SolidColorBrush(Windows.UI.Color.FromArgb(255,136,136,153)), HorizontalAlignment=HorizontalAlignment.Right });
            totalPanel.Children.Add(totalTb);
            footGrid.Children.Add(totalPanel);

            footGrid.Children.Add(new TextBlock { Text = "Efectivo Recibido:", FontSize=13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground=new SolidColorBrush(Windows.UI.Color.FromArgb(255,180,180,200)), Margin=new Thickness(0,0,0,5) });
            footGrid.Children.Add(recibidoBox);
            
            quickBtns.HorizontalAlignment = HorizontalAlignment.Stretch;
            footGrid.Children.Add(quickBtns);
            
            var cambioPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,15,0,0) };
            cambioPanel.Children.Add(new TextBlock { Text = "CAMBIO:", FontSize=20, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground=new SolidColorBrush(Windows.UI.Color.FromArgb(255,136,136,153)), VerticalAlignment = VerticalAlignment.Center });
            cambioPanel.Children.Add(cambioTb);
            footGrid.Children.Add(cambioPanel);
            
            body.Children.Add(footGrid);

            var dialog = new ContentDialog
            {
                Content = mainScroll,
                PrimaryButtonText = "Cobrar e Imprimir",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot,
                IsPrimaryButtonEnabled = SesionLogica.Instance.HayCorteAbierto
            };

            // Banner de advertencia si no hay turno
            var warningBanner = new Grid 
            { 
                Background = new SolidColorBrush(Color.FromArgb(20, 230, 40, 40)),
                Padding = new Thickness(12),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0,10,0,0),
                Visibility = SesionLogica.Instance.HayCorteAbierto ? Visibility.Collapsed : Visibility.Visible
            };
            warningBanner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            warningBanner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            
            var warnText = new TextBlock { Text = "⚠️ Activa caja para cobrar", VerticalAlignment = VerticalAlignment.Center, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(255, 230, 40, 40)) };
            var warnBtn = new Button { Content = "Ir a Corte", Background = new SolidColorBrush(Color.FromArgb(255, 230, 40, 40)), Foreground = new SolidColorBrush(Microsoft.UI.Colors.White), CornerRadius = new CornerRadius(6) };
            warnBtn.Click += (s, e) => { 
                dialog.Hide(); 
                if (App.MainWindow.Content is ShellPage shell) {
                   shell.GetNavigationFrame().Navigate(typeof(CorteCajaPage));
                }
            };
            
            Grid.SetColumn(warnText, 0); Grid.SetColumn(warnBtn, 1);
            warningBanner.Children.Add(warnText); warningBanner.Children.Add(warnBtn);
            body.Children.Add(warningBanner);

            // Suscribirse para habilitar el botón si abre turno in-place
            EventHandler handler = (s, e) => {
                dialog.DispatcherQueue?.TryEnqueue(() => {
                    dialog.IsPrimaryButtonEnabled = SesionLogica.Instance.HayCorteAbierto;
                    warningBanner.Visibility = SesionLogica.Instance.HayCorteAbierto ? Visibility.Collapsed : Visibility.Visible;
                });
            };
            SesionLogica.Instance.TurnoEstadoCambiado += handler;

            var res = await dialog.ShowAsync();
            SesionLogica.Instance.TurnoEstadoCambiado -= handler;

            if (res == ContentDialogResult.Primary && carrito.Count > 0)
            {
                decimal tot = carrito.Sum(x => x.Subtotal);
                decimal rec = 0;
                if (!string.IsNullOrWhiteSpace(recibidoBox.Text))
                    decimal.TryParse(recibidoBox.Text.Replace("$","").Trim(), out rec);

                // Descontar inventario
                foreach(var item in carrito)
                {
                    var prod = DataStore.Instance.Productos.FirstOrDefault(p => p.Id == item.ProductoId);
                    if (prod != null)
                    {
                        prod.Existencia -= item.Cantidad;
                        await DataStore.Instance.ActualizarProductoAsync(prod);
                    }
                }

                // Guardar Venta
                var venta = await DataStore.Instance.CrearVentaAsync(carrito.ToList(), tot, rec);

                // Llamar al generador
                await TicketGenerator.ImprimirTicketVentaAsync(venta);
            }
        }
    }
}

