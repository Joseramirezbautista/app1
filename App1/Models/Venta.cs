using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using SQLite;

namespace App1
{
    public class VentaItem : INotifyPropertyChanged
    {
        private Producto? _producto;
        private int _cantidad;

        public int ProductoId { get; set; }
        
        [Ignore]
        [System.Text.Json.Serialization.JsonIgnore]
        public Producto? Producto
        {
            get => _producto;
            set
            {
                _producto = value;
                if (value != null) 
                {
                    ProductoId = value.Id;
                    ProductoNombre = value.Nombre;
                    PrecioUnitario = value.Costo; // Assuming Venta is for Products. Costo represents Price here
                }
                OnPropertyChanged(nameof(Producto));
            }
        }
        
        public string ProductoNombre { get; set; } = "";
        
        public int Cantidad
        {
            get => _cantidad;
            set
            {
                _cantidad = value;
                OnPropertyChanged(nameof(Cantidad));
                OnPropertyChanged(nameof(Subtotal));
                OnPropertyChanged(nameof(SubtotalDisplay));
            }
        }
        
        public decimal PrecioUnitario { get; set; }

        public decimal Subtotal => Cantidad * PrecioUnitario;
        public string SubtotalDisplay => $"${Subtotal:N2}";

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class Venta
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Ignore]
        public List<VentaItem> Items { get; set; } = new();

        [Column("ItemsJson")]
        public string ItemsJson
        {
            get => JsonSerializer.Serialize(Items, AppJsonContext.Default.ListVentaItem);
            set => Items = string.IsNullOrEmpty(value) ? new List<VentaItem>() : JsonSerializer.Deserialize(value, AppJsonContext.Default.ListVentaItem) ?? new List<VentaItem>();
        }

        public decimal Total { get; set; }
        public decimal Recibido { get; set; }
        public decimal Cambio => Recibido - Total;
    }
}

