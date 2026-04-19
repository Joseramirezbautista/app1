using System.ComponentModel;

namespace App1
{
    public class OrdenItem : INotifyPropertyChanged
    {
        private decimal _cantidad;
        private decimal _kilos;
        private int _gramos;

        public Servicio? Servicio { get; set; }

        public decimal Cantidad
        {
            get => _cantidad;
            set
            {
                if (_cantidad != value)
                {
                    _cantidad = value;
                    OnPropertyChanged(nameof(Cantidad));
                    OnPropertyChanged(nameof(CantidadInput));
                    OnPropertyChanged(nameof(CantidadDisplay));
                    OnPropertyChanged(nameof(SubtotalDisplay));
                    OnPropertyChanged(nameof(Subtotal));
                }
            }
        }

        public decimal Kilos
        {
            get => _kilos;
            set
            {
                if (_kilos != value)
                {
                    _kilos = value;
                    RecalcularCantidad();
                    OnPropertyChanged(nameof(Kilos));
                    OnPropertyChanged(nameof(KilosInput));
                }
            }
        }

        public int Gramos
        {
            get => _gramos;
            set
            {
                if (_gramos != value)
                {
                    _gramos = value;
                    RecalcularCantidad();
                    OnPropertyChanged(nameof(Gramos));
                    OnPropertyChanged(nameof(GramosInput));
                }
            }
        }

        private void RecalcularCantidad()
        {
            Cantidad = Kilos + (Gramos / 1000m);
        }

        public string CantidadInput => _cantidad == 0 ? "" : _cantidad.ToString("0.###");
        public string KilosInput    => _kilos == 0 ? "" : _kilos.ToString("0.##");
        public string GramosInput   => _gramos == 0 ? "" : _gramos.ToString();

        public bool EsPorKg => Servicio?.Unidad?.ToLower() == "kg";
        public bool EsNoKg  => !EsPorKg;

        public decimal Subtotal         => (Servicio?.Precio ?? 0) * Cantidad;
        public string  CantidadDisplay  => $"x{Cantidad:G}";
        public string  SubtotalDisplay  => $"${Subtotal:N2}";

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

