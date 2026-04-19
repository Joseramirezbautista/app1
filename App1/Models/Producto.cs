using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using SQLite;

namespace App1
{
    public class Producto : INotifyPropertyChanged
    {
        private string  _nombre      = "";
        private string  _codigoBarra = "";
        private decimal _existencia;
        private decimal _costo;

        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Nombre
        {
            get => _nombre;
            set { _nombre = value; OnPropertyChanged(nameof(Nombre)); }
        }

        public string Icono { get; set; } = "\uE8EC";

        public string CodigoBarra
        {
            get => _codigoBarra;
            set
            {
                _codigoBarra = value;
                OnPropertyChanged(nameof(CodigoBarra));
                OnPropertyChanged(nameof(CodigoBarraDisplay));
                OnPropertyChanged(nameof(TieneCodigoVisibility));
            }
        }

        public decimal Existencia
        {
            get => _existencia;
            set
            {
                _existencia = value;
                OnPropertyChanged(nameof(Existencia));
                OnPropertyChanged(nameof(ExistenciaDisplay));
                OnPropertyChanged(nameof(ExistenciaBrush));
                OnPropertyChanged(nameof(StockEtiqueta));
            }
        }

        public decimal Costo
        {
            get => _costo;
            set
            {
                _costo = value;
                OnPropertyChanged(nameof(Costo));
                OnPropertyChanged(nameof(CostoDisplay));
            }
        }

        // ── Propiedades calculadas ────────────────────────────────────────────
        public string CodigoBarraDisplay    => string.IsNullOrEmpty(_codigoBarra) ? "—" : _codigoBarra;
        public string ExistenciaDisplay     => _existencia.ToString("0.##");
        public string CostoDisplay          => $"${_costo:N2}";

        public string StockEtiqueta =>
            _existencia <= 0  ? "Sin stock"  :
            _existencia <= 10 ? "Stock bajo" : "Disponible";

        public Microsoft.UI.Xaml.Visibility TieneCodigoVisibility =>
            string.IsNullOrEmpty(_codigoBarra) ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;

        public Brush ExistenciaBrush
        {
            get
            {
                var color = _existencia <= 0  ? Color.FromArgb(255, 202,  80,  16)
                          : _existencia <= 10 ? Color.FromArgb(255, 200, 150,   0)
                          :                     Color.FromArgb(255,  73, 130,   5);
                return new SolidColorBrush(color);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

