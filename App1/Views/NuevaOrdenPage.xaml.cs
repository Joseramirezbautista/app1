using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace App1
{
    public sealed partial class NuevaOrdenPage : Page
    {
        public ObservableCollection<Servicio>  Servicios    => DataStore.Instance.Servicios;
        public ObservableCollection<OrdenItem> CarritoItems { get; } = new();

        protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ActualizarEstadoTurno();
            SesionLogica.Instance.TurnoEstadoCambiado += Instance_TurnoEstadoCambiado;
        }

        protected override void OnNavigatedFrom(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            SesionLogica.Instance.TurnoEstadoCambiado -= Instance_TurnoEstadoCambiado;
        }

        private void Instance_TurnoEstadoCambiado(object? sender, EventArgs e)
        {
            ActualizarEstadoTurno();
        }

        private void ActualizarEstadoTurno()
        {
            if (NoShiftOverlay != null)
            {
                NoShiftOverlay.Visibility = SesionLogica.Instance.HayCorteAbierto
                    ? Microsoft.UI.Xaml.Visibility.Collapsed
                    : Microsoft.UI.Xaml.Visibility.Visible;
            }
        }

        private async void AbrirCajaAqui_Click(object sender, RoutedEventArgs e)
        {
            await TurnoHelper.AbrirTurnoAsync(this.XamlRoot);
        }

        public NuevaOrdenPage()
        {
            this.InitializeComponent();

            // Set default delivery date to +2 days from now.
            var defaultDate = DateTime.Now.AddDays(2);
            FechaEntregaPicker.Date = new DateTimeOffset(defaultDate);
            HoraEntregaCombo.SelectedIndex = 4; // Default to 12:00 PM

            CarritoItems.CollectionChanged += (_, _) =>
            {
                ActualizarTotal();
                EmptyCartText.Visibility = CarritoItems.Count == 0
                    ? Microsoft.UI.Xaml.Visibility.Visible
                    : Microsoft.UI.Xaml.Visibility.Collapsed;
            };
        }

        // ── Agregar servicio al carrito ──────────────────────────────────────
        private void Servicio_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (e.ClickedItem is not Servicio svc) return;

            var existente = CarritoItems.FirstOrDefault(i => i.Servicio?.Id == svc.Id);
            if (existente != null)
            {
                if (existente.EsPorKg)
                    existente.Kilos++;
                else
                    existente.Cantidad++;
            }
            else
            {
                var nuevo = new OrdenItem { Servicio = svc };
                if (nuevo.EsPorKg)
                {
                    nuevo.Kilos = 1;
                    nuevo.Gramos = 0;
                }
                else
                {
                    nuevo.Cantidad = 1;
                }
                CarritoItems.Add(nuevo);
            }

            ActualizarTotal();
        }

        // ── Quitar item del carrito ──────────────────────────────────────────
        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is OrdenItem item)
            {
                CarritoItems.Remove(item);
                ActualizarTotal();
            }
        }

        // ── Actualizar cantidad desde input ──────────────────────────────────
        private void CantidadBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox && textBox.Tag is OrdenItem item)
            {
                if (decimal.TryParse(textBox.Text.Trim(), out decimal nuevaCantidad) && nuevaCantidad >= 0)
                {
                    item.Cantidad = nuevaCantidad;
                    ActualizarTotal();
                }
                else if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    item.Cantidad = 0;
                    ActualizarTotal();
                }
            }
        }

        private void KgBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox && textBox.Tag is OrdenItem item)
            {
                if (decimal.TryParse(textBox.Text.Trim(), out decimal val) && val >= 0)
                {
                    item.Kilos = val;
                    ActualizarTotal();
                }
                else if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    item.Kilos = 0;
                    ActualizarTotal();
                }
            }
        }

        private void GrBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox && textBox.Tag is OrdenItem item)
            {
                if (int.TryParse(textBox.Text.Trim(), out int val) && val >= 0)
                {
                    item.Gramos = val;
                    ActualizarTotal();
                }
                else if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    item.Gramos = 0;
                    ActualizarTotal();
                }
            }
        }

        // ── Actualizar total visible ─────────────────────────────────────────
        private void ActualizarTotal()
        {
            TotalText.Text = $"${CarritoItems.Sum(i => i.Subtotal):N2}";
        }

        // ── Limpiar formulario ───────────────────────────────────────────────
        private void Limpiar_Click(object sender, RoutedEventArgs e)
        {
            CarritoItems.Clear();
            ClienteBox.Text   = "";
            TelefonoBox.Text  = "";
            DireccionBox.Text = "";
            DomicilioCheck.IsChecked = false;
            NotasBox.Text     = "";
            AnticipoBox.Text  = "";
            TotalText.Text    = "$0";
            
            var defaultDate = System.DateTime.Now.AddDays(2);
            FechaEntregaPicker.Date = new System.DateTimeOffset(defaultDate);
            HoraEntregaCombo.SelectedIndex = 4;
        }

        // ── Crear orden ──────────────────────────────────────────────────────
        private async void CrearOrden_Click(object sender, RoutedEventArgs e)
        {
            if (!SesionLogica.Instance.HayCorteAbierto)
            {
                await Dialogo("Turno Requerido", "Debes abrir un turno (Corte de Caja) antes de registrar una nueva orden.");
                return;
            }

            if (CarritoItems.Count == 0)
            {
                await Dialogo("Sin servicios", "Agrega al menos un servicio a la orden.");
                return;
            }

            string cliente = ClienteBox.Text.Trim();
            if (string.IsNullOrEmpty(cliente))
            {
                await Dialogo("Falta informacion", "Ingresa el nombre del cliente.");
                ClienteBox.Focus(FocusState.Programmatic);
                return;
            }
            
            decimal anticipo = 0;
            if (!string.IsNullOrWhiteSpace(AnticipoBox.Text))
            {
                if (!decimal.TryParse(AnticipoBox.Text.Replace("$", "").Trim(), out anticipo))
                {
                    await Dialogo("Error en Anticipo", "El formato del pago anticipado no es valido.");
                    AnticipoBox.Focus(FocusState.Programmatic);
                    return;
                }
            }

            if (!FechaEntregaPicker.Date.HasValue)
            {
                 await Dialogo("Falta informacion", "Selecciona una fecha de entrega.");
                 return;
            }

            var selectedDate = FechaEntregaPicker.Date.Value.Date;
            
            // Parsing simple de la hora seleccionada
            System.TimeSpan selectedTime = System.TimeSpan.FromHours(12);
            if (HoraEntregaCombo.SelectedItem is string horaStr)
            {
                if (System.DateTime.TryParse(horaStr, out System.DateTime parsedTime))
                    selectedTime = parsedTime.TimeOfDay;
            }

            var fechaEntrega = selectedDate.Add(selectedTime);

            var orden = await DataStore.Instance.CrearOrdenAsync(
                cliente,
                TelefonoBox.Text.Trim(),
                DireccionBox.Text.Trim(),
                DomicilioCheck.IsChecked ?? false,
                CarritoItems.ToList(),
                NotasBox.Text.Trim(),
                anticipo,
                fechaEntrega);

            // Imprimir ticket de control interno automático
            await TicketGenerator.ImprimirTicketControlInternoAsync(orden);

            // Mostrar nuevo diálogo de éxito interactivo detallado con WhatsApp
            var successDlg = new Views.SuccessOrderDialog(orden)
            {
                XamlRoot = this.XamlRoot
            };
            await successDlg.ShowAsync();

            Limpiar_Click(this, new RoutedEventArgs());
        }

        private Task Dialogo(string titulo, string mensaje)
        {
            var tcs = new System.Threading.Tasks.TaskCompletionSource();
            var dlg = new ContentDialog
            {
                Title           = titulo,
                Content         = mensaje,
                CloseButtonText = "OK",
                XamlRoot        = this.XamlRoot
            };
            dlg.CloseButtonClick += (_, _) => tcs.SetResult();
            _ = dlg.ShowAsync();
            return tcs.Task;
        }
    }
}

