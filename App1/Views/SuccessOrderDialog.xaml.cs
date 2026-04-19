using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Windows.System;
using System.Net;
using Windows.Foundation;
using System.Threading.Tasks;

namespace App1.Views
{
    public sealed partial class SuccessOrderDialog : ContentDialog
    {
        private Orden _orden = null!;

        public SuccessOrderDialog(Orden orden)
        {
            this.InitializeComponent();
            _orden = orden;
            CargarDatos();
        }

        private void CargarDatos()
        {
            FolioText.Text = _orden.IdDisplay;
            ClienteNombreText.Text = _orden.NombreCliente;
            ClienteTelefonoText.Text = string.IsNullOrEmpty(_orden.Telefono) ? "Sin teléfono registrado" : _orden.Telefono;
            
            TotalText.Text = _orden.TotalDisplay;
            SaldoText.Text = _orden.SaldoPendienteDisplay;
            FechaEntregaText.Text = _orden.FechaEntregaDisplay;

            // Enlazar items para el desglose visual
            ItemsDetailsList.ItemsSource = _orden.Items.Select(i => new {
                ResumenBreve = $"{i.Cantidad:G}x {i.Servicio?.Nombre}",
                SubtotalDisplay = i.SubtotalDisplay
            }).ToList();
        }

        private async void EnviarWhatsApp_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_orden.Telefono)) return;

            string plantilla = AppSettings.Instance.MsgNuevaOrden;
            string mensajeFinal;

            if (string.IsNullOrWhiteSpace(plantilla))
            {
                // Fallback al diseño premium original si no hay plantilla
                mensajeFinal = GenerarMensajePremiumFallback();
            }
            else
            {
                mensajeFinal = ReemplazarEtiquetas(plantilla);
            }

            string mensajeEncoded = Uri.EscapeDataString(mensajeFinal);
            string telefono = new string(_orden.Telefono.Where(char.IsDigit).ToArray());
            
            // Si tiene 10 dígitos (México), agregar 521
            if (telefono.Length == 10) telefono = "521" + telefono;

            string url = $"https://wa.me/{telefono}?text={mensajeEncoded}";
            
            try
            {
                await Launcher.LaunchUriAsync(new Uri(url));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error WhatsApp: {ex.Message}");
            }
        }

        private string ReemplazarEtiquetas(string template)
        {
            return template
                .Replace("{{FOLIO}}", _orden.IdDisplay)
                .Replace("{{CLIENTE}}", _orden.NombreCliente.ToUpper())
                .Replace("{{TOTAL}}", _orden.TotalDisplay)
                .Replace("{{ABONO}}", _orden.AnticipoDisplay)
                .Replace("{{SALDO}}", _orden.SaldoPendienteDisplay)
                .Replace("{{ENTREGA}}", _orden.FechaEntregaDisplay)
                .Replace("{{NEGOCIO}}", AppSettings.Instance.NombreApp)
                .Replace("{{DETALLE}}", GenerarResumenItems());
        }

        private string GenerarResumenItems()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var item in _orden.Items)
            {
                sb.AppendLine($"- {item.Cantidad:G}x {item.Servicio?.Nombre} ({item.SubtotalDisplay})");
            }
            return sb.ToString().TrimEnd();
        }

        private string GenerarMensajePremiumFallback()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("*LavanTech - Recibo Digital* 🧺");
            sb.AppendLine("--------------------------");
            sb.AppendLine($"*Folio:* {_orden.IdDisplay}");
            sb.AppendLine($"*Cliente:* {_orden.NombreCliente.ToUpper()}");
            sb.AppendLine("--------------------------");
            sb.AppendLine("*Detalle de Servicios:*");
            sb.AppendLine(GenerarResumenItems());
            sb.AppendLine("--------------------------");
            sb.AppendLine($"*Total:* {_orden.TotalDisplay}");
            sb.AppendLine($"*Abono:* {_orden.AnticipoDisplay}");
            if (_orden.SaldoPendiente > 0)
                sb.AppendLine($"*Saldo Pendiente: {_orden.SaldoPendienteDisplay}* ⚠️");
            else
                sb.AppendLine("*Estado: TOTALMENTE PAGADO* ✅");
            sb.AppendLine("--------------------------");
            sb.AppendLine($"📅 *Entrega aprox:* {_orden.FechaEntregaDisplay}");
            sb.AppendLine("--------------------------");
            sb.AppendLine("¡Muchas gracias por su preferencia! ✨");
            return sb.ToString();
        }
    }
}
