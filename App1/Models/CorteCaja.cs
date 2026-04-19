using System;
using SQLite;

namespace App1
{
    public class CorteCaja
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        
        public int UsuarioId { get; set; }
        
        public DateTime FechaApertura { get; set; } = DateTime.Now;
        public DateTime? FechaCierre { get; set; }
        
        public decimal MontoInicial { get; set; }
        
        // Dinero esperado (Anticipos + Ventas)
        public decimal VentasCalculadas { get; set; }
        
        // Dinero contado por el usuario
        public decimal MontoFinalReal { get; set; }
        
        public decimal Diferencia => MontoFinalReal - (MontoInicial + VentasCalculadas);
        
        public bool EstaAbierto { get; set; } = true;

        [Ignore]
        public string EstadoDisplay => EstaAbierto ? "Abierto" : "Cerrado";

        // Propiedades para enlace (Binding) seguro en XAML
        [Ignore]
        public string FechaAperturaDisplay => FechaApertura.ToString("dd/MM/yy HH:mm");
        
        [Ignore]
        public string VentasCalculadasDisplay => VentasCalculadas.ToString("C");

        [Ignore]
        public string MontoFinalRealDisplay => MontoFinalReal.ToString("C");

        [Ignore]
        public string DiferenciaDisplay => Diferencia.ToString("C");
    }
}
