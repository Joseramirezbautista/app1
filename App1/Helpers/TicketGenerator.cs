using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.System;

namespace App1
{
    public static class TicketGenerator
    {
        public static async Task ImprimirTicketAsync(Orden orden)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("<!DOCTYPE html>");
                sb.AppendLine("<html lang='es'>");
                sb.AppendLine("<head>");
                sb.AppendLine("<meta charset='UTF-8'>");
                sb.AppendLine("<style>");
                // Ancho de 300px ideal para impresoras térmicas de 80mm
                sb.AppendLine("  body { font-family: 'Courier New', Courier, monospace; font-size: 14px; width: 300px; margin: 0 auto; color: #000; padding: 10px; }");
                sb.AppendLine("  .text-center { text-align: center; }");
                sb.AppendLine("  .text-right { text-align: right; }");
                sb.AppendLine("  .bold { font-weight: bold; }");
                sb.AppendLine("  .line { border-bottom: 1px dashed #000; margin: 10px 0; }");
                sb.AppendLine("  .item-table { width: 100%; border-collapse: collapse; }");
                sb.AppendLine("  .item-table td { padding: 4px 0; vertical-align: top; }");
                sb.AppendLine("  .col-cant { width: 30px; text-align: left; }");
                sb.AppendLine("  .col-desc { width: 180px; text-align: left; }");
                sb.AppendLine("  .col-total { width: 80px; text-align: right; }");
                sb.AppendLine("  @media print {");
                sb.AppendLine("     @page { margin: 0; }");
                sb.AppendLine("     body { width: 100%; margin: 0; padding: 0; }");
                sb.AppendLine("  }");
                sb.AppendLine("</style>");
                sb.AppendLine("</head>");
                // Al cargar la página, se abre automáticamente la ventana de impresión
                sb.AppendLine("<body onload='window.print()'>");
                
                string header = AppSettings.Instance.TicketHeader;
                string subHeader = AppSettings.Instance.TicketSubHeader.Replace("\n", "<br/>");
                string footer = AppSettings.Instance.TicketFooter.Replace("\n", "<br/>");

                sb.AppendLine($"<div class='text-center bold' style='font-size: 22px;'>{header}</div>");
                sb.AppendLine($"<div class='text-center'>{subHeader}</div>");
                sb.AppendLine("<div class='line'></div>");
                
                sb.AppendLine($"<div>Ticket: <span class='bold'>#{orden.Id}</span></div>");
                sb.AppendLine($"<div>Fecha: {orden.FechaEntrada:dd/MM/yyyy HH:mm}</div>");
                sb.AppendLine($"<div>Cliente: <span class='bold'>{orden.NombreCliente}</span></div>");
                if (!string.IsNullOrEmpty(orden.Telefono))
                    sb.AppendLine($"<div>Tel: {orden.Telefono}</div>");
                
                string atendio = SesionLogica.Instance.UsuarioActual?.Nombre ?? "Admin";
                sb.AppendLine($"<div>Atendido por: {atendio}</div>");
                
                sb.AppendLine("<div class='line'></div>");
                sb.AppendLine("<table class='item-table'>");
                
                if (orden.Items != null)
                {
                    foreach (var it in orden.Items)
                    {
                        sb.AppendLine("<tr>");
                        sb.AppendLine($"<td class='col-cant'>{it.Cantidad}x</td>");
                        sb.AppendLine($"<td class='col-desc'>{it.Servicio?.Nombre}</td>");
                        sb.AppendLine($"<td class='col-total'>${(it.Subtotal):N2}</td>");
                        sb.AppendLine("</tr>");
                    }
                }
                sb.AppendLine("</table>");
                sb.AppendLine("<div class='line'></div>");
                
                sb.AppendLine("<table class='item-table bold'>");
                sb.AppendLine($"<tr><td style='text-align: right; width: 70%;'>TOTAL:</td><td class='col-total text-right'>${orden.Total:N2}</td></tr>");
                sb.AppendLine($"<tr><td style='text-align: right;'>ANTICIPO:</td><td class='col-total text-right'>${orden.Anticipo:N2}</td></tr>");
                sb.AppendLine($"<tr><td style='text-align: right; font-size: 16px;'>SALDO:</td><td class='col-total text-right' style='font-size: 16px;'>${orden.SaldoPendiente:N2}</td></tr>");
                sb.AppendLine("</table>");
                
                if (!string.IsNullOrEmpty(orden.Notas))
                {
                    sb.AppendLine("<div class='line'></div>");
                    sb.AppendLine("<div>Notas:</div>");
                    sb.AppendLine($"<div style='font-size: 12px;'>{orden.Notas}</div>");
                }
                
