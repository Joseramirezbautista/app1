using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using SQLite;

namespace App1
{
    public enum EstadoOrden { Recibido, EnProceso, Listo, Entregado, Cancelado }

    public class Orden : INotifyPropertyChanged
    {
        private EstadoOrden _estado;

        [PrimaryKey, AutoIncrement]
        public int    Id            { get; set; }
        public string NombreCliente      { get; set; } = "";
        public string Telefono           { get; set; } = "";
        public string Direccion          { get; set; } = "";
        public bool   EsEntregaADomicilio { get; set; }
        public DateTime FechaEntrada { get; set; }
        public DateTime? FechaPagoSaldo { get; set; }
        [Ignore]
        public List<OrdenItem> Items { get; set; } = new();

        [Column("ItemsJson")]
        public string ItemsJson
        {
            get => JsonSerializer.Serialize(Items, AppJsonContext.Default.ListOrdenItem);
            set => Items = string.IsNullOrEmpty(value) ? new List<OrdenItem>() : JsonSerializer.Deserialize(value, AppJsonContext.Default.ListOrdenItem) ?? new List<OrdenItem>();
        }

        public string Notas         { get; set; } = "";

        public decimal Anticipo     { get; set; }
        public decimal SaldoPendiente => Total - Anticipo;
        public string  SaldoPendienteDisplay => $"${SaldoPendiente:N2}";
        public string  AnticipoDisplay       => $"${Anticipo:N2}";

        public EstadoOrden Estado
        {
            get => _estado;
            set
            {
                _estado = value;
                OnPropertyChanged(nameof(Estado));
                OnPropertyChanged(nameof(EstadoDisplay));
                OnPropertyChanged(nameof(EstadoBrush));
                OnPropertyChanged(nameof(PuedeAvanzar));
                OnPropertyChanged(nameof(IsListo));
            }
        }

        public decimal Total        => Items?.Sum(i => i.Subtotal) ?? 0;
        public string  TotalDisplay => $"${Total:N2}";
        public string  IdDisplay    => $"#{Id}";
        public string  FechaDisplay => FechaEntrada.ToString("dd/MM HH:mm");
        public bool    IsListo => Estado == EstadoOrden.Listo;

        public DateTime FechaEntregaProgramada { get; set; } = DateTime.Now.AddDays(2);
        public string  FechaEntregaDisplay => FechaEntregaProgramada.ToString("dd/MM HH:mm");
        [Ignore]
        public Microsoft.UI.Xaml.Visibility DomicilioVisibility => EsEntregaADomicilio ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
        
        [Ignore]
        public string DomicilioDisplay => EsEntregaADomicilio ? "DOMICILIO" : "TIENDA";
        
        [Ignore]
        public Brush DomicilioBrush => EsEntregaADomicilio 
            ? new SolidColorBrush(Color.FromArgb(255, 0, 173, 239)) 
            : new SolidColorBrush(Color.FromArgb(255, 203, 213, 225));

        public string ResumenItems => Items?.Count > 0
            ? string.Join(", ", Items.Select(i => $"{i.Cantidad} {i.Servicio?.Nombre}"))
            : "";

        public string EstadoDisplay => Estado switch
        {
            EstadoOrden.Recibido  => "Recibido",
            EstadoOrden.EnProceso => "En Proceso",
            EstadoOrden.Listo     => "Listo",
            EstadoOrden.Entregado => "Entregado",
            EstadoOrden.Cancelado => "Cancelado",
            _                     => ""
        };

        public bool PuedeAvanzar => 
            Estado != EstadoOrden.Entregado && 
            Estado != EstadoOrden.Cancelado && 
            (Estado != EstadoOrden.Listo || SaldoPendiente <= 0);

        public Brush EstadoBrush
        {
            get
            {
                var c = Estado switch
                {
                    EstadoOrden.Recibido  => Color.FromArgb(255, 0, 173, 239),
                    EstadoOrden.EnProceso => Color.FromArgb(255, 202,  80,  16),
                    EstadoOrden.Listo     => Color.FromArgb(255,  73, 130,   5),
                    EstadoOrden.Entregado => Color.FromArgb(255, 100, 100, 100),
                    EstadoOrden.Cancelado => Color.FromArgb(255, 230,  40,  40),
                    _                     => Color.FromArgb(255, 100, 100, 100)
                };
                return new SolidColorBrush(c);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

