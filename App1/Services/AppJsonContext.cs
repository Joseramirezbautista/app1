using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace App1
{
    [JsonSourceGenerationOptions(WriteIndented = false)]
    [JsonSerializable(typeof(List<VentaItem>))]
    [JsonSerializable(typeof(List<OrdenItem>))]
    [JsonSerializable(typeof(VentaItem))]
    [JsonSerializable(typeof(OrdenItem))]
    [JsonSerializable(typeof(Venta))]
    [JsonSerializable(typeof(Orden))]
    [JsonSerializable(typeof(Producto))]
    [JsonSerializable(typeof(Servicio))]
    public partial class AppJsonContext : JsonSerializerContext
    {
    }
}