                sb.AppendLine("<div class='line'></div>");
                sb.AppendLine($"<div class='text-center'>{footer}</div>");
                
                sb.AppendLine("</body>");
                sb.AppendLine("</html>");

                string tempFolder = Path.Combine(Path.GetTempPath(), "App1");
                if (!Directory.Exists(tempFolder)) Directory.CreateDirectory(tempFolder);
                string filePath = Path.Combine(tempFolder, $"ticket_{orden.Id}.html");
                
                await File.WriteAllTextAsync(filePath, sb.ToString());
                await Launcher.LaunchUriAsync(new Uri(filePath));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error generando ticket: {ex.Message}");
            }
        }

        public static async Task ImprimirTicketVentaAsync(Venta venta)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("<!DOCTYPE html>");
                sb.AppendLine("<html lang='es'>");
                sb.AppendLine("<head>");
                sb.AppendLine("<meta charset='UTF-8'>");
                sb.AppendLine("<style>");
                sb.AppendLine("  body { font-family: 'Courier New', Courier, monospace; font-size: 14px; width: 300px; margin: 0 auto; color: #000; padding: 10px; }");
                sb.AppendLine("  .text-center { text-align: center; }");
                sb.AppendLine("  .text-right { text-align: right; }");
                sb.AppendLine("  .bold { font-weight: bold; }");
                sb.AppendLine("  .line { border-bottom: 1px dashed #000; margin: 10px 0; }");
                sb.AppendLine("  .item-table { width: 100%; border-collapse: collapse; }");
                sb.AppendLine("  .item-table td { padding: 4px 0; vertical-align: top; }");
                sb.AppendLine("  .col-cant { width: 30px; text-align: left; }");
                sb.AppendLine("  .col-desc { width: 180px; text-align: left; }");
                sb.AppendLine("  .col-total { width: 80px; text-align: right; }");
                sb.AppendLine("  @media print {");
                sb.AppendLine("     @page { margin: 0; }");
                sb.AppendLine("     body { width: 100%; margin: 0; padding: 0; }");
                sb.AppendLine("  }");
                sb.AppendLine("</style>");
                sb.AppendLine("</head>");
                sb.AppendLine("<body onload='window.print()'>");
                
                string header = AppSettings.Instance.TicketHeader;
                string subHeader = AppSettings.Instance.TicketSubHeader.Replace("\n", "<br/>");

                sb.AppendLine($"<div class='text-center bold' style='font-size: 22px;'>{header}</div>");
                sb.AppendLine("<div class='text-center'>Venta de Mostrador</div>");
                sb.AppendLine($"<div class='text-center'>{subHeader}</div>");
                sb.AppendLine("<div class='line'></div>");
                
                sb.AppendLine($"<div>Ticket Venta: <span class='bold'>#{venta.Id}</span></div>");
                sb.AppendLine($"<div>Fecha: {venta.Fecha:dd/MM/yyyy HH:mm}</div>");

                string atendioVenta = SesionLogica.Instance.UsuarioActual?.Nombre ?? "Admin";
                sb.AppendLine($"<div>Atendido por: {atendioVenta}</div>");
                
                sb.AppendLine("<div class='line'></div>");
                sb.AppendLine("<table class='item-table'>");
                
                if (venta.Items != null)
                {
                    foreach (var it in venta.Items)
                    {
                        sb.AppendLine("<tr>");
                        sb.AppendLine($"<td class='col-cant'>{it.Cantidad}x</td>");
                        sb.AppendLine($"<td class='col-desc'>{it.ProductoNombre}</td>");
                        sb.AppendLine($"<td class='col-total'>${(it.Subtotal):N2}</td>");
                        sb.AppendLine("</tr>");
                    }
                }
                sb.AppendLine("</table>");
                sb.AppendLine("<div class='line'></div>");
                
                sb.AppendLine("<table class='item-table bold'>");
                sb.AppendLine($"<tr><td style='text-align: right; width: 70%; font-size: 16px;'>TOTAL:</td><td class='col-total text-right' style='font-size: 16px;'>${venta.Total:N2}</td></tr>");
                sb.AppendLine($"<tr><td style='text-align: right;'>EFECTIVO:</td><td class='col-total text-right'>${venta.Recibido:N2}</td></tr>");
                sb.AppendLine($"<tr><td style='text-align: right;'>CAMBIO:</td><td class='col-total text-right'>${venta.Cambio:N2}</td></tr>");
                sb.AppendLine("</table>");
                
                sb.AppendLine("<div class='line'></div>");
                sb.AppendLine("<div class='text-center bold'>¡Gracias por su compra!</div>");
                
                sb.AppendLine("</body>");
                sb.AppendLine("</html>");

                string tempFolder = Path.Combine(Path.GetTempPath(), "App1");
                if (!Directory.Exists(tempFolder)) Directory.CreateDirectory(tempFolder);
                string filePath = Path.Combine(tempFolder, $"ticket_venta_{venta.Id}.html");
                
                await File.WriteAllTextAsync(filePath, sb.ToString());
                await Launcher.LaunchUriAsync(new Uri(filePath));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error generando ticket venta: {ex.Message}");
            }
        }

        public static async Task ImprimirTicketControlInternoAsync(Orden orden)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("<!DOCTYPE html>");
                sb.AppendLine("<html lang='es'>");
                sb.AppendLine("<head>");
                sb.AppendLine("<meta charset='UTF-8'>");
                sb.AppendLine("<style>");
                sb.AppendLine("  body { font-family: Arial, sans-serif; width: 220px; margin: 0 auto; color: #000; padding: 5px; text-align: center; }");
                sb.AppendLine("  .order-id { font-size: 40px; font-weight: bold; margin: 10px 0; }");
                sb.AppendLine("  .client-name { font-size: 16px; margin: 5px 0; border-top: 1px solid #000; padding-top: 5px; }");
                sb.AppendLine("  .barcode-container { margin-top: 10px; width: 100%; }");
                sb.AppendLine("  @media print { @page { margin: 0; } body { width: 100%; } }");
                sb.AppendLine("</style>");
                sb.AppendLine("</head>");
                sb.AppendLine("<body onload='window.print()'>");
                
                sb.AppendLine("<div style='font-size: 10px; font-weight: bold;'>CONTROL INTERNO</div>");
                sb.AppendLine($"<div class='order-id'>#{orden.Id}</div>");
                sb.AppendLine($"<div class='client-name'>{orden.NombreCliente}</div>");
                
                sb.AppendLine("<div class='barcode-container'>");
                sb.AppendLine(GenerarSvgBarcode(orden.Id.ToString()));
                sb.AppendLine($"<div style='font-size: 10px;'>{orden.Id}</div>");
                sb.AppendLine("</div>");
                
                sb.AppendLine("</body>");
                sb.AppendLine("</html>");

                string tempFolder = Path.Combine(Path.GetTempPath(), "App1");
                if (!Directory.Exists(tempFolder)) Directory.CreateDirectory(tempFolder);
                string filePath = Path.Combine(tempFolder, $"ticket_control_{orden.Id}.html");
                
                await File.WriteAllTextAsync(filePath, sb.ToString());
                await Launcher.LaunchUriAsync(new Uri(filePath));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error generando ticket control: {ex.Message}");
            }
        }

        private static string GenerarSvgBarcode(string data)
        {
            var patterns = new System.Collections.Generic.Dictionary<char, string>
            {
                {'0', "000110100"}, {'1', "100100001"}, {'2', "001100001"}, {'3', "101100000"},
                {'4', "000110001"}, {'5', "100110000"}, {'6', "001110000"}, {'7', "000100101"},
                {'8', "100100100"}, {'9', "001100100"}, {'A', "100001001"}, {'B', "001001001"},
                {'C', "101001000"}, {'D', "000011001"}, {'E', "100011000"}, {'F', "001011000"},
                {'G', "000001101"}, {'H', "100001100"}, {'I', "001001100"}, {'J', "000011100"},
                {'K', "100000011"}, {'L', "001000011"}, {'M', "101000011"}, {'N', "000010011"},
                {'O', "100010011"}, {'P', "001010011"}, {'Q', "000000111"}, {'R', "100000111"},
                {'S', "001000111"}, {'T', "000010111"}, {'U', "110000001"}, {'V', "011000001"},
                {'W', "111000000"}, {'X', "010010001"}, {'Y', "110010000"}, {'Z', "011010000"},
                {'-', "010000101"}, {'.', "110000100"}, {' ', "011000100"}, {'*', "010010100"},
                {'$', "010101000"}, {'/', "010100010"}, {'+', "010001010"}, {'%', "000101010"}
            };

            data = "*" + data.ToUpper() + "*";
            int x = 5;
            var sb = new StringBuilder();
            sb.Append($"<svg width='180' height='60' viewBox='0 0 {data.Length * 13 + 10} 60' xmlns='http://www.w3.org/2000/svg'>");
            foreach (char c in data)
            {
                if (patterns.TryGetValue(c, out string? pattern))
                {
                    for (int i = 0; i < 9; i++)
                    {
                        int width = pattern[i] == '1' ? 3 : 1;
                        if (i % 2 == 0) sb.Append($"<rect x='{x}' y='5' width='{width}' height='50' fill='black'/>");
                        x += width;
                    }
                    x += 1;
                }
            }
            sb.Append("</svg>");
            return sb.ToString();
        }
    }
}

