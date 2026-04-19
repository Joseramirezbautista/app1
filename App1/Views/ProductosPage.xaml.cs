using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.UI;

namespace App1
{
    public sealed partial class ProductosPage : Page
    {
        public ProductosPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LimpiarBusqueda();
        }

        private void LimpiarBusqueda()
        {
            BusquedaBox.Text = "";
            ActualizarInterfazBusqueda(false);
            AplicarFiltro();
        }

        // ── Búsqueda / Scanner ───────────────────────────────────────────────

        private void BusquedaBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            bool hayTexto = !string.IsNullOrEmpty(BusquedaBox.Text);
            ActualizarInterfazBusqueda(hayTexto);
            AplicarFiltro();
        }

        private void ActualizarInterfazBusqueda(bool hayTexto)
        {
            LimpiarBtn.Visibility = hayTexto ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
            ScanHintText.Visibility = hayTexto ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
        }

        private void BusquedaBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key != Windows.System.VirtualKey.Enter) return;

            string codigo = BusquedaBox.Text.Trim();
            if (string.IsNullOrEmpty(codigo)) return;

            var exacto = DataStore.Instance.Productos
                .FirstOrDefault(p => p.CodigoBarra == codigo);

            if (exacto != null)
            {
                ProductosList.ItemsSource = new[] { exacto };
                EmptyState.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
                ActualizarStats();
            }
            else
            {
                AplicarFiltro();
            }
        }

        private void Limpiar_Click(object sender, RoutedEventArgs e) => LimpiarBusqueda();

        private void AplicarFiltro()
        {
            string q = BusquedaBox.Text.Trim().ToLowerInvariant();

            var resultado = string.IsNullOrEmpty(q)
                ? DataStore.Instance.Productos.ToList()
                : DataStore.Instance.Productos
                    .Where(p => p.Nombre.ToLowerInvariant().Contains(q) || p.CodigoBarra.Contains(q))
                    .ToList();

            ProductosList.ItemsSource = resultado;

            bool vacio = !resultado.Any();
            EmptyState.Visibility = vacio ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

            if (vacio)
            {
                EmptyText.Text = string.IsNullOrEmpty(q) ? "No hay productos en el catálogo" : "Sin resultados";
                EmptySubText.Text = string.IsNullOrEmpty(q) ? "Agrega tu primer producto arriba" : $"No coincide con \"{q}\"";
            }

            ActualizarStats();
        }

        private void ActualizarStats()
        {
            var todos = DataStore.Instance.Productos;
            TotalProductosText.Text = todos.Count.ToString();
            StockBajoText.Text = todos.Count(p => p.Existencia > 0 && p.Existencia <= 10).ToString();
            SinStockText.Text = todos.Count(p => p.Existencia <= 0).ToString();
        }

        // ── Acciones CRUD ─────────────────────────────────────────────────────

        private async void AgregarProducto_Click(object sender, RoutedEventArgs e)
        {
            await MostrarDialogo(null);
            AplicarFiltro();
        }

        private async void EditarProducto_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Producto p)
            {
                await MostrarDialogo(p);
                AplicarFiltro();
            }
        }

        private async void EliminarProducto_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not Producto p) return;

            var confirm = new ContentDialog
            {
                Title = "Eliminar producto",
                Content = $"¿Deseas eliminar \"{p.Nombre}\"? Esta acción es permanente.",
                PrimaryButtonText = "Eliminar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot
            };

            var result = await confirm.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                DataStore.Instance.Productos.Remove(p);
                AplicarFiltro();
            }
        }

        // ── Diálogo de Formulario ──────────────────────────────────────────────

        private async Task MostrarDialogo(Producto? editar)
        {
            bool esNuevo = editar == null;

            var nombreTb = MakeTextBox(editar?.Nombre ?? "", "Ej: Detergente");
            var codigoTb = MakeTextBox(editar?.CodigoBarra ?? "", "Código de barras");
            var existenciaTb = MakeTextBox(editar?.Existencia.ToString(CultureInfo.InvariantCulture) ?? "0", "0");
            var costoTb = MakeTextBox(editar?.Costo.ToString(CultureInfo.InvariantCulture) ?? "0.00", "0.00");
            var errorBlock = new TextBlock { Foreground = new SolidColorBrush(Colors.Red), Visibility = Microsoft.UI.Xaml.Visibility.Collapsed, Margin = new Thickness(0, 10, 0, 0) };

            var form = new StackPanel { Spacing = 10, Width = 300 };
            form.Children.Add(MakeLabeledField("Nombre *", nombreTb));
            form.Children.Add(MakeLabeledField("Código", codigoTb));
            form.Children.Add(MakeLabeledField("Existencia", existenciaTb));
            form.Children.Add(MakeLabeledField("Costo ($)", costoTb));
            form.Children.Add(errorBlock);

            var dialog = new ContentDialog
            {
                Title = esNuevo ? "Nuevo Producto" : "Editar Producto",
                Content = form,
                PrimaryButtonText = "Guardar",
                CloseButtonText = "Cancelar",
                XamlRoot = this.XamlRoot
            };

            dialog.PrimaryButtonClick += async (s, args) =>
            {
                var deferral = args.GetDeferral();
                try
                {
                    if (string.IsNullOrWhiteSpace(nombreTb.Text))
                    {
                        errorBlock.Text = "El nombre es obligatorio.";
                        errorBlock.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    bool v1 = decimal.TryParse(existenciaTb.Text.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal ex);
                    bool v2 = decimal.TryParse(costoTb.Text.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal co);

                    if (!v1 || !v2)
                    {
                        errorBlock.Text = "Existencia o costo inválidos.";
                        errorBlock.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
                        args.Cancel = true;
                    }
                    else
                    {
                        if (esNuevo) await DataStore.Instance.AgregarProductoAsync(nombreTb.Text, codigoTb.Text, ex, co);
                        else { 
                            editar!.Nombre = nombreTb.Text; editar.CodigoBarra = codigoTb.Text; editar.Existencia = ex; editar.Costo = co; 
                            await DataStore.Instance.ActualizarProductoAsync(editar);
                        }
                    }
                }
                finally
                {
                    deferral.Complete();
                }
            };

            await dialog.ShowAsync();
        }

        private static TextBox MakeTextBox(string v, string p) => new TextBox { Text = v, PlaceholderText = p };

        private static StackPanel MakeLabeledField(string label, TextBox tb)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 12, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(tb);
            return sp;
        }
    }
}
